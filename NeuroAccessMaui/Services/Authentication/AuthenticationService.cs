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
	/// The decisions are made by <see cref="UnlockPolicy"/>, <see cref="PinLockoutRules"/> and <see cref="PendingPinReset"/>.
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
		private readonly IUiService uiService;
		private readonly IPopupService popupService;
		private readonly IPlatformSpecific platformSpecific;
		private readonly ISettingsService settingsService;
		private readonly IStringLocalizer localizer;
		private readonly LoginAuditor loginAuditor;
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

			this.uiService = ServiceRef.Provider.GetRequiredService<IUiService>();
			this.popupService = ServiceRef.Provider.GetRequiredService<IPopupService>();
			this.platformSpecific = ServiceRef.Provider.GetRequiredService<IPlatformSpecific>();
			this.loginAuditor = new LoginAuditor(Constants.Password.LogAuditorObjectID, loginIntervals);
			this.settingsService = ServiceRef.Provider.GetRequiredService<ISettingsService>();
			this.localizer = ServiceRef.Localizer;
			this.shutdown = this.disposal.Token;
			this.lockout = new PinLockoutTracker(
				new PinLockoutRules(pinLockSteps),
				new SettingsTextStore("PinLockoutState"),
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
			bool StrongAvailable = this.platformSpecific.SupportsStrongBiometricAuthentication;

			switch (UnlockPolicy.ChoosePinEntryMethod(HasPin, StrongAvailable))
			{
				case UnlockMethod.Pin:
					return await this.InputPasswordInternalAsync(Purpose, false, Token);

				case UnlockMethod.StrongBiometrics:
					bool Verified = await this.PromptBiometricsAsync(Purpose, true, false, Token);
					if (UnlockPolicy.AfterBiometrics(Verified, true, false) == UnlockOutcome.DefineNewPin)
						await this.ForcePasswordRecoveryAsync();
					return null;

				default:
					await this.ShowNoPinMessageAsync();
					return null;
			}
		}

		/// <summary>
		/// Shows the PIN sheet and waits for the user to enter the PIN, confirm with the fingerprint or face, or cancel. While
		/// the app is locked, the sheet is not shown: the user is told when they can try again.
		/// </summary>
		/// <param name="Purpose">Why the user is asked.</param>
		/// <param name="OffersBiometrics">If the sheet offers the fingerprint or face instead.</param>
		/// <param name="Token">Cancels the prompt when the service shuts down.</param>
		/// <returns>The PIN, an empty string after a biometric check, or null if cancelled, locked or without a stored PIN.</returns>
		private async Task<string?> InputPasswordInternalAsync(AuthenticationPurpose Purpose, bool OffersBiometrics, CancellationToken Token)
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

				CheckPasswordViewModel ViewModel = new(Purpose, OffersBiometrics);
				string? Result = await this.popupService.PushAsync<CheckPasswordPopup, CheckPasswordViewModel, string>(ViewModel, new PopupOptions
				{
					Placement = PopupPlacement.Bottom,
					ShowTransition = PopupTransition.SlideUp,
					CloseOnBackButton = true,
					CloseOnBackgroundTap = true
				});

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
			// MainThread is needed for Maui UI operations
			TaskCompletionSource<bool> Tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

			MainThread.BeginInvokeOnMainThread(async () =>
			{
				try
				{
					bool Result = await this.promptGate.RunAsync(
						Token => this.AuthenticateUserOnMainThreadAsync(Purpose, Force, Token), false, promptWaitLimit, this.shutdown);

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
		/// Asks the user to confirm who they are, as <see cref="UnlockPolicy"/> decides. Runs on the main thread, one prompt at a
		/// time.
		/// </summary>
		/// <param name="Purpose">Why the user is asked.</param>
		/// <param name="Force">If the user is asked even if a prompt succeeded in the last few minutes.</param>
		/// <param name="Token">Cancels the prompt when the service shuts down.</param>
		/// <returns>If the user confirmed who they are.</returns>
		private async Task<bool> AuthenticateUserOnMainThreadAsync(AuthenticationPurpose Purpose, bool Force, CancellationToken Token)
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

			// The user's chosen method is never changed here. A phone that cannot check biometrics right now only makes this
			// request use the PIN.
			AuthenticationMethod ChosenMethod = this.tagProfile.AuthenticationMethod;
			bool BiometricsAvailable = this.platformSpecific.SupportsFingerprintAuthentication;
			bool StrongAvailable = this.platformSpecific.SupportsStrongBiometricAuthentication;
			bool RequiresStrong = UnlockPolicy.RequiresStrongConfirmation(Purpose);
			bool HasPin = this.tagProfile.HasLocalPassword;
			UnlockMethod Method = UnlockPolicy.ChooseMethod(ChosenMethod, BiometricsAvailable, StrongAvailable, HasPin, RequiresStrong);

			if (Method is UnlockMethod.Biometrics or UnlockMethod.StrongBiometrics)
			{
				bool Strong = Method == UnlockMethod.StrongBiometrics;
				bool Succeeded = await this.PromptBiometricsAsync(Purpose, Strong, HasPin, Token);

				switch (UnlockPolicy.AfterBiometrics(Succeeded, Strong, HasPin))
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
					bool OffersBiometrics = UnlockPolicy.OffersBiometricsOnPinSheet(ChosenMethod, BiometricsAvailable, StrongAvailable, RequiresStrong);
					return await this.InputPasswordInternalAsync(Purpose, OffersBiometrics, Token) is not null;

				default:
					await this.ShowNoPinMessageAsync();
					return false;
			}
		}

		/// <inheritdoc/>
		/// <remarks>
		/// Only called from the PIN sheet, which is shown inside a prompt that already holds the one-prompt-at-a-time gate.
		/// </remarks>
		public async Task<bool> AuthenticateWithBiometricsAsync(AuthenticationPurpose Purpose)
		{
			try
			{
				PinLockoutStatus Lock = await this.GetLockStatusAsync();
				if (!UnlockPolicy.MayUseBiometrics(Lock))
					return false;

				bool RequiresStrong = UnlockPolicy.RequiresStrongConfirmation(Purpose);
				bool BiometricsAvailable = this.platformSpecific.SupportsFingerprintAuthentication;
				bool StrongAvailable = this.platformSpecific.SupportsStrongBiometricAuthentication;

				if (!UnlockPolicy.OffersBiometricsOnPinSheet(this.tagProfile.AuthenticationMethod, BiometricsAvailable, StrongAvailable,
					RequiresStrong))
				{
					return false;
				}

				if (!await this.PromptBiometricsAsync(Purpose, RequiresStrong, true, this.shutdown))
					return false;

				await this.RecordConfirmationAsync(RequiresStrong ? ConfirmationKind.StrongBiometrics : ConfirmationKind.WeakBiometrics);
				return true;
			}
			catch (OperationCanceledException)
			{
				return false;
			}
		}

		/// <summary>
		/// Shows the phone's fingerprint or face prompt, with texts for the purpose. Its cancel button leads to the PIN, if
		/// there is one. A prompt that has not answered within two minutes, or is cancelled, counts as failed.
		/// </summary>
		/// <param name="Purpose">Why the user is asked.</param>
		/// <param name="Strong">If only a strong biometric check is accepted.</param>
		/// <param name="HasPin">If an app PIN is stored to fall back on.</param>
		/// <param name="Token">Cancels the prompt.</param>
		/// <returns>If the check succeeded.</returns>
		private async Task<bool> PromptBiometricsAsync(AuthenticationPurpose Purpose, bool Strong, bool HasPin, CancellationToken Token)
		{
			AuthenticationPromptKind Kind = UnlockPolicy.GetPromptKind(Purpose);
			string Title = Kind == AuthenticationPromptKind.Sign
				? this.localizer[nameof(AppResources.UnlockBiometricsSignTitle)]
				: this.localizer[nameof(AppResources.UnlockBiometricsTitle)];
			string Description = this.GetBiometricsDescription(Kind);
			string Cancel = HasPin
				? this.localizer[nameof(AppResources.UnlockUsePinInstead)]
				: this.localizer[nameof(AppResources.Cancel)];

			using CancellationTokenSource Limit = CancellationTokenSource.CreateLinkedTokenSource(Token);
			Limit.CancelAfter(biometricPromptLimit);

			try
			{
				Task<bool> Prompt = Strong
					? this.platformSpecific.AuthenticateUserStrongBiometricAsync(Title, null, Description, Cancel, Limit.Token)
					: this.platformSpecific.AuthenticateUserFingerprint(Title, null, Description, Cancel, Limit.Token);

				// A prompt that never answers, for example one the phone never showed, must not hold the gate for good.
				Task Finished = await Task.WhenAny(Prompt, Task.Delay(System.Threading.Timeout.InfiniteTimeSpan, Limit.Token));

				return Finished == Prompt && await Prompt;
			}
			finally
			{
				Limit.Cancel();
			}
		}

		/// <summary>
		/// Gets the text below the title of the phone's fingerprint or face prompt.
		/// </summary>
		/// <param name="Kind">The kind of prompt.</param>
		/// <returns>The text.</returns>
		private string GetBiometricsDescription(AuthenticationPromptKind Kind)
		{
			if (Kind == AuthenticationPromptKind.Sign)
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
			await this.uiService.DisplayAlert(
				this.localizer[nameof(AppResources.ErrorTitle)],
				this.localizer[nameof(AppResources.UnlockNoPinNoStrongBiometrics)]);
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
				await this.resetMarkerStore.SaveAsync(PendingPinReset.Start(this.tagProfile.LocalPasswordHash));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await this.uiService.DisplayException(Ex);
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

		#region Forgotten PIN

		/// <inheritdoc/>
		public bool CanResetPinWithBiometrics => this.platformSpecific.SupportsStrongBiometricAuthentication;

		/// <inheritdoc/>
		public bool OffersForgotPin => UnlockPolicy.OffersForgotPin(
			this.platformSpecific.SupportsStrongBiometricAuthentication,
			this.platformSpecific.HasStrongBiometricHardware);

		/// <inheritdoc/>
		public bool UsesFaceBiometrics => this.platformSpecific.GetBiometricMethod() is BiometricMethod.FaceId or BiometricMethod.Face;

		/// <inheritdoc/>
		public PinResetOffer GetPinResetOffer()
		{
			return UnlockPolicy.ChooseResetOffer(this.tagProfile.AuthenticationMethod, this.platformSpecific.SupportsStrongBiometricAuthentication);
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
		/// Verifies the user with a strong fingerprint or face check, marks the reset, and takes them to define a new PIN.
		/// Nothing is cleared or turned on yet: that happens when the new PIN is saved, see <see cref="CompletePinResetAsync"/>.
		/// Leaving or killing the app before then keeps the old PIN, its lock and the unlock method as they were.
		/// </summary>
		/// <param name="Token">Cancels the check.</param>
		/// <returns>If the user was verified and is being taken to define a new PIN.</returns>
		private async Task<bool> ResetForgottenPinCoreAsync(CancellationToken Token)
		{
			bool StrongAvailable = this.CanResetPinWithBiometrics;
			if (!StrongAvailable)
				return false;

			bool Verified = await this.VerifyStrongBiometricsForResetAsync(Token);
			if (!UnlockPolicy.MayResetPin(StrongAvailable, Verified))
				return false;

			try
			{
				await this.resetMarkerStore.SaveAsync(PendingPinReset.Start(this.tagProfile.LocalPasswordHash));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await this.uiService.DisplayException(Ex);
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
		/// The strong fingerprint or face check that allows a new PIN without the old one, at this moment. A prompt that has not
		/// answered within two minutes counts as failed.
		/// </summary>
		/// <remarks>
		/// This is where the reset can be bound to the fingerprints and faces enrolled on the phone, so that one added later by
		/// someone who knows the phone's own PIN cannot reset the app PIN. On Android that is a Keystore key created with
		/// setInvalidatedByBiometricEnrollment(true) and used through a CryptoObject in the prompt; on iOS it is a comparison of
		/// LAContext.EvaluatedPolicyDomainState with the value saved when biometric unlock was turned on. When the binding is
		/// broken, the reset would be refused here.
		/// </remarks>
		/// <param name="Token">Cancels the check.</param>
		/// <returns>If the check succeeded.</returns>
		private async Task<bool> VerifyStrongBiometricsForResetAsync(CancellationToken Token)
		{
			using CancellationTokenSource Limit = CancellationTokenSource.CreateLinkedTokenSource(Token);
			Limit.CancelAfter(biometricPromptLimit);

			try
			{
				Task<bool> Prompt = this.platformSpecific.AuthenticateUserStrongBiometricAsync(
					this.localizer[nameof(AppResources.ResetPinBiometricsTitle)],
					null,
					this.localizer[nameof(AppResources.ForgotPinBiometricsDescription)],
					this.localizer[nameof(AppResources.Cancel)],
					Limit.Token);

				Task Finished = await Task.WhenAny(Prompt, Task.Delay(System.Threading.Timeout.InfiniteTimeSpan, Limit.Token));

				return Finished == Prompt && await Prompt;
			}
			finally
			{
				Limit.Cancel();
			}
		}

		/// <inheritdoc/>
		public async Task CompletePinResetAsync()
		{
			try
			{
				await PendingPinReset.CompleteAsync(this);
			}
			catch (Exception Ex)
			{
				// The lock stays until the new PIN is saved; a later check finishes the reset.
				ServiceRef.LogService.LogException(Ex);
			}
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
		Task<string?> IPinResetSteps.ReadMarkerAsync() => this.resetMarkerStore.LoadAsync();

		/// <inheritdoc/>
		Task IPinResetSteps.WriteMarkerAsync(string Marker) => this.resetMarkerStore.SaveAsync(Marker);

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
		Task<bool> IPinResetSteps.ClearLockAsync() => this.ClearLockoutAsync(true);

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
		/// Gets the wrong PINs and the lock for good the app kept before the current lock record existed. Either one that
		/// cannot be read throws, so the lock record is not made from a count that only looks like zero.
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
		/// check where the phone has one, and otherwise closes the app.
		/// </summary>
		/// <param name="Token">Cancels the reset's check.</param>
		/// <returns>true if the user is blocked, or was taken to define a new PIN after a biometric reset; otherwise false.</returns>
		private async Task<bool> CheckUserBlockingCoreAsync(CancellationToken Token)
		{
			PinLockoutStatus Lock = await this.GetLockStatusAsync();
			if (!Lock.IsLocked)
				return false;

			string MessageAlert = this.GetLockMessage(Lock);

			if (this.CanResetPinWithBiometrics)
			{
				bool ResetPin = await this.uiService.DisplayAlert(
					this.localizer[nameof(AppResources.ErrorTitle)],
					MessageAlert,
					this.localizer[nameof(AppResources.ResetPinWithBiometrics)],
					this.localizer[nameof(AppResources.Close)]);

				if (ResetPin && await this.ConfirmPinResetAsync() && await this.ResetForgottenPinCoreAsync(Token))
					return true;
			}
			else
			{
				await this.uiService.DisplayAlert(this.localizer[nameof(AppResources.ErrorTitle)], MessageAlert);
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
			return this.uiService.DisplayAlert(
				this.localizer[nameof(AppResources.ForgotPin)],
				this.localizer[nameof(AppResources.ForgotPinWarning)],
				this.localizer[nameof(AppResources.Continue)],
				this.localizer[nameof(AppResources.Cancel)]);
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
				PinLockoutStatus Lock = await this.GetLockStatusAsync();
				if (!UnlockPolicy.MayComparePin(Lock))
					return false;

				if (this.tagProfile.ComputePasswordHash(Password) == this.tagProfile.LocalPasswordHash)
				{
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
		/// Clears the record of wrong PINs, the count and the earlier lock record.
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
		/// Waiting and running prompts are cancelled and refused. The gate keeps its resources until no prompt holds it.
		/// </remarks>
		public virtual async ValueTask DisposeAsync()
		{
			if (this.isDisposed)
				return;

			this.isDisposed = true;

			await this.disposal.CancelAsync();
			this.promptGate.Dispose();

			await this.loginAuditor.DisposeAsync();
			this.lockout.Dispose();
			this.disposal.Dispose();
		}

		#endregion
	}
}
