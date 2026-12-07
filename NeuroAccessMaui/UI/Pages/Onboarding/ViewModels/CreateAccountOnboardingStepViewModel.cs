using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Controls;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Contracts.EventArguments;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Onboarding.ViewModels
{
	/// <summary>
	/// The onboarding step that sets up the basic ID: it waits for the connection to the provider, applies for an identity with
	/// the confirmed phone number, email address and country, marks it ready for approval, and moves on by itself once the
	/// identity is approved.
	/// </summary>
	/// <remarks>
	/// <para><see cref="AccountSetupRules"/> decides what the step shows: the app at work, the provider checking the
	/// application, being offline, taking longer than usual, or a problem. The user can try again in the last three.</para>
	/// <para><see cref="IdentitySetupRunner"/> sends the application. Applying and marking ready are two requests, and the
	/// answer to the second can be lost after the provider got it. The runner remembers the application, and the next attempt
	/// looks at it first: one approved meanwhile is taken in, one still waiting is marked ready again, and anything else is
	/// replaced by a new application with new keys, which the step says. Every round stops once the profile holds an
	/// identity or the step no longer shows. New keys are made on the first new application of each visit and after the
	/// provider turned an application down; a retry within the visit uses the same keys. A failure never removes an identity
	/// from the profile.</para>
	/// </remarks>
	public partial class CreateAccountOnboardingStepViewModel : BaseOnboardingStepViewModel
	{
		private readonly IdentitySetupRunner setup = new();
		private bool hasAppliedForIdentity;
		private bool callbacksRegistered;
		private bool isTakingLong;
		private int attempt;
		private string? detailsError;
		private string? setupAccount;

		/// <summary>
		/// Creates the view model of the step that sets up the basic ID.
		/// </summary>
		public CreateAccountOnboardingStepViewModel() : base(OnboardingStep.CreateAccount) { }

		/// <summary>
		/// If the application for the basic ID is being sent.
		/// </summary>
		[ObservableProperty]
		private bool isBusy;

		/// <summary>
		/// What went wrong while the basic ID was set up, or an empty string. While it is set, the step shows the problem in its
		/// own words, with Try again.
		/// </summary>
		[ObservableProperty]
		private string errorMessage = string.Empty;

		/// <summary>
		/// The details of a problem for support: the step and the error text. It never holds keys, codes or the PIN.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasErrorDetails))]
		private string errorDetails = string.Empty;

		/// <summary>
		/// If the application sent before couldn't be used, so a new one is being sent. It clears once an application is
		/// sent, and on a problem.
		/// </summary>
		[ObservableProperty]
		private bool isRestarted;

		/// <summary>
		/// The address of the operator's logo, or an empty string while the operator's branding is not on the phone, as on a
		/// first sign-up, where the branding is fetched when the app starts next.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasLogo))]
		private string logoUri = string.Empty;

		/// <summary>
		/// What the step shows.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsSettingUp), nameof(IsSlow), nameof(IsWaitingForApproval), nameof(IsOffline), nameof(HasError))]
		[NotifyPropertyChangedFor(nameof(CanRetry))]
		private AccountSetupState setupState = AccountSetupState.Working;

		/// <inheritdoc/>
		public override string Title => ServiceRef.Localizer[nameof(AppResources.SignUpSettingUpTitle)];

		/// <summary>
		/// If the spinner shows: the app is at work, also when it takes longer than usual.
		/// </summary>
		public bool IsSettingUp => AccountSetupRules.ShowsProgress(this.SetupState);

		/// <summary>
		/// If setting up takes longer than usual.
		/// </summary>
		public bool IsSlow => this.SetupState == AccountSetupState.Slow;

		/// <summary>
		/// If the application is sent and the provider checks it.
		/// </summary>
		public bool IsWaitingForApproval => this.SetupState == AccountSetupState.Waiting;

		/// <summary>
		/// If the phone is offline.
		/// </summary>
		public bool IsOffline => this.SetupState == AccountSetupState.Offline;

		/// <summary>
		/// If the application could not be sent.
		/// </summary>
		public bool HasError => this.SetupState == AccountSetupState.Failed;

		/// <summary>
		/// If the problem has details for support.
		/// </summary>
		public bool HasErrorDetails => !string.IsNullOrEmpty(this.ErrorDetails);

		/// <summary>
		/// If the operator's logo shows above the spinner.
		/// </summary>
		public bool HasLogo => !string.IsNullOrEmpty(this.LogoUri);

		/// <summary>
		/// If Try again is offered.
		/// </summary>
		public bool CanRetry => AccountSetupRules.CanRetry(this.SetupState);

		/// <summary>
		/// If the profile has an account.
		/// </summary>
		public bool IsAccountCreated => !string.IsNullOrEmpty(ServiceRef.TagProfile.Account);

		/// <summary>
		/// If the identity in the profile waits for the provider to approve it.
		/// </summary>
		public bool IsIdentityPendingApproval => ServiceRef.TagProfile.LegalIdentity is LegalIdentity Identity && Identity.State == IdentityState.Created;

		/// <summary>
		/// If an identity can be applied for: the profile has an account and no identity, and nothing is being sent.
		/// </summary>
		public bool CanCreateIdentity => this.IsAccountCreated && ServiceRef.TagProfile.LegalIdentity is null && !this.IsBusy;

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			if (!this.callbacksRegistered)
			{
				ServiceRef.XmppService.ConnectionStateChanged += this.XmppService_ConnectionStateChanged;
				ServiceRef.XmppService.LegalIdentityChanged += this.XmppContracts_LegalIdentityChanged;
				ServiceRef.NetworkService.ConnectivityChanged += this.NetworkService_ConnectivityChanged;
				LocalizationManager.Current.PropertyChanged += this.LocalizationManager_PropertyChanged;
				this.callbacksRegistered = true;
			}

			// The ID being confirmed again is set aside first: an approved one, and one that has ended, such as one the user
			// stopped, revoked or reported. An ended ID left in the profile would be taken for this step's own application being
			// turned down, and send the user back to confirm the phone number and email address a second time. An identity this
			// step has applied for or taken in is never removed.
			if (this.CoordinatorViewModel?.Scenario == OnboardingScenario.ReverifyIdentity &&
				!this.hasAppliedForIdentity &&
				ServiceRef.TagProfile.LegalIdentity is LegalIdentity ExistingIdentity &&
				ExistingIdentity.State is IdentityState.Approved or IdentityState.Obsoleted or IdentityState.Compromised or
					IdentityState.Rejected)
			{
				ServiceRef.LogService.LogInformational("Clearing identity prior to reverify onboarding step.",
					new KeyValuePair<string, object?>("State", ExistingIdentity.State.ToString()));
				await ServiceRef.TagProfile.ClearLegalIdentity();
			}

			// The attempt and its time limit start when the step is activated, which also happens when it shows first.
			await ServiceRef.XmppService.WaitForConnectedState(TimeSpan.FromSeconds(10));
			await this.TryAutoApplyAsync();
			await this.CheckApplicationStateAsync();
		}

		/// <inheritdoc/>
		internal override async Task OnActivatedAsync()
		{
			// A new visit, unless an application is being sent or the profile holds one: its first new application gets new
			// keys. An application sent before and not yet in the profile is still looked at first.
			if (!this.IsBusy && ServiceRef.TagProfile.LegalIdentity is null)
			{
				this.hasAppliedForIdentity = false;
				this.setup.StartVisit();
				this.IsRestarted = false;
			}

			this.LogoUri = CurrentLogoUri();
			this.StartAttempt();

			await base.OnActivatedAsync();
			await this.TryAutoApplyAsync();
			await this.CheckApplicationStateAsync();
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			if (this.callbacksRegistered)
			{
				ServiceRef.XmppService.ConnectionStateChanged -= this.XmppService_ConnectionStateChanged;
				ServiceRef.XmppService.LegalIdentityChanged -= this.XmppContracts_LegalIdentityChanged;
				ServiceRef.NetworkService.ConnectivityChanged -= this.NetworkService_ConnectivityChanged;
				LocalizationManager.Current.PropertyChanged -= this.LocalizationManager_PropertyChanged;
				this.callbacksRegistered = false;
			}

			await base.OnDisposeAsync();
		}

		private Task XmppService_ConnectionStateChanged(object _, XmppState NewState)
		{
			if (NewState == XmppState.Connected)
			{
				MainThread.BeginInvokeOnMainThread(async () =>
				{
					await this.TryAutoApplyAsync();
					await this.CheckApplicationStateAsync();
				});
			}

			return Task.CompletedTask;
		}

		private Task XmppContracts_LegalIdentityChanged(object _, LegalIdentityEventArgs E)
		{
			MainThread.BeginInvokeOnMainThread(async () =>
			{
				await this.CheckApplicationStateAsync();
			});

			return Task.CompletedTask;
		}

		private void NetworkService_ConnectivityChanged(object? Sender, ConnectivityChangedEventArgs E)
		{
			MainThread.BeginInvokeOnMainThread(this.UpdateState);
		}

		private void LocalizationManager_PropertyChanged(object? Sender, PropertyChangedEventArgs E)
		{
			MainThread.BeginInvokeOnMainThread(() =>
			{
				this.OnPropertyChanged(nameof(this.Title));

				// The details the step wrote are written again in the new language. Other details are left as they are.
				if (this.detailsError is not null)
					this.ErrorDetails = this.DetailsFor(this.detailsError);
			});
		}

		partial void OnSetupStateChanged(AccountSetupState Value)
		{
			// The state shows in place of the one before, so it is said aloud for screen readers, but only while the step shows.
			if (this.IsStepShown())
				ScreenReader.Announce(StateText(Value));
		}

		/// <summary>
		/// Gets the words that say a state aloud.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <returns>The words.</returns>
		private static string StateText(AccountSetupState State)
		{
			return State switch
			{
				AccountSetupState.Waiting => ServiceRef.Localizer[nameof(AppResources.SignUpWaitingTitle)],
				AccountSetupState.Offline => ServiceRef.Localizer[nameof(AppResources.SignUpOfflineTitle)],
				AccountSetupState.Slow => ServiceRef.Localizer[nameof(AppResources.SignUpSetupSlow)],
				AccountSetupState.Failed => ServiceRef.Localizer[nameof(AppResources.SignUpSetupFailedTitle)],
				_ => ServiceRef.Localizer[nameof(AppResources.SignUpSettingUpTitle)]
			};
		}

		/// <summary>
		/// Gets the address of the operator's logo for the theme in use.
		/// </summary>
		/// <returns>The address, or an empty string when the operator's branding is not on the phone.</returns>
		private static string CurrentLogoUri()
		{
			AppTheme Theme = Application.Current?.RequestedTheme ?? AppTheme.Light;
			return ServiceRef.ThemeService.GetImageUri(Theme == AppTheme.Dark
				? Constants.Branding.BannerSmallDark
				: Constants.Branding.BannerSmallLight);
		}

		/// <summary>
		/// Gets if this step is the one the user sees.
		/// </summary>
		/// <returns>If the step shows.</returns>
		private bool IsStepShown()
		{
			return this.CoordinatorViewModel?.CurrentStep == this.Step;
		}

		/// <summary>
		/// Starts a new attempt: forgets an earlier problem and starts the time limit again.
		/// </summary>
		private void StartAttempt()
		{
			this.ErrorMessage = string.Empty;
			this.ErrorDetails = string.Empty;
			this.detailsError = null;
			this.isTakingLong = false;
			this.UpdateState();
			_ = this.WatchTimeAsync(++this.attempt);
		}

		/// <summary>
		/// Marks setting up as taking longer than usual once the time limit has passed, unless a newer attempt has started.
		/// </summary>
		/// <param name="Attempt">The attempt the time limit belongs to.</param>
		/// <returns>A task that completes when the time limit has passed.</returns>
		private async Task WatchTimeAsync(int Attempt)
		{
			await Task.Delay(TimeSpan.FromSeconds(AccountSetupRules.SlowAfterSeconds));

			MainThread.BeginInvokeOnMainThread(() =>
			{
				if (Attempt != this.attempt)
					return;

				this.isTakingLong = true;
				this.UpdateState();
			});
		}

		/// <summary>
		/// Works out what the step shows from what is known now.
		/// </summary>
		private void UpdateState()
		{
			this.SetupState = AccountSetupRules.StateOf(
				!string.IsNullOrEmpty(this.ErrorMessage),
				ServiceRef.NetworkService.IsOnline,
				this.IsIdentityPendingApproval,
				this.isTakingLong);
		}

		private async Task TryAutoApplyAsync()
		{
			// An account and a connection are needed before an identity can be applied for, and the step must show, so a
			// reconnection while another step shows, such as the phone number after a turned-down application, sends nothing.
			if (!this.IsAccountCreated || ServiceRef.XmppService.State != XmppState.Connected)
				return;

			if (!this.IsStepShown())
				return;

			// Only one application at a time. The guard is set before the first wait, so a second call can't slip past it.
			if (!this.CanCreateIdentity || this.hasAppliedForIdentity)
				return;

			this.hasAppliedForIdentity = true;

			if (ServiceRef.TagProfile.NeedsUpdating())
			{
				try
				{
					await ServiceRef.XmppService.DiscoverServices();
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
					this.hasAppliedForIdentity = false;
					return;
				}
			}

			// Also an attempt that starts by itself, after a reconnection or an identity change, gets a fresh time limit,
			// slow state and details.
			this.StartAttempt();
			this.IsBusy = true;
			this.UpdateState();

			// An application sent before belongs to the account it was sent for. After a move from an old phone replaced
			// that account, it is forgotten.
			string Account = ServiceRef.TagProfile.Account + "@" + ServiceRef.TagProfile.Domain;
			if (!string.Equals(this.setupAccount, Account, StringComparison.OrdinalIgnoreCase))
			{
				this.setup.Forget();
				this.setupAccount = Account;
			}

			Property[] Properties = CreateProperties();
			IdentitySetupHost Host = new(Properties, this.IsStepShown, this.OnRestarted);
			OnboardingScenario Scenario = this.CoordinatorViewModel?.Scenario ?? OnboardingScenario.FullSetup;

			using CancellationTokenSource TimerCts = new(TimeSpan.FromSeconds(Constants.Timeouts.GenericRequest.Seconds));
			IdentitySetupOutcome Outcome = await this.setup.RunAsync(Host, Scenario, DetailsOf(Properties), () => PauseAsync(TimerCts.Token));

			this.IsBusy = false;
			this.ShowOutcome(Outcome);
			this.UpdateState();
		}

		/// <summary>
		/// Shows how an attempt ended. Nothing is removed from the profile here: after a lost answer, it may hold an identity
		/// the provider has approved.
		/// </summary>
		/// <param name="Outcome">How the attempt ended.</param>
		private void ShowOutcome(IdentitySetupOutcome Outcome)
		{
			switch (Outcome)
			{
				case IdentitySetupOutcome.Sent:
				case IdentitySetupOutcome.TakenIn:
				case IdentitySetupOutcome.InProfile:
					this.IsRestarted = false;
					break;

				case IdentitySetupOutcome.Stopped:
					this.hasAppliedForIdentity = false;
					break;

				default:
					ServiceRef.LogService.LogWarning("Legal identity application failed during onboarding.");
					this.hasAppliedForIdentity = false;
					this.IsRestarted = false;
					this.detailsError = this.setup.LastError;
					this.ErrorDetails = this.DetailsFor(this.detailsError);
					this.ErrorMessage = ServiceRef.Localizer[nameof(AppResources.PleaseTryAgain)];
					break;
			}
		}

		/// <summary>
		/// Shows that the application sent before can't be used, so a new one is being sent.
		/// </summary>
		private void OnRestarted()
		{
			this.IsRestarted = true;
		}

		/// <summary>
		/// Waits between two rounds of an attempt.
		/// </summary>
		/// <param name="Limit">Cancelled when the time for the attempt is up.</param>
		/// <returns>If there is time for another round.</returns>
		private static async Task<bool> PauseAsync(CancellationToken Limit)
		{
			try
			{
				await Task.Delay(TimeSpan.FromSeconds(5), Limit);
				return true;
			}
			catch (TaskCanceledException)
			{
				return false;
			}
		}

		/// <summary>
		/// Gets the phone number, email address and country of an application, so the details just confirmed are compared
		/// in the same form the application carries them.
		/// </summary>
		/// <param name="Properties">The application's properties.</param>
		/// <returns>The phone number, email address and country, each empty when missing.</returns>
		private static ApplicationDetails DetailsOf(Property[] Properties)
		{
			return new ApplicationDetails(
				ValueOf(Properties, Constants.XmppProperties.Phone),
				ValueOf(Properties, Constants.XmppProperties.EMail),
				ValueOf(Properties, Constants.XmppProperties.Country));
		}

		/// <summary>
		/// Gets the value of a property.
		/// </summary>
		/// <param name="Properties">The properties.</param>
		/// <param name="Name">The property's name.</param>
		/// <returns>The value, or an empty string when the property is missing.</returns>
		private static string ValueOf(Property[] Properties, string Name)
		{
			foreach (Property Item in Properties)
			{
				if (string.Equals(Item.Name, Name, StringComparison.OrdinalIgnoreCase))
					return Item.Value ?? string.Empty;
			}

			return string.Empty;
		}

		/// <summary>
		/// Writes the details of a problem for support, in the app's language: the step and the error text, never keys, codes
		/// or the PIN.
		/// </summary>
		/// <param name="Error">The error text, or an empty string when the provider didn't answer in time.</param>
		/// <returns>The details.</returns>
		private string DetailsFor(string Error)
		{
			string Text = string.IsNullOrEmpty(Error) ? ServiceRef.Localizer[nameof(AppResources.SignUpSetupTimedOut)] : Error;
			return ServiceRef.Localizer[nameof(AppResources.SignUpDetailsStep), this.Step.ToString()] + Environment.NewLine + Text;
		}

		/// <summary>
		/// Tries again to set up the basic ID: after a problem, when offline, or when it takes longer than usual.
		/// </summary>
		[RelayCommand]
		private async Task RetryAsync()
		{
			this.StartAttempt();

			if (!ServiceRef.NetworkService.IsOnline)
				return;

			await ServiceRef.XmppService.WaitForConnectedState(TimeSpan.FromSeconds(10));
			await this.TryAutoApplyAsync();
			await this.CheckApplicationStateAsync();
		}

		/// <summary>
		/// Copies the details of the problem, for the user to send to support.
		/// </summary>
		[RelayCommand]
		private async Task CopyDetailsAsync()
		{
			if (!this.HasErrorDetails)
				return;

			try
			{
				await Clipboard.Default.SetTextAsync(this.ErrorDetails);
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.SignUpDetailsCopied)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		private async Task CheckApplicationStateAsync()
		{
			if (ServiceRef.TagProfile.LegalIdentity is not LegalIdentity Identity)
			{
				if (this.IsAccountCreated && !this.hasAppliedForIdentity)
					await this.TryAutoApplyAsync();

				this.UpdateState();
				return;
			}

			switch (Identity.State)
			{
				case IdentityState.Approved:
					this.ErrorMessage = string.Empty;
					if (this.CoordinatorViewModel is not null)
						await this.CoordinatorViewModel.GoToStepCommand.ExecuteAsync(OnboardingStep.DefinePassword);
					break;

				case IdentityState.Created:
					this.ErrorMessage = string.Empty;
					break;

				case IdentityState.Rejected:
				case IdentityState.Obsoleted:
				case IdentityState.Compromised:
					await this.HandleIdentityFailureAsync(Identity.State);
					break;

				default:
					if (Identity.IsDiscarded())
						await this.HandleIdentityFailureAsync(Identity.State);
					break;
			}

			this.UpdateState();
		}

		/// <summary>
		/// Tells the user that the provider turned the application down, forgets it, and goes back to the phone number. The
		/// next application gets new keys. Only a turned-down identity is removed from the profile, never an approved one.
		/// </summary>
		/// <param name="State">What became of the application.</param>
		/// <returns>A task that completes when the phone number shows.</returns>
		private async Task HandleIdentityFailureAsync(IdentityState State)
		{
			string AlertTitle = State is IdentityState.Compromised or IdentityState.Obsoleted
				? ServiceRef.Localizer[nameof(AppResources.AlertOnboardingIdUnusableTitle)]
				: ServiceRef.Localizer[nameof(AppResources.AlertOnboardingApplicationRejectedTitle)];
			string Message = State switch
			{
				IdentityState.Compromised => ServiceRef.Localizer[nameof(AppResources.AlertOnboardingIdMisusedBody)],
				IdentityState.Obsoleted => ServiceRef.Localizer[nameof(AppResources.AlertOnboardingIdClosedBody)],
				_ => ServiceRef.Localizer[nameof(AppResources.AlertOnboardingApplicationRejectedBody)]
			};

			if (ServiceRef.TagProfile.LegalIdentity is LegalIdentity InProfile && InProfile.State != IdentityState.Approved)
				await ServiceRef.TagProfile.ClearLegalIdentity();

			this.hasAppliedForIdentity = false;
			this.setup.Forget();
			this.IsRestarted = false;

			await ServiceRef.AlertService.ShowErrorAsync(AlertTitle, Message);

			if (this.CoordinatorViewModel is not null)
				await this.CoordinatorViewModel.GoToStepCommand.ExecuteAsync(OnboardingStep.ValidatePhone);
		}

		/// <summary>
		/// Gets the properties of the application: the confirmed phone number, email address and country.
		/// </summary>
		/// <returns>The properties.</returns>
		private static Property[] CreateProperties()
		{
			return CreateRegisterModel().ToProperties(ServiceRef.XmppService);
		}

		private static RegisterIdentityModel CreateRegisterModel()
		{
			RegisterIdentityModel Model = new();
			string Value;
			if (!string.IsNullOrWhiteSpace(Value = ServiceRef.TagProfile?.PhoneNumber?.Trim() ?? string.Empty))
				Model.PhoneNr = Value;
			if (!string.IsNullOrWhiteSpace(Value = ServiceRef.TagProfile?.EMail?.Trim() ?? string.Empty))
				Model.EMail = Value;
			if (!string.IsNullOrWhiteSpace(Value = ServiceRef.TagProfile?.SelectedCountry?.Trim() ?? string.Empty))
				Model.CountryCode = Value;
			return Model;
		}
	}
}
