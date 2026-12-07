using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.Authentication.Policy;
using NeuroAccessMaui.Services.Settings;
using NeuroAccessMaui.Services.Tag;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.Services.UI.Popups;
using NeuroAccessMaui.UI.Pages.Onboarding;
using NeuroAccessMaui.UI.Popups;
using NeuroAccessMaui.UI.Popups.Password;
using Waher.Events;
using Waher.Persistence;
using Waher.Runtime.Inventory;
using Waher.Runtime.Settings;
using Waher.Security;
using Waher.Security.LoginMonitor;
using IPopupService = NeuroAccessMaui.Services.UI.Popups.IPopupService;
using PopupOptions = NeuroAccessMaui.Services.UI.Popups.PopupOptions;

namespace NeuroAccessMaui.Services.Authentication
{
	/// <summary>
	/// Confirms who the user is, with the fingerprint or face or with the app PIN. It is the one path for unlocking, for
	/// confirming signatures and for resetting a forgotten PIN. It runs one prompt at a time, locks the app after wrong PINs,
	/// enforces the lock before any PIN is compared, and fails closed: a lock record that cannot be read counts as a lock.
	/// With a stored PIN, the fingerprint or face only counts when it is one of those that were on the phone when the PIN last
	/// bound them, so one added later cannot unlock the app or set a new PIN. Biometric unlock that was on before anything was
	/// bound, as right after an update, keeps working: the first strong check that succeeds binds.
	/// The decisions are made by <see cref="UnlockPolicy"/>, <see cref="BiometricBindingPolicy"/>, <see cref="PinLockoutRules"/>
	/// and <see cref="PendingPinReset"/>.
	/// </summary>
	[Singleton]
	public class AuthenticationService : IAuthenticationService, IPinResetSteps, IDisposable, IAsyncDisposable
	{
		/// <summary>
		/// How long a request waits for another prompt to finish before it is refused.
		/// </summary>
		private static readonly TimeSpan promptWaitLimit = TimeSpan.FromMinutes(2);

		/// <summary>
		/// How long the phone's fingerprint or face prompt may stay open before it counts as failed.
		/// </summary>
		private static readonly TimeSpan biometricPromptLimit = TimeSpan.FromMinutes(2);

		private readonly ITagProfile tagProfile;
		private readonly IAlertService alertService;
		private readonly IPopupService popupService;
		private readonly IPlatformSpecific platformSpecific;
		private readonly ISettingsService settingsService;
		private readonly IStringLocalizer localizer;
		private readonly LoginAuditor loginAuditor;
		private readonly PinLockoutSeal lockoutSeal = new();
		private readonly PinLockoutTracker lockout;
		private readonly SettingsTextStore resetMarkerStore = new("PendingPinReset");
		private readonly PromptGate promptGate = new();

		/// <summary>
		/// Lets one PIN at a time be checked, so the lock check, the comparison and the record of a wrong PIN cannot interleave
		/// with another check's.
		/// </summary>
		/// <remarks>
		/// It is not disposed: it never creates a wait handle, and a check still running at shutdown must be able to release it.
		/// </remarks>
		private readonly SemaphoreSlim pinCheck = new(1, 1);
		private readonly CancellationTokenSource disposal = new();
		private readonly CancellationToken shutdown;

		private DateTime lastAuthenticationTime = DateTime.MinValue;

		private static readonly LoginInterval[] loginIntervals =
				[
					new(Constants.Password.FirstMaxPasswordAttempts, TimeSpan.FromHours(Constants.Password.FirstBlockInHours)),
					new(Constants.Password.SecondMaxPasswordAttempts, TimeSpan.FromHours(Constants.Password.SecondBlockInHours)),
					new(Constants.Password.ThirdMaxPasswordAttempts, TimeSpan.FromHours(Constants.Password.ThirdBlockInHours))
				];

		/// <summary>
		/// The same lock steps as <see cref="loginIntervals"/>, for <see cref="PinLockoutRules"/>.
		/// </summary>
		private static readonly (int Attempts, TimeSpan Period)[] pinLockSteps =
				[
					(Constants.Password.FirstMaxPasswordAttempts, TimeSpan.FromHours(Constants.Password.FirstBlockInHours)),
					(Constants.Password.SecondMaxPasswordAttempts, TimeSpan.FromHours(Constants.Password.SecondBlockInHours)),
					(Constants.Password.ThirdMaxPasswordAttempts, TimeSpan.FromHours(Constants.Password.ThirdBlockInHours))
				];

		/// <summary>
		/// Creates the service.
		/// </summary>
		public AuthenticationService()
		{
			this.tagProfile = ServiceRef.Provider.GetRequiredService<ITagProfile>();

			this.alertService = ServiceRef.Provider.GetRequiredService<IAlertService>();
			this.popupService = ServiceRef.Provider.GetRequiredService<IPopupService>();
			this.platformSpecific = ServiceRef.Provider.GetRequiredService<IPlatformSpecific>();
			this.loginAuditor = new LoginAuditor(Constants.Password.LogAuditorObjectID, loginIntervals);
			this.settingsService = ServiceRef.Provider.GetRequiredService<ISettingsService>();
			this.localizer = ServiceRef.Localizer;
			this.shutdown = this.disposal.Token;
			this.lockout = new PinLockoutTracker(
				new PinLockoutRules(pinLockSteps),
				new SettingsTextStore("PinLockoutState"),
				new PinLockoutSlotFiles(FileSystem.AppDataDirectory, "PinLockoutState", DeviceFileSync.FlushToDevice, DeviceFileSync.FlushFolder),
				this.lockoutSeal,
				() => DateTime.UtcNow,
				this.LoadEarlierLockoutAsync,
				ReportLockoutError,
				ReportClockBehind);
		}

		#region Prompts

		/// <inheritdoc/>
		public async Task<string?> InputPasswordAsync(AuthenticationPurpose Purpose)
		{
			try
			{
				string? Result = await this.promptGate.RunAsync(
					Token => this.InputPinForCallerAsync(Purpose, Token), null, promptWaitLimit, this.shutdown);

				return UnlockPolicy.IsUsablePin(Result) ? Result : null;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		/// <summary>
		/// Asks for the PIN itself, for a caller that needs it. The lock is checked first. Without a stored PIN, nothing is
		/// returned: a strong check leads to defining a new PIN.
		/// </summary>
		/// <param name="Purpose">Why the user is asked.</param>
		/// <param name="Token">Cancels the prompt.</param>
		/// <returns>The PIN the user entered, or null.</returns>
		private async Task<string?> InputPinForCallerAsync(AuthenticationPurpose Purpose, CancellationToken Token)
		{
			PinLockoutStatus Lock = await this.GetLockStatusAsync();
			if (!UnlockPolicy.MayComparePin(Lock))
			{
				await this.CheckUserBlockingCoreAsync(Token);
				return null;
			}

			bool HasPin = this.tagProfile.HasLocalPassword;
			BiometricAccess Access = HasPin
				? BiometricAccess.None
				: this.GetBiometricAccess(await this.GetBindingStateAsync(), HasPin);

			switch (UnlockPolicy.ChoosePinEntryMethod(HasPin, Access.StrongAvailable))
			{
				case UnlockMethod.Pin:
					return await this.InputPasswordInternalAsync(Purpose, null, false, BiometricNotice.None, Token);

				case UnlockMethod.StrongBiometrics:
					BoundBiometricResult Result = await this.PromptBiometricsAsync(Purpose, null, Access, true, false, Token);
					if (UnlockPolicy.AfterBiometrics(Result == BoundBiometricResult.Verified, true, false) == UnlockOutcome.DefineNewPin)
						await this.ForcePasswordRecoveryAsync();
					return null;

				default:
					await this.ShowNoPinMessageAsync();
					return null;
			}
		}

		/// <summary>
		/// Shows the PIN sheet and waits for the user to enter the PIN, confirm with the fingerprint or face, or cancel. While
		/// the app is locked, the sheet is not shown: the user is told when they can try again. A correct PIN binds the
		/// fingerprints and faces on the phone, as <see cref="BiometricBindingPolicy.ShouldBindAfterPin"/> decides.
		/// </summary>
		/// <param name="Purpose">Why the user is asked.</param>
		/// <param name="Details">The line that says what the user confirms, shown under the title, or null.</param>
		/// <param name="OffersBiometrics">If the sheet offers the fingerprint or face instead.</param>
		/// <param name="Notice">The note that says why the PIN is asked for instead of the fingerprint or face.</param>
		/// <param name="Token">Cancels the prompt when the service shuts down.</param>
		/// <returns>The PIN, an empty string after a biometric check, or null if cancelled, locked or without a stored PIN.</returns>
		private async Task<string?> InputPasswordInternalAsync(AuthenticationPurpose Purpose, string? Details, bool OffersBiometrics,
			BiometricNotice Notice, CancellationToken Token)
		{
			try
			{
				if (!this.tagProfile.HasLocalPassword)
					return null;

				PinLockoutStatus Lock = await this.GetLockStatusAsync();
				if (!UnlockPolicy.MayComparePin(Lock))
				{
					await this.CheckUserBlockingCoreAsync(Token);
					return null;
				}

				// The sheet can ask for the fingerprint or face only while this prompt runs, inside the one-prompt-at-a-time gate.
				bool IsSheetOpen = true;
				Func<Task<BoundBiometricResult>>? UseBiometrics = null;

				if (OffersBiometrics)
				{
					UseBiometrics = () => IsSheetOpen
						? this.UseBiometricsFromSheetAsync(Purpose, Details, Token)
						: Task.FromResult(BoundBiometricResult.Failed);
				}

				CheckPasswordViewModel ViewModel = new(Purpose, Details, UseBiometrics, Notice);
				string? Result;

				try
				{
					Result = await this.popupService.PushAsync<CheckPasswordPopup, CheckPasswordViewModel, string>(ViewModel, new PopupOptions
					{
						Placement = PopupPlacement.Bottom,
						ShowTransition = PopupTransition.SlideUp,
						CloseOnBackButton = true,
						CloseOnBackgroundTap = true
					});
				}
				finally
				{
					IsSheetOpen = false;
				}

				if (UnlockPolicy.IsUsablePin(Result))
				{
					await this.BindAfterPinAsync(ViewModel.ShowsEnrolmentChanged,
						Purpose == AuthenticationPurpose.ChangeAuthenticationMethod);
				}

				// A wrong PIN that locked the app closes the sheet; the user is told here when they can try again.
				await this.CheckUserBlockingCoreAsync(Token);
				return Result;
			}
			catch (OperationCanceledException)
			{
				return null;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		/// <inheritdoc/>
		public Task<bool> AuthenticateUserAsync(AuthenticationPurpose Purpose, bool Force = false)
		{
			return this.AuthenticateUserAsync(Purpose, Force, null);
		}

		/// <inheritdoc/>
		public Task<bool> AuthenticateUserAsync(AuthenticationPurpose Purpose, bool Force, string? Details)
		{
			// MainThread is needed for Maui UI operations
			TaskCompletionSource<bool> Tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			string? Shown = ConfirmationDetails.Clean(Details);

			MainThread.BeginInvokeOnMainThread(async () =>
			{
				try
				{
					bool Result = await this.promptGate.RunAsync(
						Token => this.AuthenticateUserOnMainThreadAsync(Purpose, Force, Shown, Token), false, promptWaitLimit, this.shutdown);

					Tcs.TrySetResult(Result);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
					Tcs.TrySetResult(false);
				}
			});

			return Tcs.Task;
		}

		/// <summary>
		/// Asks the user to confirm who they are, as <see cref="UnlockPolicy"/> and <see cref="BiometricBindingPolicy"/> decide.
		/// Runs on the main thread, one prompt at a time.
		/// </summary>
		/// <param name="Purpose">Why the user is asked.</param>
		/// <param name="Force">If the user is asked even if a prompt succeeded in the last few minutes.</param>
		/// <param name="Details">The line that says what the user confirms, or null.</param>
		/// <param name="Token">Cancels the prompt when the service shuts down.</param>
		/// <returns>If the user confirmed who they are.</returns>
		private async Task<bool> AuthenticateUserOnMainThreadAsync(AuthenticationPurpose Purpose, bool Force, string? Details,
			CancellationToken Token)
		{
			// A lock for good, and a lock record that cannot be read, are only ended by a reset after a strong check (or, for the
			// record, by reading it again), so nothing else is offered. An unreadable record never gives more than a lock for good.
			PinLockoutStatus Lock = await this.GetLockStatusAsync();
			if (!UnlockPolicy.MayUseBiometrics(Lock))
			{
				await this.CheckUserBlockingCoreAsync(Token);
				return false;
			}

			TimeSpan Window = TimeSpan.FromMinutes(Constants.Password.PossibleInactivityInMinutes);
			if (UnlockPolicy.MayRideWindow(Lock) &&
				!UnlockPolicy.NeedsAuthentication(DateTime.UtcNow, this.lastAuthenticationTime, Window, Force, Purpose))
			{
				return true;
			}

			// The user's chosen method is never changed here. A phone that cannot check biometrics right now, or fingerprints or
			// faces that have changed, only make this request use the PIN.
			AuthenticationMethod ChosenMethod = this.tagProfile.AuthenticationMethod;
			bool RequiresStrong = UnlockPolicy.RequiresStrongConfirmation(Purpose);
			bool HasPin = this.tagProfile.HasLocalPassword;
			BiometricBindingState Binding = await this.GetBindingStateAsync();
			BiometricAccess Access = this.GetBiometricAccess(Binding, HasPin);
			UnlockMethod Method = UnlockPolicy.ChooseMethod(ChosenMethod, Access.Available, Access.StrongAvailable, HasPin, RequiresStrong);

			if (Method is UnlockMethod.Biometrics or UnlockMethod.StrongBiometrics)
			{
				bool Strong = Method == UnlockMethod.StrongBiometrics;
				BoundBiometricResult Result = await this.PromptBiometricsAsync(Purpose, Details, Access, Strong, HasPin, Token);

				if (Result == BoundBiometricResult.EnrolmentChanged)
				{
					Binding = BiometricBindingState.Changed;
					Access = BiometricAccess.None;
				}

				// A bound check for an ordinary purpose still counts as weak, so it never clears wrong PINs or a lock.
				switch (UnlockPolicy.AfterBiometrics(Result == BoundBiometricResult.Verified, Strong, HasPin))
				{
					case UnlockOutcome.Granted:
						await this.RecordConfirmationAsync(Strong ? ConfirmationKind.StrongBiometrics : ConfirmationKind.WeakBiometrics);
						return true;

					case UnlockOutcome.DefineNewPin:
						await this.ForcePasswordRecoveryAsync();
						return false;

					case UnlockOutcome.AskPin:
						Method = UnlockMethod.Pin;
						break;

					default:
						return false;
				}
			}

			switch (Method)
			{
				case UnlockMethod.Pin:
					bool OffersBiometrics = UnlockPolicy.OffersBiometricsOnPinSheet(ChosenMethod, Access.Available, Access.StrongAvailable, RequiresStrong);
					BiometricNotice Notice = BiometricBindingPolicy.GetNotice(ChosenMethod, Binding, HasPin,
						this.platformSpecific.SupportsStrongBiometricAuthentication);

					return await this.InputPasswordInternalAsync(Purpose, Details, OffersBiometrics, Notice, Token) is not null;

				default:
					await this.ShowNoPinMessageAsync();
					return false;
			}
		}

		/// <summary>
		/// Asks for the fingerprint or face from the PIN sheet, when biometric unlock is on. Only a strong check is accepted
		/// when the purpose needs one. The sheet gets this only while the prompt that showed it holds the one-prompt-at-a-time
		/// gate.
		/// </summary>
		/// <param name="Purpose">Why the user is asked.</param>
		/// <param name="Details">The line that says what the user confirms, or null.</param>
		/// <param name="Token">The token of the prompt that showed the sheet.</param>
		/// <returns>The result. <see cref="BoundBiometricResult.EnrolmentChanged"/> when the fingerprints or faces on the phone
		/// have changed, so the sheet can say why the PIN is needed.</returns>
		private async Task<BoundBiometricResult> UseBiometricsFromSheetAsync(AuthenticationPurpose Purpose, string? Details,
			CancellationToken Token)
		{
			try
			{
				PinLockoutStatus Lock = await this.GetLockStatusAsync();
				if (!UnlockPolicy.MayUseBiometrics(Lock))
					return BoundBiometricResult.Failed;

				AuthenticationMethod ChosenMethod = this.tagProfile.AuthenticationMethod;
				bool RequiresStrong = UnlockPolicy.RequiresStrongConfirmation(Purpose);
				bool HasPin = this.tagProfile.HasLocalPassword;
				BiometricBindingState Binding = await this.GetBindingStateAsync();
				BiometricAccess Access = this.GetBiometricAccess(Binding, HasPin);

				if (!UnlockPolicy.OffersBiometricsOnPinSheet(ChosenMethod, Access.Available, Access.StrongAvailable, RequiresStrong))
				{
					BiometricNotice Notice = BiometricBindingPolicy.GetNotice(ChosenMethod, Binding, HasPin,
						this.platformSpecific.SupportsStrongBiometricAuthentication);

					return Notice == BiometricNotice.EnrolmentChanged ? BoundBiometricResult.EnrolmentChanged : BoundBiometricResult.Failed;
				}

				BoundBiometricResult Result = await this.PromptBiometricsAsync(Purpose, Details, Access, RequiresStrong, true, Token);
				if (Result != BoundBiometricResult.Verified)
					return Result;

				await this.RecordConfirmationAsync(RequiresStrong ? ConfirmationKind.StrongBiometrics : ConfirmationKind.WeakBiometrics);
				return BoundBiometricResult.Verified;
			}
			catch (OperationCanceledException)
			{
				return BoundBiometricResult.Failed;
			}
		}

		/// <summary>
		/// Gets which fingerprint or face check may be used now, from the binding and what the phone can do.
		/// </summary>
		/// <param name="Binding">The state of the binding.</param>
		/// <param name="HasPin">If an app PIN is stored.</param>
		/// <returns>The checks that may be used.</returns>
		private BiometricAccess GetBiometricAccess(BiometricBindingState Binding, bool HasPin)
		{
			return BiometricBindingPolicy.GetAccess(Binding, HasPin,
				this.platformSpecific.SupportsFingerprintAuthentication,
				this.platformSpecific.SupportsStrongBiometricAuthentication,
				this.platformSpecific.HasStrongBiometricHardware);
		}

		/// <summary>
		/// Shows the phone's fingerprint or face prompt, with texts for the purpose: bound to the binding when the access says
		/// so, and otherwise strong or weak as asked. When the access binds on a verified check, the check is strong, and the
		/// fingerprints and faces on the phone are bound once it succeeds. Its cancel button leads to the PIN, if there is one.
		/// A prompt that has not answered within two minutes, or is cancelled, counts as failed.
		/// </summary>
		/// <param name="Purpose">Why the user is asked.</param>
		/// <param name="Details">The line that says what the user confirms, shown on the prompt, or null.</param>
		/// <param name="Access">Which check may be used.</param>
		/// <param name="Strong">If only a strong biometric check is accepted. A bound check, and one that binds, always is.</param>
		/// <param name="HasPin">If an app PIN is stored to fall back on.</param>
		/// <param name="Token">Cancels the prompt.</param>
		/// <returns>The result.</returns>
		private async Task<BoundBiometricResult> PromptBiometricsAsync(AuthenticationPurpose Purpose, string? Details, BiometricAccess Access,
			bool Strong, bool HasPin, CancellationToken Token)
		{
			PromptWording.Kind Wording = PromptWording.For(Purpose);
			string Title = Wording switch
			{
				PromptWording.Kind.Signature => this.localizer[nameof(AppResources.UnlockBiometricsSignTitle)],
				PromptWording.Kind.Payment => this.localizer[nameof(AppResources.UnlockBiometricsPayTitle)],
				_ => this.localizer[nameof(AppResources.UnlockBiometricsTitle)]
			};
			string Description = this.GetBiometricsDescription(Wording);
			string Cancel = HasPin
				? this.localizer[nameof(AppResources.UnlockUsePinInstead)]
				: this.localizer[nameof(AppResources.Cancel)];

			using CancellationTokenSource Limit = CancellationTokenSource.CreateLinkedTokenSource(Token);
			Limit.CancelAfter(biometricPromptLimit);

			try
			{
				Task<BoundBiometricResult> Prompt = Access.IsBound
					? this.PromptBoundBiometricsAsync(Title, Details, Description, Cancel, Limit.Token)
					: this.PromptUnboundBiometricsAsync(Strong || Access.BindsWhenVerified, Title, Details, Description, Cancel, Limit.Token);

				// A prompt that never answers, for example one the phone never showed, must not hold the gate for good.
				Task Finished = await Task.WhenAny(Prompt, Task.Delay(System.Threading.Timeout.InfiniteTimeSpan, Limit.Token));
				BoundBiometricResult Result = Finished == Prompt ? await Prompt : BoundBiometricResult.Failed;

				if (Result == BoundBiometricResult.Verified && Access.BindsWhenVerified)
					await this.MakeBindingAsync();

				return Result;
			}
			finally
			{
				Limit.Cancel();
			}
		}

		/// <summary>
		/// Shows the strong fingerprint or face prompt bound to the binding the phone keeps.
		/// </summary>
		/// <param name="Title">The prompt's title.</param>
		/// <param name="Details">The line that says what the user confirms, or null.</param>
		/// <param name="Description">The text below the title.</param>
		/// <param name="Cancel">The label of the cancel button.</param>
		/// <param name="Token">Closes the prompt.</param>
		/// <returns>The result. A binding the phone does not hold counts as changed fingerprints or faces.</returns>
		private async Task<BoundBiometricResult> PromptBoundBiometricsAsync(string Title, string? Details, string Description,
			string Cancel, CancellationToken Token)
		{
			string? Binding = null;

			try
			{
				Binding = await this.LoadBindingAsync();
			}
			catch (Exception Ex)
			{
				// On Android the Keystore key is the binding, so the check goes on without the note; on iOS it fails closed.
				ServiceRef.LogService.LogException(Ex);
			}

			return await this.platformSpecific.AuthenticateUserBoundBiometricAsync(Binding, Title, Details, Description, Cancel, Token);
		}

		/// <summary>
		/// Shows the fingerprint or face prompt without a binding: on a phone that can never bind, without a stored PIN, or to
		/// turn biometric unlock on when resetting a forgotten PIN.
		/// </summary>
		/// <param name="Strong">If only a strong check is accepted.</param>
		/// <param name="Title">The prompt's title.</param>
		/// <param name="Details">The line that says what the user confirms, or null.</param>
		/// <param name="Description">The text below the title.</param>
		/// <param name="Cancel">The label of the cancel button.</param>
		/// <param name="Token">Closes the prompt.</param>
		/// <returns><see cref="BoundBiometricResult.Verified"/> or <see cref="BoundBiometricResult.Failed"/>.</returns>
		private async Task<BoundBiometricResult> PromptUnboundBiometricsAsync(bool Strong, string Title, string? Details, string Description,
			string Cancel, CancellationToken Token)
		{
			bool Succeeded = Strong
				? await this.platformSpecific.AuthenticateUserStrongBiometricAsync(Title, Details, Description, Cancel, Token)
				: await this.platformSpecific.AuthenticateUserFingerprint(Title, Details, Description, Cancel, Token);

			return Succeeded ? BoundBiometricResult.Verified : BoundBiometricResult.Failed;
		}

		/// <summary>
		/// Gets the text below the title of the phone's fingerprint or face prompt.
		/// </summary>
		/// <param name="Wording">How the prompt is worded for its purpose.</param>
		/// <returns>The text.</returns>
		private string GetBiometricsDescription(PromptWording.Kind Wording)
		{
			if (Wording == PromptWording.Kind.Signature)
				return this.localizer[nameof(AppResources.UnlockSignWarning)];

			// iOS shows only this text, below the name of Touch ID or Face ID, so it must not name a fingerprint or a face.
			if (DeviceInfo.Platform == DevicePlatform.iOS)
				return this.localizer[nameof(AppResources.FingerprintDescription)];

			return this.localizer[nameof(AppResources.UnlockBiometricsOrFace)];
		}

		/// <summary>
		/// Tells the user that nothing can confirm who they are: there is no PIN, and no strong fingerprint or face check.
		/// </summary>
		private async Task ShowNoPinMessageAsync()
		{
			AlertRequest Request = new(AlertKind.Error, this.localizer[nameof(AppResources.AlertNoPinTitle)],
				this.localizer[nameof(AppResources.UnlockNoPinNoStrongBiometrics)])
			{
				Mark = AlertMark.Lock
			};

			await this.alertService.ShowAsync(Request);
		}

		/// <summary>
		/// Tells the user that a PIN reset could not start because its mark could not be stored, so nothing was changed.
		/// </summary>
		/// <param name="Exception">Why the mark could not be stored, for the details the user can copy for support.</param>
		/// <returns>A task that completes when the user has closed the message.</returns>
		private Task ShowResetNotStartedAsync(Exception Exception)
		{
			return this.alertService.ShowErrorAsync(
				this.localizer[nameof(AppResources.AlertPinResetFailedTitle)],
				this.localizer[nameof(AppResources.AlertPinResetFailedBody)],
				SupportDetails: AlertRules.SupportText(Exception));
		}

		/// <summary>
		/// Makes the user define a new PIN through the Change PIN onboarding flow, after a strong check when no PIN is stored.
		/// The reset is marked first, so an old lock is cleared once the new PIN is stored, and not before. If the mark cannot be
		/// stored, the user is not sent on. Prompts that wait are refused, so none runs over it.
		/// </summary>
		/// <returns>A task that completes when the user has been sent on, or told what went wrong.</returns>
		private async Task ForcePasswordRecoveryAsync()
		{
			try
			{
				await this.SaveSealedAsync(this.resetMarkerStore,
					PendingPinReset.Start(PendingPinReset.NewResetId(), this.tagProfile.LocalPasswordHash));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await this.ShowResetNotStartedAsync(Ex);
				return;
			}

			try
			{
				this.promptGate.RefuseWaiting();

				await ServiceRef.NavigationService.GoToAsync(
					nameof(OnboardingPage),
					new OnboardingNavigationArgs() { Scenario = OnboardingScenario.ChangePin });
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Records a prompt that succeeded: it starts the few minutes in which no new prompt is needed, and, for the PIN or a
		/// strong check, clears the wrong PINs and a timed lock. A weak check never does.
		/// </summary>
		/// <param name="Kind">How the user confirmed who they are.</param>
		private async Task RecordConfirmationAsync(ConfirmationKind Kind)
		{
			this.lastAuthenticationTime = DateTime.UtcNow;

			if (!UnlockPolicy.ClearsFailures(Kind))
				return;

			PinLockoutStatus Lock = await this.GetLockStatusAsync();
			if (Lock.IsBlockedForever || Lock.IsUnreadable)
				return;

			// A reset that was never completed must not clear a lock after a later PIN change.
			await this.TryRemoveMarkerAsync();
			await this.ClearLockoutAsync(false);
		}

		#endregion

		#region Binding to the phone's fingerprints and faces

		/// <summary>
		/// Gets the state of the binding to the fingerprints and faces on the phone. It never throws: a binding the phone keeps
		/// but that cannot be read counts as changed, and one the phone cannot check now as unavailable.
		/// </summary>
		/// <remarks>
		/// The binding is kept only in the phone's own secure storage: the Keystore key on Android, and a Keychain note for the
		/// stored profile on iOS. Nothing there means never bound, as after a fresh install or an update from a version without
		/// binding. A binding cannot be removed from the app's database to make the app think it was never bound.
		/// </remarks>
		/// <returns>The state.</returns>
		private async Task<BiometricBindingState> GetBindingStateAsync()
		{
			string? Binding = null;
			bool IsReadable = true;

			try
			{
				Binding = await this.LoadBindingAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				IsReadable = false;
			}

			BiometricBindingCheck Check;

			try
			{
				Check = await this.platformSpecific.CheckBiometricBindingAsync(Binding);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				Check = BiometricBindingCheck.Unavailable;
			}

			return BiometricBindingPolicy.GetState(Check, IsReadable);
		}

		/// <summary>
		/// Reads the binding the phone's secure storage keeps for the stored profile.
		/// </summary>
		/// <returns>The binding, or null when none was made for the stored profile. A note that cannot be read throws.</returns>
		private async Task<string?> LoadBindingAsync()
		{
			string? Note = await this.lockoutSeal.LoadBindingNoteAsync();
			if (Note is null)
				return null;

			return BiometricBindingPolicy.ReadNote(Note, await this.lockoutSeal.GetProfileIdAsync());
		}

		/// <summary>
		/// Binds the fingerprints and faces on the phone now, after the correct PIN was entered or a new PIN was set, when
		/// <see cref="BiometricBindingPolicy.ShouldBindAfterPin"/> says so. It never throws: a binding that cannot be made is
		/// logged, and the PIN is asked for again next time.
		/// </summary>
		/// <param name="WasToldOfChange">If the user was told, before entering the PIN, that the fingerprints or faces have
		/// changed.</param>
		/// <param name="TurnsOnBiometrics">If the PIN confirms turning biometric unlock on or off, or completes a reset that
		/// turned it on.</param>
		/// <returns>A task that completes when the binding is made, or found not needed.</returns>
		private async Task BindAfterPinAsync(bool WasToldOfChange, bool TurnsOnBiometrics)
		{
			try
			{
				bool CanBindNow = this.platformSpecific.SupportsStrongBiometricAuthentication;
				if (!CanBindNow)
					return;

				BiometricBindingState Binding = await this.GetBindingStateAsync();
				if (!BiometricBindingPolicy.ShouldBindAfterPin(Binding, WasToldOfChange, TurnsOnBiometrics, CanBindNow))
					return;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return;
			}

			await this.MakeBindingAsync();
		}

		/// <summary>
		/// Binds the fingerprints and faces on the phone now, and keeps the binding for the stored profile. It never throws: a
		/// binding that cannot be made is logged, and nothing is bound.
		/// </summary>
		/// <returns>A task that completes when the binding is made, or could not be made.</returns>
		private async Task MakeBindingAsync()
		{
			try
			{
				string? NewBinding = await this.platformSpecific.CreateBiometricBindingAsync();
				if (NewBinding is null)
					return;

				string? ProfileId = await this.lockoutSeal.GetProfileIdAsync();
				await this.lockoutSeal.SaveBindingNoteAsync(BiometricBindingPolicy.FormatNote(ProfileId, NewBinding));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Reads a value the service stored sealed, see <see cref="RecordSeal"/>.
		/// </summary>
		/// <param name="Store">Where the value is kept.</param>
		/// <returns>The value, or null if none is stored. A value that cannot be read, or whose seal does not match, throws.</returns>
		private async Task<string?> LoadSealedAsync(SettingsTextStore Store)
		{
			string? Sealed = await Store.LoadAsync();
			if (Sealed is null)
				return null;

			byte[] Key = await this.lockoutSeal.LoadKeyAsync()
				?? throw new InvalidDataException("A stored value cannot be checked, since the key of its seal is missing.");

			return RecordSeal.Open(Sealed, Key) ?? throw new InvalidDataException("A stored value does not match its seal.");
		}

		/// <summary>
		/// Stores a value sealed, see <see cref="RecordSeal"/>. A value that cannot be stored throws.
		/// </summary>
		/// <param name="Store">Where the value is kept.</param>
		/// <param name="Value">The value.</param>
		/// <returns>A task that completes when the value is stored.</returns>
		private async Task SaveSealedAsync(SettingsTextStore Store, string Value)
		{
			byte[] Key = await this.lockoutSeal.GetOrCreateKeyAsync();
			await Store.SaveAsync(RecordSeal.Seal(Value, Key));
		}

		#endregion

		#region Forgotten PIN

		/// <inheritdoc/>
		public bool OffersForgotPin => UnlockPolicy.OffersForgotPin(
			this.platformSpecific.SupportsStrongBiometricAuthentication,
			this.platformSpecific.HasStrongBiometricHardware);

		/// <inheritdoc/>
		public bool UsesFaceBiometrics => this.platformSpecific.GetBiometricMethod() is BiometricMethod.FaceId or BiometricMethod.Face;

		/// <inheritdoc/>
		public async Task<PinResetOffer> GetPinResetOfferAsync()
		{
			bool StrongAvailable = this.platformSpecific.SupportsStrongBiometricAuthentication;
			BiometricBindingState Binding = StrongAvailable
				? await this.GetBindingStateAsync()
				: BiometricBindingState.Unavailable;

			return UnlockPolicy.ChooseResetOffer(this.tagProfile.AuthenticationMethod, StrongAvailable, Binding);
		}

		/// <summary>
		/// Gets whether a forgotten PIN can be reset now, as <see cref="BiometricBindingPolicy.MayResetWithBiometrics"/> decides:
		/// the phone can do a strong check, and, while biometric unlock is on, the fingerprints and faces on it are the ones the
		/// PIN last bound.
		/// </summary>
		/// <returns>If a reset may be offered.</returns>
		private async Task<bool> MayResetWithBiometricsAsync()
		{
			bool StrongAvailable = this.platformSpecific.SupportsStrongBiometricAuthentication;
			if (!StrongAvailable)
				return false;

			AuthenticationMethod Method = this.tagProfile.AuthenticationMethod;
			BiometricBindingState Binding = BiometricBindingPolicy.UsesBoundCheckForReset(Method)
				? await this.GetBindingStateAsync()
				: BiometricBindingState.Unavailable;

			return BiometricBindingPolicy.MayResetWithBiometrics(Method, StrongAvailable, Binding);
		}

		/// <inheritdoc/>
		public async Task<bool> ResetForgottenPinAsync()
		{
			try
			{
				return await this.promptGate.RunAsync<bool>(this.ResetForgottenPinCoreAsync, false, promptWaitLimit, this.shutdown);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
			}
		}

		/// <summary>
		/// Verifies the user with a fresh strong fingerprint or face check, marks the reset, and takes them to define a new PIN.
		/// While biometric unlock is on, the check is bound to the fingerprints and faces the PIN last bound, or, while nothing
		/// was bound yet, as right after an update, it is a plain strong check and the new PIN binds; while it is off, a plain
		/// strong check turns it on, as the owner chose. Nothing is cleared or turned on yet: that happens when the new PIN is
		/// saved, see <see cref="CompletePinResetAsync"/>. Leaving or killing the app before then keeps the old PIN, its lock and
		/// the unlock method as they were.
		/// </summary>
		/// <param name="Token">Cancels the check.</param>
		/// <returns>If the user was verified and is being taken to define a new PIN.</returns>
		private async Task<bool> ResetForgottenPinCoreAsync(CancellationToken Token)
		{
			if (!await this.MayResetWithBiometricsAsync())
				return false;

			bool StrongAvailable = this.platformSpecific.SupportsStrongBiometricAuthentication;
			AuthenticationMethod Method = this.tagProfile.AuthenticationMethod;
			BiometricBindingState Binding = BiometricBindingPolicy.UsesBoundCheckForReset(Method)
				? await this.GetBindingStateAsync()
				: BiometricBindingState.Unavailable;
			bool IsBound = BiometricBindingPolicy.UsesBoundCheckForReset(Method, Binding);
			BoundBiometricResult Result = await this.VerifyStrongBiometricsForResetAsync(IsBound, Token);
			if (!UnlockPolicy.MayResetPin(StrongAvailable, Result == BoundBiometricResult.Verified))
				return false;

			try
			{
				await this.SaveSealedAsync(this.resetMarkerStore,
					PendingPinReset.Start(PendingPinReset.NewResetId(), this.tagProfile.LocalPasswordHash));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await this.ShowResetNotStartedAsync(Ex);
				return false;
			}

			// The user is sent to define a new PIN, so no prompt that waits may run over it.
			this.promptGate.RefuseWaiting();

			while (this.popupService.HasOpenPopups)
				await this.popupService.PopAsync();

			await ServiceRef.NavigationService.SetRootAsync(
				nameof(OnboardingPage),
				new OnboardingNavigationArgs() { Scenario = OnboardingScenario.ChangePin });

			return true;
		}

		/// <summary>
		/// The strong fingerprint or face check that allows a new PIN without the old one, at this moment. While biometric unlock
		/// is on, it is bound to the fingerprints and faces that were on the phone when the PIN last bound them: on Android
		/// through a Keystore key that the phone deletes when one is added, on iOS by comparing the state of Touch ID or Face ID
		/// with the bound one. One added since, by someone who knows the phone's own PIN, cannot then reset the app PIN. A prompt
		/// that has not answered within two minutes counts as failed.
		/// </summary>
		/// <param name="IsBound">If the check is bound; otherwise it is a plain strong check.</param>
		/// <param name="Token">Cancels the check.</param>
		/// <returns>The result.</returns>
		private async Task<BoundBiometricResult> VerifyStrongBiometricsForResetAsync(bool IsBound, CancellationToken Token)
		{
			using CancellationTokenSource Limit = CancellationTokenSource.CreateLinkedTokenSource(Token);
			Limit.CancelAfter(biometricPromptLimit);

			try
			{
				string Title = this.localizer[nameof(AppResources.ResetPinBiometricsTitle)];
				string Description = this.localizer[nameof(AppResources.ForgotPinBiometricsDescription)];
				string Cancel = this.localizer[nameof(AppResources.Cancel)];

				Task<BoundBiometricResult> Prompt = IsBound
					? this.PromptBoundBiometricsAsync(Title, null, Description, Cancel, Limit.Token)
					: this.PromptUnboundBiometricsAsync(true, Title, null, Description, Cancel, Limit.Token);

				Task Finished = await Task.WhenAny(Prompt, Task.Delay(System.Threading.Timeout.InfiniteTimeSpan, Limit.Token));

				return Finished == Prompt ? await Prompt : BoundBiometricResult.Failed;
			}
			finally
			{
				Limit.Cancel();
			}
		}

		/// <inheritdoc/>
		public async Task CompletePinResetAsync()
		{
			bool Completed = false;

			try
			{
				Completed = await PendingPinReset.CompleteAsync(this);
			}
			catch (Exception Ex)
			{
				// The lock stays until the new PIN is saved; a later check finishes the reset.
				ServiceRef.LogService.LogException(Ex);
			}

			// A PIN that was just set shows who the user is, so the fingerprints and faces on the phone are bound now if they never
			// were, and bound again when a reset has just turned biometric unlock on after a fresh strong check.
			await this.BindAfterPinAsync(false, Completed);
		}

		/// <summary>
		/// Finishes a reset whose new PIN is stored, at a lock check, for example after the app was killed during the reset. A
		/// mark or a stored profile that cannot be read leaves the lock in place.
		/// </summary>
		/// <returns>A task that completes when the reset is finished, or found not complete.</returns>
		private async Task ApplyCompletedPinResetAsync()
		{
			try
			{
				await PendingPinReset.ApplyIfCompleteAsync(this);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Removes the mark of a reset that was never completed. A failure is logged.
		/// </summary>
		private async Task TryRemoveMarkerAsync()
		{
			try
			{
				await this.resetMarkerStore.RemoveAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <inheritdoc/>
		string? IPinResetSteps.CurrentPinHash => this.tagProfile.LocalPasswordHash;

		/// <inheritdoc/>
		async Task<string?> IPinResetSteps.ReadStoredPinHashAsync()
		{
			// The same record the app loads the profile from: the first one stored.
			IEnumerable<TagConfiguration?> Configurations = await Database.Find<TagConfiguration>(0, 1);

			foreach (TagConfiguration? Configuration in Configurations)
			{
				if (Configuration is null)
					throw new InvalidDataException("The stored profile could not be read.");

				return Configuration.PinHash;
			}

			return null;
		}

		/// <inheritdoc/>
		Task<string?> IPinResetSteps.ReadMarkerAsync() => this.LoadSealedAsync(this.resetMarkerStore);

		/// <inheritdoc/>
		Task IPinResetSteps.WriteMarkerAsync(string Marker) => this.SaveSealedAsync(this.resetMarkerStore, Marker);

		/// <inheritdoc/>
		Task IPinResetSteps.RemoveMarkerAsync() => this.resetMarkerStore.RemoveAsync();

		/// <inheritdoc/>
		void IPinResetSteps.TurnOnBiometrics()
		{
			this.tagProfile.AuthenticationMethod = AuthenticationMethod.Fingerprint;
		}

		/// <inheritdoc/>
		async Task IPinResetSteps.SaveProfileAsync()
		{
			App? Current = App.Current;
			if (Current is null)
				throw new InvalidOperationException("The app is not running, so the profile with the new PIN cannot be saved.");

			await Current.ForceSaveAsync();
			await Database.Provider.Flush();
		}

		/// <inheritdoc/>
		async Task IPinResetSteps.ClearEarlierLockAsync()
		{
			await this.SetCurrentPasswordCounterAsync(0);
			await this.loginAuditor.UnblockAndReset(Constants.Password.RemoteEndpoint);
		}

		/// <inheritdoc/>
		Task<bool> IPinResetSteps.ClearLockAsync(string ResetId) => this.lockout.ResetAsync(true, ResetId);

		/// <inheritdoc/>
		Task<bool> IPinResetSteps.IsResetAppliedAsync(string ResetId) => this.lockout.HasAppliedResetAsync(ResetId);

		#endregion

		#region Lock

		/// <inheritdoc/>
		/// <remarks>
		/// The end of the next lock is the later of the app's own end and the end <see cref="LoginAuditor"/> will give it, as
		/// <see cref="GetLockStatusAsync"/> enforces.
		/// </remarks>
		public async Task<PinAttemptOutlook> GetPinAttemptOutlookAsync()
		{
			PinLockoutStatus Lock = await this.GetLockStatusAsync();
			if (Lock.IsLocked)
				return new PinAttemptOutlook(true, 0, Lock.LockedUntil);

			PinAttemptOutlook Outlook = await this.lockout.DescribeAsync();
			if (Outlook.LockEnd is DateTime End)
			{
				DateTime AuditorEnd = AuditorEndToUtc(End);
				if (AuditorEnd > End)
					Outlook = Outlook with { LockEnd = AuditorEnd };
			}

			return Outlook;
		}

		/// <summary>
		/// Gets whether the app is locked. A completed PIN reset is applied first. Then the stricter of the app's lock record
		/// and the earlier lock record kept by <see cref="LoginAuditor"/> wins: a lock for good in either one first, then a
		/// record that cannot be read, then the later end of a timed lock. Anything that cannot be read counts as a lock.
		/// </summary>
		/// <remarks>
		/// <see cref="LoginAuditor"/> compares its times, which are in UTC, with the phone's local time. Its timed lock therefore
		/// ends when the local clock reaches the end it computed, which is later than the app's own end west of UTC, and earlier
		/// east of it. The later of the two is kept.
		/// </remarks>
		/// <returns>The status.</returns>
		private async Task<PinLockoutStatus> GetLockStatusAsync()
		{
			await this.ApplyCompletedPinResetAsync();

			PinLockoutStatus Own = await this.lockout.GetStatusAsync();
			if (Own.IsBlockedForever)
				return Own;

			DateTime? Earlier;

			try
			{
				Earlier = await this.loginAuditor.GetEarliestLoginOpportunity(Constants.Password.RemoteEndpoint, Constants.Password.Protocol);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return PinLockoutStatus.Unreadable;
			}

			if (Earlier == DateTime.MaxValue)
			{
				if (!Own.IsUnreadable)
					await this.lockout.BlockForeverAsync();

				return PinLockoutStatus.Forever;
			}

			if (Own.IsUnreadable)
				return Own;

			PinLockoutStatus Auditor = Earlier is null
				? PinLockoutStatus.NotLocked
				: PinLockoutStatus.Until(AuditorEndToUtc(Earlier.Value));

			return UnlockPolicy.StricterOf(Own, Auditor);
		}

		/// <summary>
		/// Gets when a lock that <see cref="LoginAuditor"/> computed to end at a time really ends. It computes the end from times
		/// in UTC, but compares it with the phone's local time, so the lock ends when the local clock reaches that time.
		/// </summary>
		/// <param name="AuditorEnd">The end <see cref="LoginAuditor"/> computed.</param>
		/// <returns>When the lock ends, in UTC.</returns>
		private static DateTime AuditorEndToUtc(DateTime AuditorEnd)
		{
			return DateTime.SpecifyKind(AuditorEnd, DateTimeKind.Local).ToUniversalTime();
		}

		/// <summary>
		/// Gets the wrong PINs and the lock for good the app kept before the current lock record existed. Only the lock for good
		/// carries over into the new record; a timed lock the earlier record still holds is enforced through it. Either one that
		/// cannot be read throws, so the lock record is not made from state that only looks clear.
		/// </summary>
		/// <returns>The number of wrong PINs counted before, and if the app was locked for good.</returns>
		private async Task<(long Failures, bool BlockedForever)> LoadEarlierLockoutAsync()
		{
			long NotFound = 0;
			long Failures = await RuntimeSettings.GetAsync(Constants.Password.CurrentPasswordAttemptCounter, NotFound);
			DateTime? Earlier = await this.loginAuditor.GetEarliestLoginOpportunity(Constants.Password.RemoteEndpoint, Constants.Password.Protocol);

			return (Failures, Earlier == DateTime.MaxValue);
		}

		/// <summary>
		/// Logs a lock record that cannot be read or stored.
		/// </summary>
		/// <param name="Ex">What went wrong.</param>
		private static void ReportLockoutError(Exception Ex)
		{
			ServiceRef.LogService.LogException(Ex);
		}

		/// <summary>
		/// Logs a phone clock that is more than a day behind the latest time seen, which makes later locks last longer.
		/// </summary>
		/// <param name="Behind">How far the clock is behind.</param>
		private static void ReportClockBehind(TimeSpan Behind)
		{
			ServiceRef.LogService.LogWarning("The phone's clock is behind the latest time the app has seen, so PIN locks last longer.",
				new KeyValuePair<string, object?>("Behind", Behind.ToString()));
		}

		/// <inheritdoc/>
		public async Task<bool> CheckUserBlockingAsync()
		{
			try
			{
				return await this.promptGate.RunAsync<bool>(this.CheckUserBlockingCoreAsync, true, promptWaitLimit, this.shutdown);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return true;
			}
		}

		/// <summary>
		/// If the app is locked, tells the user when they can try again, offers a reset after a strong fingerprint or face
		/// check where the phone has one and its fingerprints and faces are the ones the PIN last bound, and otherwise closes
		/// the app.
		/// </summary>
		/// <param name="Token">Cancels the reset's check.</param>
		/// <returns>true if the user is blocked, or was taken to define a new PIN after a biometric reset; otherwise false.</returns>
		private async Task<bool> CheckUserBlockingCoreAsync(CancellationToken Token)
		{
			PinLockoutStatus Lock = await this.GetLockStatusAsync();
			if (!Lock.IsLocked)
				return false;

			string MessageAlert = this.GetLockMessage(Lock);

			if (await this.MayResetWithBiometricsAsync())
			{
				bool ResetPin = await this.alertService.AskAsync(
					this.localizer[nameof(AppResources.AlertAppLockedTitle)],
					MessageAlert,
					this.localizer[nameof(AppResources.AlertResetPinAction)],
					this.localizer[nameof(AppResources.Close)],
					AlertMark.Lock);

				if (ResetPin && await this.ConfirmPinResetAsync() && await this.ResetForgottenPinCoreAsync(Token))
					return true;
			}
			else
			{
				AlertRequest Request = new(AlertKind.Notice, this.localizer[nameof(AppResources.AlertAppLockedTitle)], MessageAlert)
				{
					Mark = AlertMark.Lock
				};

				await this.alertService.ShowAsync(Request);
			}

			await this.CloseApplicationAsync();
			return true;
		}

		/// <summary>
		/// Asks the user to confirm a reset from the lock message, before the strong check.
		/// </summary>
		/// <returns>If the user wants to continue.</returns>
		private Task<bool> ConfirmPinResetAsync()
		{
			return this.alertService.AskAsync(
				this.localizer[nameof(AppResources.AlertResetPinTitle)],
				this.localizer[nameof(AppResources.AlertResetPinBody)],
				this.localizer[nameof(AppResources.AlertResetPinAction)],
				Mark: AlertMark.Lock);
		}

		/// <summary>
		/// Gets the message that tells a locked-out user when they can try again.
		/// </summary>
		/// <param name="Lock">The lock.</param>
		/// <returns>The message.</returns>
		private string GetLockMessage(PinLockoutStatus Lock)
		{
			if (Lock.IsUnreadable)
				return this.localizer[nameof(AppResources.UnlockLockUnreadable)];

			DateTime LocalEnd = Lock.IsBlockedForever || Lock.LockedUntil is null
				? DateTime.MaxValue
				: Lock.LockedUntil.Value.ToLocalTime();

			return UnlockPolicy.DescribeLock(LocalEnd, DateTime.Today) switch
			{
				PinLockState.LockedForever => this.localizer[nameof(AppResources.PasswordIsInvalidAplicationBlockedForever)],
				PinLockState.LockedUntilLaterToday => this.localizer[nameof(AppResources.PasswordIsInvalidAplicationBlocked),
					LocalEnd.ToString("t", CultureInfo.CurrentCulture)],
				PinLockState.LockedUntilTomorrow => this.localizer[nameof(AppResources.PasswordIsInvalidAplicationBlockedTillTomorrow),
					LocalEnd.ToString("t", CultureInfo.CurrentCulture)],
				_ => this.localizer[nameof(AppResources.PasswordIsInvalidAplicationBlocked),
					LocalEnd.ToString("g", CultureInfo.CurrentCulture)]
			};
		}

		/// <inheritdoc/>
		/// <remarks>
		/// While the app is locked in any way, the PIN is not compared and the attempt is not counted. One PIN is checked at a
		/// time, from the lock check to the record of the result, so two quick tries cannot both pass the same lock check.
		/// The attempt is stored on the disk as open before the PIN is compared, and counts as a wrong PIN unless an accepted
		/// PIN takes it back, so ending the app or cutting the power before the result is stored never takes a wrong PIN back.
		/// When the attempt cannot be stored, the PIN is not compared.
		/// </remarks>
		public async Task<bool> CheckPasswordAndUnblockUserAsync(string Password)
		{
			if (string.IsNullOrEmpty(Password) || !this.tagProfile.HasLocalPassword)
				return false;

			try
			{
				await this.pinCheck.WaitAsync(this.shutdown);
			}
			catch (OperationCanceledException)
			{
				return false;
			}

			try
			{
				// The check may have been let in just as the app shut down; then it is not started.
				if (this.shutdown.IsCancellationRequested)
					return false;

				PinLockoutStatus Lock = await this.GetLockStatusAsync();
				if (!UnlockPolicy.MayComparePin(Lock))
					return false;

				if (!await this.lockout.BeginAttemptAsync())
					return false;

				if (this.tagProfile.ComputePasswordHash(Password) == this.tagProfile.LocalPasswordHash)
				{
					// The open attempt is taken back at once, so the app dying before the record is cleared can't count a
					// right PIN as wrong.
					await this.lockout.EndAcceptedAttemptAsync();
					await this.RecordConfirmationAsync(ConfirmationKind.Pin);
					return true;
				}
				else
				{
					await this.UserAuthenticationFailedAsync();
					return false;
				}
			}
			finally
			{
				this.pinCheck.Release();
			}
		}

		/// <summary>
		/// Clears the record of wrong PINs, the count and the earlier lock record, after the PIN or a strong check was accepted.
		/// A reset of a forgotten PIN clears them in the other order, see <see cref="PendingPinReset"/>.
		/// </summary>
		/// <param name="ClearsPermanentBlock">If a lock for good is cleared too.</param>
		/// <returns>If the record of wrong PINs was cleared and stored.</returns>
		private async Task<bool> ClearLockoutAsync(bool ClearsPermanentBlock)
		{
			bool Cleared = await this.lockout.ResetAsync(ClearsPermanentBlock);
			if (!Cleared)
				return false;

			await this.SetCurrentPasswordCounterAsync(0);
			await this.loginAuditor.UnblockAndReset(Constants.Password.RemoteEndpoint);

			return true;
		}

		/// <summary>
		/// Records a wrong PIN. It also ends the few minutes in which an earlier confirmation still holds.
		/// </summary>
		private async Task UserAuthenticationFailedAsync()
		{
			this.lastAuthenticationTime = DateTime.MinValue;

			await this.lockout.RecordFailureAsync();
			await this.loginAuditor.ProcessLoginFailure(Constants.Password.RemoteEndpoint, Constants.Password.Protocol, DateTime.UtcNow, Constants.Password.Reason);
			long CurrentCounter = await this.GetCurrentPasswordCounterAsync();
			CurrentCounter++;
			await this.SetCurrentPasswordCounterAsync(CurrentCounter);
		}

		/// <inheritdoc/>
		public async Task<long> GetCurrentPasswordCounterAsync()
		{
			return await this.settingsService.RestoreLongState(Constants.Password.CurrentPasswordAttemptCounter);
		}

		private async Task SetCurrentPasswordCounterAsync(long counter)
		{
			await this.settingsService.SaveState(Constants.Password.CurrentPasswordAttemptCounter, counter);
		}

		private async Task CloseApplicationAsync()
		{
			try
			{
				await this.platformSpecific.CloseApplication();
			}
			catch
			{
				Environment.Exit(0);
			}
		}

		#endregion

		#region IDisposable Implementation
		private bool isDisposed = false;

		/// <inheritdoc/>
		public void Dispose()
		{
			this.Dispose(disposing: true);
			GC.SuppressFinalize(this);
		}

		/// <summary>
		/// <see cref="IDisposableAsync.Dispose"/>
		/// </summary>
		protected virtual void Dispose(bool disposing)
		{
			if (disposing)
				this.DisposeAsync().AsTask().Wait();
		}


		/// <summary>
		/// <see cref="IDisposableAsync.Dispose"/>
		/// </summary>
		/// <remarks>
		/// Waiting and running prompts are cancelled and refused. The gate keeps its resources until no prompt holds it. The
		/// semaphores of the PIN check and of the lock record are not disposed, so a check still running can finish.
		/// </remarks>
		public virtual async ValueTask DisposeAsync()
		{
			if (this.isDisposed)
				return;

			this.isDisposed = true;

			await this.disposal.CancelAsync();
			this.promptGate.Dispose();

			await this.loginAuditor.DisposeAsync();
			this.disposal.Dispose();
		}

		#endregion
	}
}
