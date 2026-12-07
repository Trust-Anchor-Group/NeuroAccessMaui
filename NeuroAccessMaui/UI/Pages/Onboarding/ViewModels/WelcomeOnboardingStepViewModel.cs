using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.ApplicationModel;
using NeuroAccessMaui;
using NeuroAccessMaui.Links;
using NeuroAccessMaui.Models;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.Services.UI.QR;
using NeuroAccessMaui.Services.Xmpp;
using NeuroAccessMaui.UI.Pages.Onboarding;
using NeuroAccessMaui.UI.Pages.Onboarding.Views;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Onboarding.ViewModels
{
	/// <summary>
	/// Provides state and logic for the welcome onboarding step, including invite and QR handling.
	/// </summary>
	/// <remarks>
	/// Invitation codes contain the key that decrypts the invitation, so neither the code nor the invitation contents are logged.
	/// </remarks>
	public partial class WelcomeOnboardingStepViewModel : BaseOnboardingStepViewModel
	{
		private const int inviteCodeDebounceMs = 500;

		private readonly IQrService qrService;
		private readonly ILinkService linkService;
		private CancellationTokenSource? inviteCodeCts;
		private bool autoAdvanced;

		/// <summary>
		/// Initializes a new instance of the <see cref="WelcomeOnboardingStepViewModel"/> class using the registered QR and link services.
		/// </summary>
		public WelcomeOnboardingStepViewModel()
			: this(QrCode.GetQrService(), QrCode.GetLinkService())
		{
		}

		/// <summary>
		/// Initializes a new instance of the <see cref="WelcomeOnboardingStepViewModel"/> class.
		/// </summary>
		/// <param name="QrService">Scans invitation codes and prepares them before the scanner closes.</param>
		/// <param name="LinkService">Reads and validates invitations that are pasted or opened as links.</param>
		public WelcomeOnboardingStepViewModel(IQrService QrService, ILinkService LinkService) : base(OnboardingStep.Welcome)
		{
			this.qrService = QrService;
			this.linkService = LinkService;
		}

		/// <summary>
		/// Gets or sets a value indicating whether the welcome content is in its initial loading state.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsBusy))]
		private bool isLoading = true;

		/// <summary>
		/// Gets or sets the invite code entered or scanned by the user.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsInviteError))]
		private string? inviteCode;

		/// <summary>
		/// Gets or sets a value indicating whether the current invite code passes basic validation.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsInviteError))]
		private bool inviteCodeIsValid = true;

		/// <summary>
		/// If the field for an invite code is shown, after the user chose "I have an invite code".
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsScanShown), nameof(ShowsChoices))]
		private bool isInviteShown;

		/// <summary>
		/// If how to move from an old phone is shown, after the user chose "From my old phone".
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsScanShown), nameof(ShowsChoices))]
		private bool isTransferShown;

		/// <summary>
		/// Gets or sets a value indicating whether an invite payload is currently being processed.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsBusy))]
		private bool isProcessingInvite;

		/// <summary>
		/// Gets the localized title of the welcome step: the question the ways to start answer.
		/// </summary>
		public override string Title => ServiceRef.Localizer[nameof(AppResources.SignUpWelcomeQuestion)];

		/// <summary>
		/// If the button that scans a code is shown: with the invite code field, and with how to move from an old phone.
		/// </summary>
		public bool IsScanShown => this.IsInviteShown || this.IsTransferShown;

		/// <summary>
		/// If the ways to start are shown. They give way to the invite code field, or to how to move from an old phone, until
		/// the user goes back to them.
		/// </summary>
		public bool ShowsChoices => !this.IsScanShown;

		/// <summary>
		/// What screen readers say for the welcome and the app's name, such as "Welcome to Neuro-Access".
		/// </summary>
		public string WelcomeDescription => ServiceRef.Localizer[nameof(AppResources.SignUpWelcomeTo)] + " " + Constants.Application.Name;

		/// <summary>
		/// The word of the app's name shown beside the logo. It is a name, so it isn't translated.
		/// </summary>
		public string BrandWord => Constants.Application.BrandWord;

		/// <summary>
		/// If the invite code in the field is shown as not valid. A problem with a scanned code or a link is told in a
		/// message instead, so it never shows under an empty field.
		/// </summary>
		public bool ShowsInviteError => !this.InviteCodeIsValid && !string.IsNullOrWhiteSpace(this.InviteCode);

		/// <summary>
		/// Gets the text displayed on the (unused) next button.
		/// </summary>
		public override string NextButtonText => string.Empty; // Not used.

		/// <summary>
		/// Gets a value indicating whether manual continuation is allowed.
		/// </summary>
		public bool CanContinue => false; // Manual button disabled.

		/// <summary>
		/// Gets a value indicating whether the welcome step is initializing or processing invite data.
		/// </summary>
		public new bool IsBusy => this.IsLoading || this.IsProcessingInvite;

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();
			LocalizationManager.Current.PropertyChanged += this.LocalizationManager_PropertyChanged;
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			LocalizationManager.Current.PropertyChanged -= this.LocalizationManager_PropertyChanged;
			await base.OnDisposeAsync();
		}

		/// <summary>
		/// Updates the spoken welcome, which is put together in code, when the app's language changes.
		/// </summary>
		/// <param name="Sender">The localization manager.</param>
		/// <param name="E">Which property changed.</param>
		private void LocalizationManager_PropertyChanged(object? Sender, PropertyChangedEventArgs E)
		{
			MainThread.BeginInvokeOnMainThread(() => this.OnPropertyChanged(nameof(this.WelcomeDescription)));
		}

		internal override async Task OnActivatedAsync()
		{
			// Returning to this step must accept a new invite, unless one is still being processed. It then starts again from
			// the ways to start, with an empty code field.
			if (!this.IsProcessingInvite)
			{
				this.autoAdvanced = false;
				this.BackToChoices();
			}

			ServiceRef.LogService.LogInformational("Welcome step activated.");
			await base.OnActivatedAsync();
			if (this.IsLoading)
			{
				ServiceRef.LogService.LogDebug("Simulating initial loading delay.");
				await Task.Delay(800);
				MainThread.BeginInvokeOnMainThread(() =>
				{
					this.IsLoading = false;
					ServiceRef.LogService.LogInformational("Welcome step loading complete.");
				});
			}
		}

		internal override Task<bool> OnNextAsync() => Task.FromResult(true);

		partial void OnInviteCodeChanged(string? value)
		{
			if (string.IsNullOrWhiteSpace(value))
				this.InviteCodeIsValid = true;

			if (this.autoAdvanced)
			{
				ServiceRef.LogService.LogDebug("Invite code change ignored: already auto-advanced.");
				return;
			}

			this.CancelPendingInviteProcessing();

			if (string.IsNullOrWhiteSpace(value))
			{
				this.InviteCodeIsValid = true;
				ServiceRef.LogService.LogDebug("Invite code empty -> awaiting input.");
				return;
			}

			bool IsValid = BasicValidateInviteCode(value, out string Trimmed);
			this.InviteCodeIsValid = IsValid;
			ServiceRef.LogService.LogInformational("Invite code validated.",
				new KeyValuePair<string, object?>("Valid", IsValid),
				new KeyValuePair<string, object?>("Length", Trimmed.Length));
			if (!IsValid)
				return;

			CancellationTokenSource DebounceCts = new CancellationTokenSource();
			this.inviteCodeCts = DebounceCts;
			ServiceRef.LogService.LogDebug($"Debounce scheduled ({inviteCodeDebounceMs} ms) for invitation processing.");

			_ = Task.Run(async () =>
			{
				try
				{
					await Task.Delay(inviteCodeDebounceMs, DebounceCts.Token);
					if (DebounceCts.IsCancellationRequested)
					{
						ServiceRef.LogService.LogDebug("Debounce cancelled before execution.");
						return;
					}
					if (!string.Equals(this.InviteCode, value, StringComparison.Ordinal))
					{
						ServiceRef.LogService.LogDebug("Invite code changed during debounce; aborting processing.");
						return;
					}
					ServiceRef.LogService.LogInformational("Debounce elapsed. Processing invitation.");
					this.SetInviteProcessingState(true);
					try
					{
						bool Processed = await this.ReadAndProcessInvitationAsync(Trimmed, DebounceCts.Token);
						if (Processed)
						{
							MainThread.BeginInvokeOnMainThread(this.AdvanceAfterInvite);
						}
					}
					finally
					{
						this.SetInviteProcessingState(false);
					}
				}
				catch (OperationCanceledException)
				{
					ServiceRef.LogService.LogDebug("Debounce task cancelled via token.");
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
				finally
				{
					if (ReferenceEquals(this.inviteCodeCts, DebounceCts))
					{
						this.inviteCodeCts = null;
					}

					DebounceCts.Dispose();
				}
			}, DebounceCts.Token);
		}

		/// <summary>
		/// Processes an invitation that was opened as a link, or prepared before onboarding started.
		/// </summary>
		/// <param name="InviteUrl">The invitation URI.</param>
		/// <param name="PreparedInvitation">The invitation already read and validated for <paramref name="InviteUrl"/>, so it is not read again,
		/// or <c>null</c> to read it now.</param>
		/// <returns>A task representing invitation processing and onboarding advancement.</returns>
		public async Task HandleInviteCodeFromIntent(string InviteUrl, Invitation? PreparedInvitation = null)
		{
			ServiceRef.LogService.LogInformational("Handling invitation from intent.",
				new KeyValuePair<string, object?>("Prepared", PreparedInvitation is not null));

			bool IsValid = BasicValidateInviteCode(InviteUrl, out string Trimmed);
			if (!IsValid)
			{
				// The link is not in the invite code field, so the problem is told in a message, not under the field.
				ServiceRef.LogService.LogWarning("Invite code failed basic validation.");
				await MainThread.InvokeOnMainThreadAsync(async () =>
				{
					await ServiceRef.AlertService.ShowErrorAsync(
						ServiceRef.Localizer[nameof(AppResources.AlertOnboardingInviteFailedTitle)],
						ServiceRef.Localizer[nameof(AppResources.AlertOnboardingInviteInvalidBody)]);
				});
				return;
			}

			this.SetInviteProcessingState(true);
			try
			{
				bool Processed = PreparedInvitation is not null
					? await this.ProcessInvitationAsync(PreparedInvitation)
					: await this.ReadAndProcessInvitationAsync(Trimmed, CancellationToken.None);
				if (Processed)
				{
					MainThread.BeginInvokeOnMainThread(this.AdvanceAfterInvite);
				}
			}
			finally
			{
				this.SetInviteProcessingState(false);
			}
		}

		private void AdvanceAfterInvite()
		{
			if (this.autoAdvanced)
			{
				ServiceRef.LogService.LogDebug("AdvanceAfterInvite ignored: already advanced.");
				return;
			}
			this.autoAdvanced = true;
			ServiceRef.LogService.LogInformational("Advancing to next onboarding step after invitation processing.");

			// Sign-up goes on from this step, also when a link opened from another app was read on a later step.
			if (this.CoordinatorViewModel is not null)
				this.CoordinatorViewModel.GoToStepAfterInvitationCommand.Execute(null);
		}

		[RelayCommand]
		private async Task PasteInviteCode()
		{
			ServiceRef.LogService.LogDebug("PasteInviteCode invoked.");
			if (!Clipboard.HasText)
			{
				ServiceRef.LogService.LogWarning("Clipboard has no text to paste.");
				return;
			}
			string? ClipboardText = await Clipboard.GetTextAsync();
			if (string.IsNullOrWhiteSpace(ClipboardText))
			{
				ServiceRef.LogService.LogWarning("Clipboard text is empty or whitespace.");
				return;
			}
			ServiceRef.LogService.LogInformational("Invite code pasted from clipboard.");
			await Clipboard.SetTextAsync(null);
			this.InviteCode = ClipboardText;
		}

		[RelayCommand]
		private async Task ScanQrCode()
		{
			ServiceRef.LogService.LogDebug("ScanQrCode command invoked.");
			this.CancelPendingInviteProcessing();

			// The scanner reads and validates the invitation before it closes, and shows any problem itself.
			Invitation? Invitation = await this.qrService.ScanInvitationAsync(nameof(AppResources.ScanQRCode));
			if (Invitation is null)
			{
				ServiceRef.LogService.LogDebug("Invitation scan cancelled.");
				return;
			}

			ServiceRef.LogService.LogInformational("Valid onboarding QR code scanned.");
			this.SetInviteProcessingState(true);
			try
			{
				if (await this.ProcessInvitationAsync(Invitation))
					MainThread.BeginInvokeOnMainThread(this.AdvanceAfterInvite);
			}
			finally
			{
				this.SetInviteProcessingState(false);
			}
		}

		/// <summary>
		/// Shows the field for an invite code, after the user chose "I have an invite code", in place of the ways to start.
		/// </summary>
		[RelayCommand]
		private void ShowInviteField()
		{
			this.IsTransferShown = false;
			this.IsInviteShown = true;
		}

		/// <summary>
		/// Goes back from the invite code field, or from how to move from an old phone, to the ways to start. A code being
		/// read is let go, and the field is emptied, so a code typed or pasted next time is read again.
		/// </summary>
		[RelayCommand]
		private void BackToChoices()
		{
			this.CancelPendingInviteProcessing();
			this.IsInviteShown = false;
			this.IsTransferShown = false;
			this.InviteCode = null;
			this.InviteCodeIsValid = true;
		}

		/// <summary>
		/// Shows how to move from an old phone, after the user chose "From my old phone", in place of the ways to start.
		/// </summary>
		[RelayCommand]
		private void ShowOldPhoneSteps()
		{
			this.IsInviteShown = false;
			this.IsTransferShown = true;
		}


		/// <summary>
		/// Starts sign-up without an invite code. No provider is chosen yet: the phone step lets the verification service
		/// choose one from the number.
		/// </summary>
		[RelayCommand]
		private async Task SelectForMe()
		{
			ServiceRef.LogService.LogInformational("SelectForMe command invoked from Welcome step.");

			this.CancelPendingInviteProcessing();

			// With an account, the provider stays: it is where the account is.
			if (!HasAccount() && !await this.PrepareAutomaticProviderSelectionAsync())
			{
				ServiceRef.LogService.LogWarning("Automatic provider preparation failed. Staying on Welcome step.");
				return;
			}

			bool NavigationSucceeded = false;
			try
			{
				this.autoAdvanced = true;

				await MainThread.InvokeOnMainThreadAsync(() => this.InviteCode = null);

				if (this.CoordinatorViewModel is null)
				{
					ServiceRef.LogService.LogWarning("Coordinator not attached; cannot advance to ValidatePhone.");
					return;
				}

				ServiceRef.LogService.LogInformational("Advancing directly to ValidatePhone step after automatic provider selection.");
				await this.CoordinatorViewModel.GoToStepCommand.ExecuteAsync(OnboardingStep.ValidatePhone);
				NavigationSucceeded = true;
			}
			finally
			{
				if (!NavigationSucceeded)
				{
					this.autoAdvanced = false;
				}
			}
		}

		private async Task<bool> PrepareAutomaticProviderSelectionAsync()
		{
			try
			{
				bool HadExistingDomain = !string.IsNullOrEmpty(ServiceRef.TagProfile.Domain) ||
					!string.IsNullOrEmpty(ServiceRef.TagProfile.ApiKey) ||
					!string.IsNullOrEmpty(ServiceRef.TagProfile.ApiSecret);

				if (HadExistingDomain)
				{
					ServiceRef.LogService.LogInformational("Clearing previously selected domain to enable automatic provider selection.");
				}
				else
				{
					ServiceRef.LogService.LogInformational("No domain selected; ready for automatic provider selection.");
				}

				ServiceRef.TagProfile.ClearDomain();
				return true;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await MainThread.InvokeOnMainThreadAsync(async () =>
				{
					await ServiceRef.AlertService.ShowExceptionAsync(Ex,
						ServiceRef.Localizer[nameof(AppResources.AlertOnboardingStartFailedTitle)]);
				});

				return false;
			}
		}

		internal override Task OnBackAsync()
		{
			ServiceRef.LogService.LogDebug("Back requested from Welcome step.");

			// Back from the invite code field, or from how to move from an old phone, returns to the ways to start.
			if (this.IsScanShown)
				this.BackToChoices();
			else
				this.CancelPendingInviteProcessing();

			return Task.CompletedTask;
		}

		private void SetInviteProcessingState(bool isProcessing)
		{
			if (MainThread.IsMainThread)
			{
				this.IsProcessingInvite = isProcessing;
			}
			else
			{
				MainThread.BeginInvokeOnMainThread(() => this.IsProcessingInvite = isProcessing);
			}
		}

		private void CancelPendingInviteProcessing()
		{
			CancellationTokenSource? existing = Interlocked.Exchange(ref this.inviteCodeCts, null);
			if (existing is null)
			{
				return;
			}

			try
			{
				existing.Cancel();
			}
			catch (ObjectDisposedException)
			{
				// Already disposed.
			}
		}

		/// <summary>
		/// Marks the invite code as not usable after it was accepted but couldn't be applied, and shows the error. That is
		/// usually the connection or the server, not the code.
		/// </summary>
		/// <param name="Ex">The error.</param>
		private void MarkInviteAsFailed(Exception Ex)
		{
			MainThread.BeginInvokeOnMainThread(async () =>
			{
				this.autoAdvanced = false;
				this.InviteCodeIsValid = false;
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertOnboardingInviteFailedTitle)]);
			});
		}

		/// <summary>
		/// Marks the invite code as not valid, and tells the user why it couldn't be used.
		/// </summary>
		/// <param name="MessageKey">The resource key of the message that says why.</param>
		private void MarkInviteAsInvalid(string MessageKey)
		{
			MainThread.BeginInvokeOnMainThread(async () =>
			{
				this.autoAdvanced = false;
				this.InviteCodeIsValid = false;
				await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertOnboardingInviteFailedTitle)],
					ServiceRef.Localizer[MessageKey]);
			});
		}

		private static bool BasicValidateInviteCode(string code, out string trimmed)
		{
			trimmed = code.Trim();
			if (string.IsNullOrEmpty(trimmed))
				return true; // Allow empty while typing
			if (!trimmed.StartsWith(Constants.UriSchemes.Onboarding + ":", StringComparison.OrdinalIgnoreCase))
				return false;
			string[] Parts = trimmed.Split(':', StringSplitOptions.RemoveEmptyEntries);
			if (Parts.Length != 5)
				return false;
			string Domain = Parts[1];
			string CodePart = Parts[2];
			string KeyPart = Parts[3];
			string IvPart = Parts[4];
			if (string.IsNullOrWhiteSpace(Domain) || Domain.Contains(' '))
				return false;
			if (string.IsNullOrWhiteSpace(CodePart))
				return false;
			try
			{
				_ = Convert.FromBase64String(KeyPart);
				_ = Convert.FromBase64String(IvPart);
			}
			catch { return false; }
			return true;
		}

		/// <summary>
		/// Retrieves, decrypts, and validates an invitation, and then applies it.
		/// </summary>
		/// <param name="InviteUrl">The invitation URI.</param>
		/// <param name="CancellationToken">Cancels reading the invitation, for example when the code is edited.</param>
		/// <returns>Whether onboarding should advance to the next step.</returns>
		private async Task<bool> ReadAndProcessInvitationAsync(string InviteUrl, CancellationToken CancellationToken)
		{
			PreparationResult<Invitation> Result = await this.linkService.ReadInvitationAsync(InviteUrl, CancellationToken);
			if (Result.Status == PreparationStatus.Cancelled)
				return false;

			if (Result.Value is not Invitation Invitation)
			{
				this.MarkInviteAsInvalid(Result.Status == PreparationStatus.Unavailable
					? nameof(AppResources.AlertOnboardingInviteUnreachableBody)
					: nameof(AppResources.AlertOnboardingInviteInvalidBody));
				return false;
			}

			return await this.ProcessInvitationAsync(Invitation);
		}

		/// <summary>
		/// Reads a validated invitation, asks the user to agree to the provider it names, and for a move from an old phone to
		/// the account, and only then applies it. After an unfinished sign-up made an account, a move from an old phone
		/// replaces that account, and a code that only chooses a provider offers to start over with it. What is done is decided
		/// again on the profile as it is once the user agrees, so an ID approved meanwhile is never replaced.
		/// </summary>
		/// <param name="Invitation">The validated invitation.</param>
		/// <returns>Whether onboarding should advance to the next step.</returns>
		private async Task<bool> ProcessInvitationAsync(Invitation Invitation)
		{
			ServiceRef.LogService.LogInformational("Processing invitation.");

			InvitationContents? Contents;
			try
			{
				Contents = InvitationReader.Read(Invitation.Definition.DocumentElement);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				Contents = null;
			}

			if (Contents is null)
			{
				this.MarkInviteAsInvalid(nameof(AppResources.AlertOnboardingInviteInvalidBody));
				return false;
			}

			InvitationUse Use = DecideUse(Contents);
			if (Use == InvitationUse.Refuse)
				return await this.RefuseInvitationAsync();

			if (Use == InvitationUse.StartOver)
				return await this.OfferStartOverAsync(Contents);

			// Nothing the code sets up is applied before the user has seen the provider, and for a move the account, and agreed.
			// A link opened from another app waits here too, so it never moves on by itself.
			bool Replaces = Use == InvitationUse.ReplaceAccount;
			string Domain = Contents.Domain;
			string? AccountName = Contents.IsTransfer ? Contents.AccountName : null;
			string? ReplacedAccount = Replaces ? ServiceRef.TagProfile.Account : null;
			bool Agreed = await MainThread.InvokeOnMainThreadAsync(() => ProviderConfirmSheet.AskAsync(Domain, AccountName, ReplacedAccount));
			if (!Agreed)
			{
				await this.CancelInvitationAsync();
				return false;
			}

			// The profile may have changed while the sheet was open.
			if (DecideUse(Contents) == InvitationUse.Refuse)
				return await this.RefuseInvitationAsync();

			try
			{
				ServiceRef.LogService.LogInformational("Invitation accepted.",
					new KeyValuePair<string, object?>("Transfer", Contents.IsTransfer),
					new KeyValuePair<string, object?>("ReplacesAccount", Replaces));

				if (!Contents.IsTransfer)
				{
					await ProviderSelection.SelectAsync(Contents.Domain, Contents.ApiKey, Contents.ApiSecret,
						ProviderSelection.IsOtherProvider(Contents.Domain));
					return true;
				}

				return await this.MoveAccountAsync(Contents);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				this.MarkInviteAsFailed(Ex);
				return false;
			}
		}

		/// <summary>
		/// Decides what is done with an invitation, on the profile as it is now.
		/// </summary>
		/// <param name="Contents">What the invitation brings.</param>
		/// <returns>What is done with it.</returns>
		private static InvitationUse DecideUse(InvitationContents Contents)
		{
			return InvitationRules.Decide(Contents.IsTransfer, HasAccount(), HasApprovedIdentity());
		}

		/// <summary>
		/// Moves the account an old phone's code brings to this phone. The move either ends with that account in the profile,
		/// or with everything on this phone as it was, and the user is told which.
		/// </summary>
		/// <param name="Contents">What the old phone's code brings.</param>
		/// <returns>Whether onboarding should advance to the next step.</returns>
		private async Task<bool> MoveAccountAsync(InvitationContents Contents)
		{
			OnboardingViewModel? Coordinator = this.CoordinatorViewModel;
			if (Coordinator is null)
				return false;

			LegalIdentity? IdentityBefore = ServiceRef.TagProfile.LegalIdentity;
			OnboardingTransferContext Context = new(Contents.AccountName, Contents.Password, Contents.PasswordMethod, Contents.LegalIdentity,
				Contents.Domain, Contents.ApiKey, Contents.ApiSecret);
			await Coordinator.ApplyTransferContextAsync(Context);

			AccountMoveOutcome Outcome = await Coordinator.TryFinalizeTransferAsync(false);

			switch (Outcome)
			{
				case AccountMoveOutcome.Moved:
				case AccountMoveOutcome.MovedCleanupFailed:
					await ForgetReplacedApplicationAsync(IdentityBefore);

					// A number on file was confirmed for the sign-up the move set aside, so the phone step starts empty.
					if (InvitationRules.ForgetsPhoneAfterMove(Outcome))
						ServiceRef.TagProfile.ClearPhoneNumber();

					if (Outcome == AccountMoveOutcome.MovedCleanupFailed)
						await ShowMoveOutcomeAsync(Outcome);

					if (Context.HasLegalIdentity)
					{
						MainThread.BeginInvokeOnMainThread(async () =>
						{
							await Coordinator.GoToStepCommand.ExecuteAsync(OnboardingStep.DefinePassword);
						});
						return false;
					}

					return true;

				case AccountMoveOutcome.ApprovedIdKept:
					Coordinator.ClearTransferContext();
					await ShowMoveOutcomeAsync(Outcome);
					MainThread.BeginInvokeOnMainThread(async () =>
					{
						await Coordinator.GoToStepCommand.ExecuteAsync(OnboardingStep.DefinePassword);
					});
					return false;

				default:
					// Nothing on this phone changed. Scanning the code again tries the move again.
					Coordinator.ClearTransferContext();
					this.autoAdvanced = false;
					await ShowMoveOutcomeAsync(Outcome);
					return false;
			}
		}

		/// <summary>
		/// Tells the user how a move ended, when it didn't simply succeed.
		/// </summary>
		/// <param name="Outcome">How the move ended.</param>
		/// <returns>A task that completes when the user has closed the message.</returns>
		private static Task ShowMoveOutcomeAsync(AccountMoveOutcome Outcome)
		{
			// The provider paused or blocked this network: the app says so in its own words, and offers support for a block.
			ServerRefusal? Refusal = ServiceRef.XmppService.LatestSignUpRefusal;
			if (Outcome == AccountMoveOutcome.NotReached && Refusal is not null)
				return ShowMoveRefusalAsync(Refusal);

			string MessageKey = Outcome switch
			{
				AccountMoveOutcome.MovedCleanupFailed => nameof(AppResources.SignUpMoveCleanupFailed),
				AccountMoveOutcome.ApprovedIdKept => nameof(AppResources.SignUpMoveApprovedKept),
				AccountMoveOutcome.NotReached => nameof(AppResources.SignUpMoveNotReached),
				AccountMoveOutcome.Refused => nameof(AppResources.SignUpMoveRefused),
				AccountMoveOutcome.TimedOut => nameof(AppResources.SignUpMoveTimedOut),
				_ => nameof(AppResources.SignUpMoveFailed)
			};

			return MainThread.InvokeOnMainThreadAsync(async () =>
			{
				string Message = ServiceRef.Localizer[MessageKey];

				switch (Outcome)
				{
					case AccountMoveOutcome.MovedCleanupFailed:
						await ServiceRef.AlertService.ShowNoticeAsync(
							ServiceRef.Localizer[nameof(AppResources.AlertOnboardingOldIdsOpenTitle)], Message);
						break;

					case AccountMoveOutcome.ApprovedIdKept:
						await ServiceRef.AlertService.ShowNoticeAsync(
							ServiceRef.Localizer[nameof(AppResources.AlertOnboardingAccountNotMovedTitle)], Message);
						break;

					default:
						await ServiceRef.AlertService.ShowErrorAsync(
							ServiceRef.Localizer[nameof(AppResources.AlertOnboardingMoveFailedTitle)], Message);
						break;
				}
			});
		}

		/// <summary>
		/// Tells the user that the provider paused or blocked this network, so the account couldn't be moved. For a block,
		/// the user can email support with the details.
		/// </summary>
		/// <param name="Refusal">What the provider said no to.</param>
		/// <returns>A task that completes when the user has closed the message.</returns>
		private static Task ShowMoveRefusalAsync(ServerRefusal Refusal)
		{
			return MainThread.InvokeOnMainThreadAsync(async () =>
			{
				string Title = ServiceRef.Localizer[nameof(AppResources.AlertOnboardingMoveFailedTitle)];
				string Message = ServerRefusalTexts.SignUpText(Refusal);

				if (Refusal.Kind != ServerRefusalKind.Blocked)
				{
					await ServiceRef.AlertService.ShowErrorAsync(Title, Message);
					return;
				}

				AlertRequest Request = new(AlertKind.Error, Title, Message)
				{
					AcceptText = ServiceRef.Localizer[nameof(AppResources.ServerEmailSupport)],
					CancelText = ServiceRef.Localizer[nameof(AppResources.Close)]
				};

				AlertAnswer Answer = await ServiceRef.AlertService.ShowAsync(Request);
				if (Answer.Accepted)
				{
					await ServerRefusalTexts.EmailSupportAsync(Refusal);
				}
			});
		}

		/// <summary>
		/// Offers to start sign-up over with the provider a code chooses, after an unfinished sign-up made an account with
		/// nothing approved. On yes, the unfinished sign-up is set aside and sign-up starts over with the new provider.
		/// </summary>
		/// <param name="Contents">What the code brings.</param>
		/// <returns>Whether onboarding should advance to the next step.</returns>
		private async Task<bool> OfferStartOverAsync(InvitationContents Contents)
		{
			string Domain = Contents.Domain;
			string UnfinishedAccount = ServiceRef.TagProfile.Account ?? string.Empty;
			bool Agreed = await MainThread.InvokeOnMainThreadAsync(() => StartOverSheet.AskAsync(Domain, UnfinishedAccount));
			if (!Agreed)
			{
				await this.CancelInvitationAsync();
				return false;
			}

			// The profile may have changed while the sheet was open: an approved ID is never set aside.
			InvitationUse Use = DecideUse(Contents);
			if (Use == InvitationUse.Refuse)
				return await this.RefuseInvitationAsync();

			try
			{
				if (Use == InvitationUse.StartOver)
				{
					ServiceRef.LogService.LogInformational("Unfinished sign-up set aside to start over with another provider.");

					if (ServiceRef.TagProfile.LegalIdentity is LegalIdentity Pending && Pending.State != IdentityState.Approved)
						await ServiceRef.TagProfile.ClearLegalIdentity();

					ServiceRef.TagProfile.ClearAccount();
					this.CoordinatorViewModel?.ClearTransferContext();
				}

				await ProviderSelection.SelectAsync(Contents.Domain, Contents.ApiKey, Contents.ApiSecret, true);
				return true;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				this.MarkInviteAsFailed(Ex);
				return false;
			}
		}

		/// <summary>
		/// Refuses an invitation, since the profile holds an approved ID. Nothing of the invitation is applied.
		/// </summary>
		/// <returns>False, since onboarding doesn't advance.</returns>
		private async Task<bool> RefuseInvitationAsync()
		{
			ServiceRef.LogService.LogInformational("Invitation refused: the profile holds an approved ID.");
			await MainThread.InvokeOnMainThreadAsync(async () =>
			{
				this.autoAdvanced = false;
				await ServiceRef.AlertService.ShowNoticeAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertOnboardingInviteNotUsedTitle)],
					ServiceRef.Localizer[nameof(AppResources.SignUpInviteNotNow)]);
			});
			return false;
		}

		/// <summary>
		/// Removes from the profile an application that the unfinished sign-up sent for the account that was just replaced,
		/// when the old phone's account brought no identity in its place. Only the profile's current identity is looked at: it
		/// is removed only while it is still that unfinished application, and never when it is approved.
		/// </summary>
		/// <param name="Replaced">The identity the profile held before the move, if any.</param>
		/// <returns>A task that completes when the profile is up to date.</returns>
		private static async Task ForgetReplacedApplicationAsync(LegalIdentity? Replaced)
		{
			if (Replaced is null)
				return;

			if (ServiceRef.TagProfile.LegalIdentity is LegalIdentity Current &&
				Current.State != IdentityState.Approved &&
				string.Equals(Current.Id, Replaced.Id, StringComparison.OrdinalIgnoreCase))
			{
				ServiceRef.LogService.LogInformational("Removing the application of the replaced account from the profile.");
				await ServiceRef.TagProfile.ClearLegalIdentity();
			}
		}

		/// <summary>
		/// Forgets an invitation the user didn't agree to, and shows the welcome page again. Nothing the code would have set
		/// up has been applied.
		/// </summary>
		/// <returns>A task that completes when the welcome page shows.</returns>
		private Task CancelInvitationAsync()
		{
			ServiceRef.LogService.LogInformational("Invitation declined.");

			return MainThread.InvokeOnMainThreadAsync(async () =>
			{
				this.autoAdvanced = false;
				this.InviteCode = null;

				OnboardingViewModel? Coordinator = this.CoordinatorViewModel;
				if (Coordinator is null)
					return;

				Coordinator.ClearTransferContext();
				if (Coordinator.CurrentStep != OnboardingStep.Welcome)
					await Coordinator.GoToStepCommand.ExecuteAsync(OnboardingStep.Welcome);
			});
		}

		/// <summary>
		/// Gets if the profile already has an account, which fixes the provider.
		/// </summary>
		/// <returns>If there is an account.</returns>
		private static bool HasAccount()
		{
			return !string.IsNullOrWhiteSpace(ServiceRef.TagProfile.Account);
		}

		/// <summary>
		/// Gets if the profile holds an approved ID, which an invitation never replaces or sets aside.
		/// </summary>
		/// <returns>If there is an approved ID.</returns>
		private static bool HasApprovedIdentity()
		{
			return ServiceRef.TagProfile.LegalIdentity?.State == IdentityState.Approved;
		}
	}
}
