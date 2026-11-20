using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.Notification;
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
	/// <para>Applying and marking ready are two requests. When the second fails, the next attempt continues the application
	/// this visit sent, if <see cref="IdentityContinuationRules"/> allows it, by marking it ready again. Otherwise the step
	/// says that a new application is sent, and applies again with new keys. New keys are made on the first application of
	/// each visit and after the provider turned an application down; a retry within the visit uses the same keys.</para>
	/// </remarks>
	public partial class CreateAccountOnboardingStepViewModel : BaseOnboardingStepViewModel
	{
		private bool hasAppliedForIdentity;
		private bool callbacksRegistered;
		private bool keysMade;
		private bool isTakingLong;
		private int attempt;
		private string? sentIdentityId;
		private string lastError = string.Empty;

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
		/// If an earlier application of this visit couldn't be continued, so a new one is sent.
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
				this.callbacksRegistered = true;
			}

			if (this.CoordinatorViewModel?.Scenario == OnboardingScenario.ReverifyIdentity &&
				ServiceRef.TagProfile.LegalIdentity is LegalIdentity ExistingIdentity &&
				ExistingIdentity.State == IdentityState.Approved)
			{
				ServiceRef.LogService.LogInformational("Clearing approved identity prior to reverify onboarding step.");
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
			// A new visit: new keys for its first application, and only an application it sends itself may be continued.
			if (!this.hasAppliedForIdentity)
				this.StartVisit();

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

		partial void OnSetupStateChanged(AccountSetupState Value)
		{
			// The state shows in place of the one before, so it is said aloud for screen readers, but only while the step shows.
			if (this.CoordinatorViewModel?.CurrentStep == this.Step)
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
		/// Starts a new visit: its first application gets new keys, and nothing from an earlier visit is continued.
		/// </summary>
		private void StartVisit()
		{
			this.keysMade = false;
			this.sentIdentityId = null;
			this.IsRestarted = false;
		}

		/// <summary>
		/// Starts a new attempt: forgets an earlier problem and starts the time limit again.
		/// </summary>
		private void StartAttempt()
		{
			this.ErrorMessage = string.Empty;
			this.ErrorDetails = string.Empty;
			this.lastError = string.Empty;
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

			if (this.CoordinatorViewModel?.CurrentStep != this.Step)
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

			this.ErrorMessage = string.Empty;
			this.IsBusy = true;
			this.UpdateState();

			using CancellationTokenSource TimerCts = new(TimeSpan.FromSeconds(Constants.Timeouts.GenericRequest.Seconds));
			LegalIdentity? Identity = null;

			while (!TimerCts.Token.IsCancellationRequested)
			{
				try
				{
					if (this.sentIdentityId is not null)
					{
						// Marking ready failed before: continue that application if it may be, otherwise send a new one.
						(LegalIdentity? Continued, bool MayContinue) = await this.TryContinueAsync(this.sentIdentityId);
						Identity = Continued;

						if (Identity is null && !MayContinue)
						{
							ServiceRef.LogService.LogInformational("Identity application can't be continued; applying again with new keys.");
							this.sentIdentityId = null;
							this.keysMade = false;
							this.IsRestarted = true;
						}
					}

					if (Identity is null && this.sentIdentityId is null)
						Identity = await this.ApplyAsync();

					if (Identity is not null)
					{
						await ServiceRef.TagProfile.SetLegalIdentity(Identity, true);
						RegisterIdentityNotificationIgnoreFilter(Identity.Id);
						break;
					}
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
					this.lastError = Ex.GetType().Name + ": " + Ex.Message;
				}

				try
				{
					await Task.Delay(TimeSpan.FromSeconds(5), TimerCts.Token);
				}
				catch (TaskCanceledException)
				{
					break;
				}
			}

			this.IsBusy = false;

			if (Identity is null)
			{
				await ServiceRef.TagProfile.ClearLegalIdentity();
				ServiceRef.LogService.LogWarning("Legal identity application failed during onboarding.");
				this.hasAppliedForIdentity = false;
				this.ErrorDetails = this.DetailsFor(this.lastError);
				this.ErrorMessage = ServiceRef.Localizer[nameof(AppResources.PleaseTryAgain)];
			}

			this.UpdateState();
		}

		/// <summary>
		/// Applies for the basic ID and marks the application ready for approval. The application's identifier is kept as soon
		/// as it is known, so a failure to mark it ready can be continued.
		/// </summary>
		/// <returns>The application, once marked ready.</returns>
		/// <exception cref="Exception">If the provider could not be reached or refused a request.</exception>
		private async Task<LegalIdentity> ApplyAsync()
		{
			bool MakeNewKeys = !this.keysMade;
			Property[] Properties = CreateProperties();
			(bool _, LegalIdentity? Applied) = await ServiceRef.NetworkService.TryRequest(
				() => ServiceRef.XmppService.ApplyLegalIdentity(Properties, MakeNewKeys), true, false);

			if (Applied is null)
				throw new InvalidOperationException("The provider sent no application back.");

			// The keys are in use once an application carries them, so a retry within the visit keeps them.
			this.keysMade = true;
			string AppliedId = Applied.Id;
			this.sentIdentityId = AppliedId;

			await ServiceRef.NetworkService.TryRequest(
				() => ServiceRef.XmppService.ReadyLegalIdentityForApproval(AppliedId), true, false);
			return Applied;
		}

		/// <summary>
		/// Continues the application this visit sent, by marking it ready for approval again, if it may be continued.
		/// </summary>
		/// <param name="IdentityId">The identifier of the application this visit sent.</param>
		/// <returns>The application, when continued; otherwise null, and whether it may still be continued later, as when the
		/// provider couldn't be asked.</returns>
		/// <exception cref="Exception">If marking it ready failed, so it is tried again.</exception>
		private async Task<(LegalIdentity? Identity, bool MayContinue)> TryContinueAsync(string IdentityId)
		{
			if (this.CoordinatorViewModel is not OnboardingViewModel Coordinator)
				return (null, false);

			LegalIdentity? Waiting;
			try
			{
				Waiting = await ServiceRef.XmppService.GetLegalIdentity(IdentityId);
			}
			catch (Waher.Networking.XMPP.StanzaErrors.ItemNotFoundException)
			{
				return (null, false);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				this.lastError = Ex.GetType().Name + ": " + Ex.Message;
				return (null, true);
			}

			if (Waiting is null)
				return (null, false);

			KycReference? Owner = await ServiceRef.KycService.FindReferenceForIdentityAsync(Waiting);
			bool CanSign = await CanSignForAsync(Waiting);

			WaitingApplication Candidate = new(
				Waiting.Id,
				Waiting.State == IdentityState.Created,
				Owner is not null,
				!string.IsNullOrWhiteSpace(Waiting[Constants.XmppProperties.Preview]),
				CanSign,
				new ApplicationDetails(
					Waiting[Constants.XmppProperties.Phone] ?? string.Empty,
					Waiting[Constants.XmppProperties.EMail] ?? string.Empty,
					Waiting[Constants.XmppProperties.Country] ?? string.Empty));

			ApplicationDetails Confirmed = DetailsOf(CreateProperties());
			if (!IdentityContinuationRules.CanContinue(Coordinator.Scenario, this.sentIdentityId, Candidate, Confirmed))
				return (null, false);

			ServiceRef.LogService.LogInformational("Continuing the identity application this visit sent.");
			string WaitingId = Waiting.Id;
			await ServiceRef.NetworkService.TryRequest(
				() => ServiceRef.XmppService.ReadyLegalIdentityForApproval(WaitingId), true, false);
			return (Waiting, true);
		}

		/// <summary>
		/// Gets if the phone's keys can sign for an identity. When that can't be told, they can't.
		/// </summary>
		/// <param name="Identity">The identity.</param>
		/// <returns>If the phone can sign for it.</returns>
		private static async Task<bool> CanSignForAsync(LegalIdentity Identity)
		{
			try
			{
				return await ServiceRef.XmppService.CanSignWithCurrentKeysAsync(Identity);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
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
		/// Writes the details of a problem for support: the step and the error text, never keys, codes or the PIN.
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
		/// next application gets new keys.
		/// </summary>
		/// <param name="State">What became of the application.</param>
		/// <returns>A task that completes when the phone number shows.</returns>
		private async Task HandleIdentityFailureAsync(IdentityState State)
		{
			string Message = State switch
			{
				IdentityState.Compromised => ServiceRef.Localizer[nameof(AppResources.YourLegalIdentityHasBeenCompromised)],
				IdentityState.Obsoleted => ServiceRef.Localizer[nameof(AppResources.YourLegalIdentityHasBeenObsoleted)],
				_ => ServiceRef.Localizer[nameof(AppResources.YourApplicationWasRejected)]
			};

			await ServiceRef.TagProfile.ClearLegalIdentity();
			this.hasAppliedForIdentity = false;
			this.StartVisit();

			await ServiceRef.UiService.DisplayAlert(
				ServiceRef.Localizer[nameof(AppResources.ErrorTitle)],
				Message,
				ServiceRef.Localizer[nameof(AppResources.Ok)]);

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

		private static void RegisterIdentityNotificationIgnoreFilter(string IdentityId)
		{
			if (string.IsNullOrWhiteSpace(IdentityId))
				return;

			INotificationServiceV2 NotificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
			string IgnoredIdentityId = IdentityId;
			NotificationService.AddIgnoreFilter((NotificationIntent Intent) =>
			{
				if (!string.Equals(Intent.Channel, NeuroAccessMaui.Constants.PushChannels.Identities, StringComparison.OrdinalIgnoreCase))
					return NotificationFilterDecision.None;

				if (!string.Equals(Intent.EntityId, IgnoredIdentityId, StringComparison.OrdinalIgnoreCase))
					return NotificationFilterDecision.None;

				return new NotificationFilterDecision(true, true, true);
			});
		}
	}
}
