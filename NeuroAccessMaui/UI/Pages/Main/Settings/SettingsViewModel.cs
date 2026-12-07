using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Identity.ContactChange;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.Profiles;
using NeuroAccessMaui.Services.Tag;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Pages.Applications.Applications;
using NeuroAccessMaui.UI.Pages.Contracts;
using NeuroAccessMaui.UI.Pages.Identity;
using NeuroAccessMaui.UI.Pages.Identity.ChangeContact;
using NeuroAccessMaui.UI.Pages.Identity.ShowId;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using NeuroAccessMaui.UI.Pages.Main.Home;
using NeuroAccessMaui.UI.Pages.Main.NfcTester;
using NeuroAccessMaui.UI.Pages.Main.Settings.FreeSpace;
using NeuroAccessMaui.UI.Pages.Onboarding;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Contracts.EventArguments;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Main.Settings
{
	/// <summary>
	/// View model for Profile, the page behind the user's picture on Home: a summary of the user's ID, the ID and its
	/// applications, how the app looks and its language, how the app is unlocked, the ID on this phone, new features to try,
	/// freeing up space, and about the app.
	/// </summary>
	/// <remarks>
	/// The summary shows the ID card from <see cref="IIdCardService"/>, in the words Home uses for it. Unlocking and the PIN go
	/// through <see cref="IAuthenticationService"/>. Showing and sharing the ID, and the actions on it, go through
	/// <see cref="OwnIdActions"/>, and which of them show is decided by <see cref="IdentityViewRules.ActionsFor"/>, so Profile
	/// and Your ID behave the same.
	/// </remarks>
	public partial class SettingsViewModel : XmppViewModel
	{
		private readonly IAuthenticationService authenticationService = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
		private readonly IIdCardService idCardService;
		private readonly OwnIdActions ownIdActions;

		/// <summary>
		/// Counts the readings of the ID card, so a slow reading never replaces a newer one.
		/// </summary>
		private int cardVersion;

		/// <summary>
		/// If the switches are being set from the stored settings, so their change is not taken as the user's.
		/// </summary>
		private bool readingSwitches;

		/// <summary>
		/// If a change of how the app is unlocked, or of screenshots, waits for the user to confirm who they are.
		/// </summary>
		private bool changingSecurity;

		/// <summary>
		/// If the app is offline or could not connect, as opposed to connected or still connecting.
		/// </summary>
		private bool isOffline;

		private bool isSubscribed;
		private string? profilePhotoPath;

		/// <summary>
		/// Creates the view model for Profile.
		/// </summary>
		public SettingsViewModel()
			: base()
		{
			this.idCardService = ServiceRef.Provider.GetRequiredService<IIdCardService>();
			this.ownIdActions = new OwnIdActions(this.authenticationService);
			this.HasIdentity = ServiceRef.TagProfile.LegalIdentity is not null;
			this.IdActions = ActionsOf(ServiceRef.TagProfile.LegalIdentity, false);
			this.ReadSwitches();
			this.ReadTexts();
		}

		#region Lifecycle

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();
			this.Subscribe();
			this.NotifyCommandsCanExecuteChanged();
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			// Coming back from another page, the ID, the phone's settings or the language may have changed.
			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				this.ReadSwitches();
				this.ReadTexts();
			});

			await this.LoadCardAsync();
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			this.Unsubscribe();
			await base.OnDisposeAsync();
		}

		/// <inheritdoc/>
		protected override Task XmppService_ConnectionStateChanged(object? Sender, XmppState NewState)
		{
			return MainThread.InvokeOnMainThreadAsync(async () =>
			{
				await base.XmppService_ConnectionStateChanged(Sender, NewState);
				this.NotifyCommandsCanExecuteChanged();
			});
		}

		/// <inheritdoc/>
		protected override void SetConnectionStateAndText(XmppState State)
		{
			base.SetConnectionStateAndText(State);

			this.isOffline = State is XmppState.Offline or XmppState.Error;
			this.OnPropertyChanged(nameof(this.ShowsOffline));
		}

		/// <inheritdoc/>
		public override void SetIsBusy(bool IsBusy)
		{
			base.SetIsBusy(IsBusy);
			this.NotifyCommandsCanExecuteChanged();
		}

		/// <inheritdoc/>
		public override async Task GoBack()
		{
			if (this.RestartNeeded)
				await App.StopAsync();
			else
				await base.GoBack();
		}

		/// <summary>
		/// Tells the commands that need a connection to check again if they can run.
		/// </summary>
		private void NotifyCommandsCanExecuteChanged()
		{
			this.RevokeCommand.NotifyCanExecuteChanged();
			this.CompromiseCommand.NotifyCanExecuteChanged();
			this.TransferCommand.NotifyCanExecuteChanged();
			this.ChangePasswordCommand.NotifyCanExecuteChanged();
			this.OnPropertyChanged(nameof(this.ShowsOffline));
		}

		/// <summary>
		/// Starts listening for changes to the ID and its applications, the user's card, the language, and whether
		/// screenshots are blocked.
		/// </summary>
		private void Subscribe()
		{
			if (this.isSubscribed)
				return;

			ServiceRef.XmppService.LegalIdentityChanged += this.XmppService_LegalIdentityChanged;
			ServiceRef.XmppService.IdentityApplicationChanged += this.XmppService_IdentityApplicationChanged;
			ServiceRef.TagProfile.Changed += this.TagProfile_Changed;
			ServiceRef.KycService.ApplicationReviewUpdated += this.KycService_ApplicationReviewUpdated;
			ProfileService.Changed += this.ProfileService_Changed;
			LocalizationManager.CurrentCultureChanged += this.Localization_CurrentCultureChanged;
			WeakReferenceMessenger.Default.Register<ScreenProtectionChangedMessage>(this, this.HandleScreenProtectionChanged);

			this.isSubscribed = true;
		}

		/// <summary>
		/// Stops listening for changes.
		/// </summary>
		private void Unsubscribe()
		{
			if (!this.isSubscribed)
				return;

			ServiceRef.XmppService.LegalIdentityChanged -= this.XmppService_LegalIdentityChanged;
			ServiceRef.XmppService.IdentityApplicationChanged -= this.XmppService_IdentityApplicationChanged;
			ServiceRef.TagProfile.Changed -= this.TagProfile_Changed;
			ServiceRef.KycService.ApplicationReviewUpdated -= this.KycService_ApplicationReviewUpdated;
			ProfileService.Changed -= this.ProfileService_Changed;
			LocalizationManager.CurrentCultureChanged -= this.Localization_CurrentCultureChanged;
			WeakReferenceMessenger.Default.Unregister<ScreenProtectionChangedMessage>(this);

			this.isSubscribed = false;
		}

		private Task XmppService_LegalIdentityChanged(object? Sender, LegalIdentityEventArgs Args)
		{
			return this.LoadCardAsync();
		}

		private Task XmppService_IdentityApplicationChanged(object? Sender, LegalIdentityEventArgs Args)
		{
			return this.LoadCardAsync();
		}

		private void TagProfile_Changed(object? Sender, PropertyChangedEventArgs Args)
		{
			if (string.IsNullOrEmpty(Args.PropertyName) ||
				Args.PropertyName == nameof(ITagProfile.IdentityApplication) ||
				Args.PropertyName == nameof(ITagProfile.LegalIdentity) ||
				Args.PropertyName == nameof(ITagProfile.NrReviews))
			{
				_ = this.LoadCardAsync();
			}
		}

		private void KycService_ApplicationReviewUpdated(object? Sender, ApplicationReviewEventArgs Args)
		{
			_ = this.LoadCardAsync();
		}

		private void ProfileService_Changed(object? Sender, EventArgs Args)
		{
			_ = this.LoadCardAsync();
		}

		/// <summary>
		/// Shows whether screenshots are blocked, after the user changed it or blocking came back on its own.
		/// </summary>
		/// <param name="Recipient">This view model.</param>
		/// <param name="Message">The new state.</param>
		private void HandleScreenProtectionChanged(object Recipient, ScreenProtectionChangedMessage Message)
		{
			MainThread.BeginInvokeOnMainThread(this.ReadSwitches);
		}

		private void Localization_CurrentCultureChanged(object? Sender, CultureInfo Culture)
		{
			MainThread.BeginInvokeOnMainThread(this.ReadTexts);
			_ = this.LoadCardAsync();
		}

		#endregion

		#region Your ID

		/// <summary>
		/// What the summary at the top shows for the user's ID: the state in words, its chip, and if the ID can be shown. It
		/// is the ID card from the ID card service, in the words Home uses.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasCard))]
		private HomeIdCard? card;

		/// <summary>
		/// If the ID card is being read for the first time.
		/// </summary>
		[ObservableProperty]
		private bool isCardLoading = true;

		/// <summary>
		/// If the ID card could not be read.
		/// </summary>
		[ObservableProperty]
		private bool cardFailed;

		/// <summary>
		/// The user's name in the summary: the name on the ID, else the name on the user's card, else none.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasDisplayName))]
		private string? displayName;

		/// <summary>
		/// The user's photo in the summary, or null to show the initials.
		/// </summary>
		[ObservableProperty]
		private ImageSource? profilePhoto;

		/// <summary>
		/// If the app has an ID for the user, which Personal details, Share and the actions on the ID need.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ApplicationsCardPosition))]
		private bool hasIdentity;

		/// <summary>
		/// Which actions on the ID show, as Your ID decides them: moving it, reporting it as misused, and starting over.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(MoveCardPosition))]
		[NotifyPropertyChangedFor(nameof(ReportCardPosition))]
		[NotifyPropertyChangedFor(nameof(StartOverCardPosition))]
		private IdentityPageActions idActions = new();

		/// <summary>
		/// The phone number on Profile: the ID's number, what it is changing to, or that none was added.
		/// </summary>
		[ObservableProperty]
		private string phoneText = string.Empty;

		/// <summary>
		/// The email address on Profile: the ID's address, what it is changing to, or that none was added.
		/// </summary>
		[ObservableProperty]
		private string eMailText = string.Empty;

		/// <summary>
		/// If Profile shows the phone number and email address, which open their change. Only an approved ID can be replaced
		/// with one that has new ones.
		/// </summary>
		[ObservableProperty]
		private bool showsContactRows;

		/// <summary>
		/// If the summary of the ID shows.
		/// </summary>
		public bool HasCard => this.Card is not null;

		/// <summary>
		/// If the summary shows the user's name.
		/// </summary>
		public bool HasDisplayName => !string.IsNullOrEmpty(this.DisplayName);

		/// <summary>
		/// The stable key that picks the colour of the user's picture: the user's chat address, as on Home.
		/// </summary>
		public string? ProfileColorKey
		{
			get
			{
				string? Account = ServiceRef.TagProfile.Account;
				string? Domain = ServiceRef.TagProfile.Domain;

				return string.IsNullOrEmpty(Account) || string.IsNullOrEmpty(Domain) ? null : Account + "@" + Domain;
			}
		}

		/// <summary>
		/// Where ID applications sits in its card: last after Personal details, or alone without an ID.
		/// </summary>
		public ListCardPosition ApplicationsCardPosition => this.HasIdentity ? ListCardPosition.Last : ListCardPosition.Only;

		/// <summary>
		/// Where "Move to a new phone" sits in the card of the ID on this phone.
		/// </summary>
		public ListCardPosition MoveCardPosition => PositionOf(false, this.IdActions.ShowsReportMisused || this.IdActions.ShowsStartOver);

		/// <summary>
		/// Where "Report ID as misused" sits in the card of the ID on this phone.
		/// </summary>
		public ListCardPosition ReportCardPosition => PositionOf(this.IdActions.ShowsMove, this.IdActions.ShowsStartOver);

		/// <summary>
		/// Where "Start over with a new ID" sits in the card of the ID on this phone.
		/// </summary>
		public ListCardPosition StartOverCardPosition => PositionOf(this.IdActions.ShowsMove || this.IdActions.ShowsReportMisused, false);

		/// <summary>
		/// Reads the ID card, and the user's name and photo for the summary.
		/// </summary>
		private async Task LoadCardAsync()
		{
			int Reading = Interlocked.Increment(ref this.cardVersion);

			try
			{
				IdCard Loaded = await this.idCardService.GetAsync();
				HomeIdCard Shown = HomeIdCard.From(Loaded);
				(string? CardName, string? PhotoPath) = await LoadProfileAsync();
				string? LegalFirstName = ServiceRef.TagProfile.LegalIdentity?[Constants.XmppProperties.FirstName];
				string? Name = Loaded.FullName ?? CardName ?? LegalFirstName;
				bool Identified = ServiceRef.TagProfile.LegalIdentity is not null;
				IdentityPageActions Actions = ActionsOf(Loaded.Identity, Loaded.CanShowId);
				(string Phone, string EMail, bool ShowsContact) = await ReadContactAsync();

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (Reading != this.cardVersion)
						return;

					this.Card = Shown;
					this.PhoneText = Phone;
					this.EMailText = EMail;
					this.ShowsContactRows = ShowsContact;
					this.DisplayName = Name;
					this.HasIdentity = Identified;
					this.IdActions = Actions;
					this.CardFailed = false;
					this.IsCardLoading = false;

					if (PhotoPath != this.profilePhotoPath)
					{
						this.profilePhotoPath = PhotoPath;
						this.ProfilePhoto = PhotoPath is null ? null : ImageSource.FromFile(PhotoPath);
					}
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (Reading != this.cardVersion)
						return;

					this.CardFailed = true;
					this.IsCardLoading = false;
				});
			}
		}

		/// <summary>
		/// Reads the phone number and email address Profile shows. A change that waits shows what the detail is changing to.
		/// </summary>
		/// <returns>The texts of the phone number and email address, and if they show: only with an approved ID.</returns>
		private static async Task<(string Phone, string EMail, bool Shows)> ReadContactAsync()
		{
			if (ServiceRef.TagProfile.LegalIdentity?.State != IdentityState.Approved)
				return (string.Empty, string.Empty, false);

			(string Phone, string EMail, string _) = ContactChangeService.CurrentDetails();
			KeptContactChange? Kept = await ContactChangeStore.LoadAsync();
			KeptContactChange? Waiting = Kept is not null && ContactChangeRules.IsWaiting(Kept.Stage) ? Kept : null;

			return (
				ContactText(Phone, Waiting?.Kind == ContactChangeKind.Phone ? Waiting.Phone : null),
				ContactText(EMail, Waiting?.Kind == ContactChangeKind.EMail ? Waiting.EMail : null),
				true);
		}

		/// <summary>
		/// Gets the text of a phone number or email address on Profile.
		/// </summary>
		/// <param name="Current">What the ID has, or an empty string.</param>
		/// <param name="ChangingTo">What a change that waits changes it to, or null.</param>
		/// <returns>What it is changing to, else what the ID has, else that none was added.</returns>
		private static string ContactText(string Current, string? ChangingTo)
		{
			if (!string.IsNullOrEmpty(ChangingTo))
				return ServiceRef.Localizer[nameof(AppResources.SettingsContactChanging), ChangingTo];

			return string.IsNullOrEmpty(Current) ? ServiceRef.Localizer[nameof(AppResources.SettingsContactNotAdded)] : Current;
		}

		/// <summary>
		/// Reads the name and photo on the user's card. A card that can't be read leaves the summary with the ID's name and
		/// the initials.
		/// </summary>
		/// <returns>The name, if any, and the file with the photo, if any.</returns>
		private static async Task<(string? Name, string? PhotoPath)> LoadProfileAsync()
		{
			try
			{
				MyProfile Profile = await ProfileService.GetAsync();
				string? Name = string.IsNullOrWhiteSpace(Profile.Name) ? null : Profile.Name;
				string? PhotoPath = Profile.Photo is null ? null : await PhotoCache.StoreAsync(Profile.Photo);

				return (Name, PhotoPath);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return (null, null);
			}
		}

		/// <summary>
		/// Decides which actions on the user's ID Profile offers, as Your ID does. A Personal ID is stopped on Your ID, so
		/// Profile offers starting over only for the basic ID.
		/// </summary>
		/// <param name="Identity">The user's ID, if any.</param>
		/// <param name="CanShowId">If the ID can be shown, from the ID card.</param>
		/// <returns>The actions.</returns>
		private static IdentityPageActions ActionsOf(LegalIdentity? Identity, bool CanShowId)
		{
			bool IsPersonalId = Identity is not null && OwnIdReading.HasPersonName(Identity);

			return IdentityViewRules.ActionsFor(IdentityViewer.Own, OwnIdActions.StatusOf(Identity), CanShowId, false, false,
				IsPersonalId: IsPersonalId);
		}

		/// <summary>
		/// Reads the ID card again, after it could not be read.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private Task RetryAsync()
		{
			return this.LoadCardAsync();
		}

		/// <summary>
		/// Shows the code of the user's ID for someone to scan, after they have confirmed who they are.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private static async Task ShowIdAsync()
		{
			try
			{
				await OwnIdActions.ShowMyIdAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Shows the user's ID and what it says about them, after they have confirmed who they are.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ShowPersonalDetailsAsync()
		{
			try
			{
				if (await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.ViewId))
					await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Shares the user's ID: a sheet that lists what the other person gets, with the phone's share menu and a link to copy.
		/// Each of them asks the user to confirm who they are, once the user has seen what is shared.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ShareIdAsync()
		{
			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			if (Identity is null || !(this.Card?.ShowsShowId ?? false))
				return;

			try
			{
				await ShareIdSheet.ShowAsync(Identity);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertSettingsShareIdFailedTitle)]);
			}
		}

		/// <summary>
		/// Opens the change of the phone number, which gives a new ID.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private static Task ChangePhoneAsync()
		{
			return OpenChangeAsync(ContactChangeKind.Phone);
		}

		/// <summary>
		/// Opens the change of the email address, which gives a new ID.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private static Task ChangeEMailAsync()
		{
			return OpenChangeAsync(ContactChangeKind.EMail);
		}

		/// <summary>
		/// Opens the page that changes the phone number or email address.
		/// </summary>
		/// <param name="Kind">What is changed.</param>
		/// <returns>A task that completes when the page has opened, or the failure was logged.</returns>
		private static async Task OpenChangeAsync(ContactChangeKind Kind)
		{
			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(ChangeContactPage), new ChangeContactNavigationArgs(Kind));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Opens the list of the user's ID applications.
		/// </summary>
		[RelayCommand]
		private static async Task ShowIdApplicationsAsync()
		{
			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(ApplicationsPage));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		#endregion

		#region App

		/// <summary>
		/// How the app looks, in words: the same as the phone, light or dark.
		/// </summary>
		[ObservableProperty]
		private string appearanceText = string.Empty;

		/// <summary>
		/// The language the app uses, in that language.
		/// </summary>
		[ObservableProperty]
		private string languageText = string.Empty;

		/// <summary>
		/// The app's version, as About the app shows it.
		/// </summary>
		[ObservableProperty]
		private string versionText = string.Empty;

		/// <summary>
		/// If a restart is needed when the user leaves the page.
		/// </summary>
		[ObservableProperty]
		private bool restartNeeded;

		/// <summary>
		/// How the app looks now: <see cref="AppTheme.Unspecified"/> when it follows the phone.
		/// </summary>
		public static AppTheme CurrentDisplayMode
		{
			get
			{
				AppTheme? Result = Application.Current?.UserAppTheme;

				if (!Result.HasValue)
					Result = Application.Current?.PlatformAppTheme;

				return Result ?? AppTheme.Unspecified;
			}
		}

		/// <summary>
		/// Lets the user pick how the app looks.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ChooseAppearanceAsync()
		{
			try
			{
				await AppearanceSheet.ShowAsync(CurrentDisplayMode, this.SetAppearance);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Lets the user pick the app's language, on the language sheet.
		/// </summary>
		[RelayCommand]
		private static async Task ChangeLanguageAsync()
		{
			try
			{
				await LanguageSheet.ShowAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Shows the app's version and build, and the phone it runs on.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private static async Task ShowAboutAsync()
		{
			try
			{
				await AboutSheet.ShowAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Makes the app look as the user picked.
		/// </summary>
		/// <param name="Theme">The look. <see cref="AppTheme.Unspecified"/> follows the phone.</param>
		private void SetAppearance(AppTheme Theme)
		{
			try
			{
				if (Theme != CurrentDisplayMode)
					ServiceRef.ThemeService.SetTheme(Theme);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			this.AppearanceText = AppearanceTextOf(CurrentDisplayMode);
		}

		/// <summary>
		/// Writes the texts the page puts together itself, in the app's language.
		/// </summary>
		private void ReadTexts()
		{
			this.AppearanceText = AppearanceTextOf(CurrentDisplayMode);
			this.LanguageText = App.SelectedLanguage.MyNativeName;
			this.VersionText = ServiceRef.Localizer[nameof(AppResources.SettingsVersion), AppInfo.VersionString];
			this.OnPropertyChanged(nameof(this.BiometricsTitle));
			this.OnPropertyChanged(nameof(this.UnlockText));
			this.OnPropertyChanged(nameof(this.ScreenCaptureText));
		}

		/// <summary>
		/// Says how the app looks, in words.
		/// </summary>
		/// <param name="Theme">The look.</param>
		/// <returns>The text.</returns>
		private static string AppearanceTextOf(AppTheme Theme)
		{
			return Theme switch
			{
				AppTheme.Light => ServiceRef.Localizer[nameof(AppResources.SettingsAppearanceLight)],
				AppTheme.Dark => ServiceRef.Localizer[nameof(AppResources.SettingsAppearanceDark)],
				_ => ServiceRef.Localizer[nameof(AppResources.SettingsAppearancePhone)]
			};
		}

		#endregion

		#region Security

		/// <summary>
		/// If the phone can unlock the app with a fingerprint or the face.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ChangePinCardPosition))]
		private bool canUseBiometrics;

		/// <summary>
		/// If the app is unlocked with the fingerprint or face first, with the PIN as backup. The user turns it on or off, and
		/// confirms who they are before it changes.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(UnlockText))]
		private bool usesBiometrics;

		/// <summary>
		/// If the phone lets the app block screenshots and screen recording.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ChangePinCardPosition))]
		private bool canProhibitScreenCapture;

		/// <summary>
		/// If screenshots and screen recording of the app are blocked. The user confirms who they are before it changes.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ScreenCaptureText))]
		private bool blocksScreenCapture;

		/// <summary>
		/// The name of the biometric switch, after the check the phone has: Face ID, the face, or the fingerprint, which
		/// covers Touch ID. Where the phone does not tell which, as on Android, it names both the fingerprint and the face.
		/// </summary>
		public string BiometricsTitle => UnlockCheckRules.Of(ServiceRef.PlatformSpecific.GetBiometricMethod(), true) switch
		{
			UnlockCheck.FaceId => ServiceRef.Localizer[nameof(AppResources.SettingsUnlockFaceId)],
			UnlockCheck.Face => ServiceRef.Localizer[nameof(AppResources.SettingsUnlockFace)],
			UnlockCheck.Fingerprint => ServiceRef.Localizer[nameof(AppResources.SettingsUnlockFingerprint)],
			_ => ServiceRef.Localizer[nameof(AppResources.SettingsUnlockFingerprintOrFace)]
		};

		/// <summary>
		/// How the app is unlocked now, in words, naming the check as <see cref="BiometricsTitle"/> does.
		/// </summary>
		public string UnlockText
		{
			get
			{
				if (!this.UsesBiometrics)
					return ServiceRef.Localizer[nameof(AppResources.SettingsUnlockOff)];

				return UnlockCheckRules.Of(ServiceRef.PlatformSpecific.GetBiometricMethod(), true) switch
				{
					UnlockCheck.FaceId => ServiceRef.Localizer[nameof(AppResources.SettingsUnlockFaceIdOn)],
					UnlockCheck.Face => ServiceRef.Localizer[nameof(AppResources.SettingsUnlockFaceOn)],
					UnlockCheck.Fingerprint => ServiceRef.Localizer[nameof(AppResources.SettingsUnlockFingerprintOn)],
					_ => ServiceRef.Localizer[nameof(AppResources.SettingsUnlockFingerprintOrFaceOn)]
				};
			}
		}

		/// <summary>
		/// If screenshots are blocked or allowed, in words.
		/// </summary>
		public string ScreenCaptureText => this.BlocksScreenCapture
			? ServiceRef.Localizer[nameof(AppResources.SettingsScreenshotsBlocked)]
			: ServiceRef.Localizer[nameof(AppResources.SettingsScreenshotsAllowed)];

		/// <summary>
		/// Where Change PIN sits in the security card, between the biometric switch and the screenshot switch when they show.
		/// </summary>
		public ListCardPosition ChangePinCardPosition => PositionOf(this.CanUseBiometrics, this.CanProhibitScreenCapture);

		/// <summary>
		/// If the app is offline, or could not connect, so the actions that need a connection are off and a notice says why.
		/// Nothing shows while the app is still connecting.
		/// </summary>
		public bool ShowsOffline => this.isOffline;

		/// <summary>
		/// If the commands that need a connection can run.
		/// </summary>
		public bool CanExecuteCommands => !this.IsBusy && this.IsConnected;

		/// <summary>
		/// Lets the user choose a new PIN, after confirming who they are. The app also makes a new password for its
		/// connection.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanExecuteCommands))]
		private async Task ChangePasswordAsync()
		{
			try
			{
				if (await this.authenticationService.CheckUserBlockingAsync())
					return;

				if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.ChangePassword, true))
					return;

				await ServiceRef.XmppService.TryGenerateAndChangePassword();
				await ServiceRef.NavigationService.GoToAsync(nameof(OnboardingPage), new OnboardingNavigationArgs() { Scenario = OnboardingScenario.ChangePin });

				if (!WeakReferenceMessenger.Default.IsRegistered<RegistrationPageMessage>(this))
					WeakReferenceMessenger.Default.Register<RegistrationPageMessage>(this, this.HandleRegistrationPageMessage);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertSettingsChangePinFailedTitle)]);
			}
		}

		/// <summary>
		/// Tells the user the PIN was changed, when the steps that set it are done.
		/// </summary>
		/// <param name="Recipient">This view model.</param>
		/// <param name="Message">The step the PIN change reached.</param>
		private async void HandleRegistrationPageMessage(object Recipient, RegistrationPageMessage Message)
		{
			if (Message.Step != RegistrationStep.Complete)
				return;

			try
			{
				WeakReferenceMessenger.Default.Unregister<RegistrationPageMessage>(this);
				await ServiceRef.ToastService.ShowDoneAsync(ServiceRef.Localizer[nameof(AppResources.AlertPinChangeDone)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		partial void OnUsesBiometricsChanged(bool Value)
		{
			if (!this.readingSwitches)
				_ = this.ChangeUnlockMethodAsync(Value);
		}

		partial void OnBlocksScreenCaptureChanged(bool Value)
		{
			if (!this.readingSwitches)
				_ = this.ChangeScreenCaptureAsync(Value);
		}

		/// <summary>
		/// Turns unlocking with the fingerprint or face on or off, once the user has confirmed who they are. The switch goes
		/// back if they don't.
		/// </summary>
		/// <param name="UseBiometrics">If the fingerprint or face is to unlock the app first, with the PIN as backup.</param>
		private async Task ChangeUnlockMethodAsync(bool UseBiometrics)
		{
			if (this.changingSecurity)
				return;

			this.changingSecurity = true;

			try
			{
				AuthenticationMethod Method = UseBiometrics ? AuthenticationMethod.Fingerprint : AuthenticationMethod.Password;
				if (Method == ServiceRef.TagProfile.AuthenticationMethod)
					return;

				if (Method == AuthenticationMethod.Password && !ServiceRef.TagProfile.HasLocalPassword)
				{
					await ServiceRef.AlertService.ShowErrorAsync(
						ServiceRef.Localizer[nameof(AppResources.AlertSettingsNoPinTitle)],
						ServiceRef.Localizer[nameof(AppResources.AlertSettingsNoPinBody)]);
					return;
				}

				if (await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.ChangeAuthenticationMethod, true))
					ServiceRef.TagProfile.AuthenticationMethod = Method;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				this.changingSecurity = false;
				await MainThread.InvokeOnMainThreadAsync(this.ReadSwitches);
			}
		}

		/// <summary>
		/// Blocks or allows screenshots and screen recording, once the user has confirmed who they are. The switch goes back
		/// if they don't.
		/// </summary>
		/// <param name="Block">If screenshots and screen recording are to be blocked.</param>
		private async Task ChangeScreenCaptureAsync(bool Block)
		{
			if (this.changingSecurity)
				return;

			this.changingSecurity = true;

			try
			{
				if (!ServiceRef.PlatformSpecific.CanProhibitScreenCapture || Block == ServiceRef.PlatformSpecific.ProhibitScreenCapture)
					return;

				// Allowing screenshots always asks, also right after the user confirmed who they are for something else.
				AuthenticationPurpose Purpose = Block ? AuthenticationPurpose.ProhibitScreenCapture : AuthenticationPurpose.PermitScreenCapture;
				if (await this.authenticationService.AuthenticateUserAsync(Purpose, !Block))
					ServiceRef.PlatformSpecific.ProhibitScreenCapture = Block;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				this.changingSecurity = false;
				await MainThread.InvokeOnMainThreadAsync(this.ReadSwitches);
			}
		}

		/// <summary>
		/// Sets the switches from the phone and the stored settings, without taking it as the user's change.
		/// </summary>
		private void ReadSwitches()
		{
			this.readingSwitches = true;

			try
			{
				this.CanUseBiometrics = ServiceRef.PlatformSpecific.SupportsFingerprintAuthentication;
				this.UsesBiometrics = ServiceRef.TagProfile.AuthenticationMethod == AuthenticationMethod.Fingerprint;
				this.CanProhibitScreenCapture = ServiceRef.PlatformSpecific.CanProhibitScreenCapture;
				this.BlocksScreenCapture = ServiceRef.PlatformSpecific.ProhibitScreenCapture;
				this.OnPropertyChanged(nameof(this.IsBetaEnabled));
			}
			finally
			{
				this.readingSwitches = false;
			}
		}

		/// <summary>
		/// Gets where a row sits in its card, from the rows that show before and after it.
		/// </summary>
		/// <param name="HasBefore">If a row shows before it.</param>
		/// <param name="HasAfter">If a row shows after it.</param>
		/// <returns>The position.</returns>
		private static ListCardPosition PositionOf(bool HasBefore, bool HasAfter)
		{
			if (HasBefore)
				return HasAfter ? ListCardPosition.Middle : ListCardPosition.Last;

			return HasAfter ? ListCardPosition.First : ListCardPosition.Only;
		}

		#endregion

		#region Your ID on this phone

		/// <summary>
		/// Moves the user's ID to a new phone: after the user has chosen to on a sheet and entered the PIN, the app makes a
		/// one-time code for the new phone to scan.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanExecuteCommands))]
		private Task TransferAsync()
		{
			return this.ownIdActions.MoveToNewPhoneAsync(this.SetIsBusy);
		}

		/// <summary>
		/// Reports the user's ID as misused, after the user has chosen to on a sheet and confirmed who they are, so nobody can
		/// use it any more, and lets the user get a new ID.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanExecuteCommands))]
		private Task CompromiseAsync()
		{
			return this.ownIdActions.ReportMisusedAsync(this.SetIsBusy);
		}

		/// <summary>
		/// Starts over with a new ID, after the user has chosen to on a sheet and confirmed who they are: the ID is removed
		/// from the app, and the user applies again.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanExecuteCommands))]
		private Task RevokeAsync()
		{
			return this.ownIdActions.StartOverAsync();
		}

		#endregion

		#region More

		/// <summary>
		/// If parts of the app that are still being finished show, such as smart things and the ID chip test.
		/// </summary>
		public bool IsBetaEnabled
		{
			get => ServiceRef.TagProfile.HasBetaFeatures;
			set
			{
				if (value != ServiceRef.TagProfile.HasBetaFeatures)
				{
					ServiceRef.TagProfile.HasBetaFeatures = value;
					this.OnPropertyChanged(nameof(this.IsBetaEnabled));
				}
			}
		}

		/// <summary>
		/// Opens the test of reading an ID chip, one of the new features to try.
		/// </summary>
		[RelayCommand]
		private static async Task ShowNfcTesterAsync()
		{
			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(NfcTesterPage), BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Opens Free up space, which says what it removes and asks before it does.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private static async Task FreeUpSpaceAsync()
		{
			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(FreeSpacePage));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		#endregion
	}
}
