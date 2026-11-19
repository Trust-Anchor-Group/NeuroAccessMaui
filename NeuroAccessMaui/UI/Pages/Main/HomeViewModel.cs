using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDaler;
using Microsoft.Extensions.DependencyInjection;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.Profiles;
using NeuroAccessMaui.Services.Tag;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Pages.Applications.Applications;
using NeuroAccessMaui.UI.Pages.Contacts.MyContacts;
using NeuroAccessMaui.UI.Pages.Contracts.MyContracts;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using NeuroAccessMaui.UI.Pages.Kyc;
using NeuroAccessMaui.UI.Pages.Main.Home;
using NeuroAccessMaui.UI.Pages.Main.Settings;
using NeuroAccessMaui.UI.Pages.Notifications;
using NeuroAccessMaui.UI.Pages.Onboarding;
using NeuroAccessMaui.UI.Pages.Things.MyThings;
using NeuroAccessMaui.UI.Pages.Wallet;
using NeuroAccessMaui.UI.Pages.Wallet.MyTokens;
using NeuroAccessMaui.UI.Pages.Wallet.RequestPayment;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Contracts.EventArguments;

namespace NeuroAccessMaui.UI.Pages.Main
{
	/// <summary>
	/// Home: the user's picture and greeting, the ID card, the requests that need the user, four shortcuts, the rest of the
	/// app, and the banner of the provider of the user's ID.
	/// </summary>
	public partial class HomeViewModel : QrXmppViewModel
	{
		/// <summary>
		/// The most rows shown under Needs you. Notifications lists them all.
		/// </summary>
		private const int maxNeedsYou = 3;

		private readonly IAuthenticationService authenticationService = ServiceRef.AuthenticationService;
		private readonly INotificationServiceV2 notificationService;
		private readonly IIdCardService idCardService;

		/// <summary>
		/// The ID card last worked out, which decides where the card's buttons lead.
		/// </summary>
		private IdCard? idCard;

		/// <summary>
		/// Counts the times the ID card is worked out, so only the latest result is shown.
		/// </summary>
		private int idCardVersion;

		/// <summary>
		/// Counts the changes to the connection, so the offline notice only shows when the app is still offline after a
		/// moment. Only used on the main thread.
		/// </summary>
		private int offlineVersion;

		/// <summary>
		/// If the page listens to the services. It does while it shows.
		/// </summary>
		private bool isSubscribed;

		/// <summary>
		/// If the page has started, so changes to the connection update it. The base class sets the connection while it is
		/// created, before the page has started.
		/// </summary>
		private bool isStarted;

		/// <summary>
		/// The file of the photo in <see cref="ProfilePhoto"/>, so the photo is only replaced when it changed.
		/// </summary>
		private string? profilePhotoPath;

		/// <summary>
		/// Creates the view model of Home.
		/// </summary>
		public HomeViewModel()
			: base()
		{
			this.notificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
			this.idCardService = ServiceRef.Provider.GetRequiredService<IIdCardService>();

			// Until the user's card is read, the greeting uses the first name in the user's ID.
			string? LegalFirstName = ServiceRef.TagProfile.LegalIdentity?[Constants.XmppProperties.FirstName];
			this.ProfileName = LegalFirstName;
			this.Greeting = GreetingFor(FirstWord(LegalFirstName));

			if (Application.Current is not null)
				Application.Current.RequestedThemeChanged += this.Application_RequestedThemeChanged;
		}

		#region Header

		/// <summary>
		/// The greeting at the top of the page, with the user's first name when it is known.
		/// </summary>
		[ObservableProperty]
		private string greeting = string.Empty;

		/// <summary>
		/// The user's name, whose initials the picture that opens Profile shows when there is no photo.
		/// </summary>
		[ObservableProperty]
		private string? profileName;

		/// <summary>
		/// The user's photo on the picture that opens Profile, or null to show the initials.
		/// </summary>
		[ObservableProperty]
		private ImageSource? profilePhoto;

		/// <summary>
		/// The number of unread notifications, on the bell.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasUnreadNotifications))]
		[NotifyPropertyChangedFor(nameof(NotificationsDescription))]
		private int unreadNotificationCount;

		/// <summary>
		/// The stable key that picks the colour of the user's picture: the user's chat address, as for other people.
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
		/// If there are unread notifications, which the bell's badge shows.
		/// </summary>
		public bool HasUnreadNotifications => this.UnreadNotificationCount > 0;

		/// <summary>
		/// What screen readers say for the notifications button, with the number of unread notifications.
		/// </summary>
		public string NotificationsDescription => this.UnreadNotificationCount > 0
			? ServiceRef.Localizer[nameof(AppResources.HomeNotificationsUnread), this.UnreadNotificationCount]
			: ServiceRef.Localizer[nameof(AppResources.Notifications)];

		/// <inheritdoc/>
		public override Task<string> Title => Task.FromResult(ContactInfo.GetFriendlyName(ServiceRef.TagProfile.LegalIdentity));

		#endregion

		#region State

		/// <summary>
		/// If the page is reading the ID card and the requests for the first time.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsLoaded))]
		[NotifyPropertyChangedFor(nameof(HasCard))]
		private bool isLoading = true;

		/// <summary>
		/// What the ID card shows, or null before it has been worked out.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasCard))]
		private HomeIdCard? card;

		/// <summary>
		/// The number of requests that need the user, next to the Needs you heading, or null when there are none.
		/// </summary>
		[ObservableProperty]
		private string? needsYouCount;

		/// <summary>
		/// The number of contacts, on the Contacts row, or null when there are none.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasContactsCount))]
		private string? contactsCount;

		/// <summary>
		/// If the ID card could not be worked out the last time it was read.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasLoadError))]
		private bool idCardFailed;

		/// <summary>
		/// If the requests could not be read the last time, so Needs you can't say that nothing needs the user.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasLoadError))]
		[NotifyPropertyChangedFor(nameof(ShowsNeedsYouEmpty))]
		private bool needsYouFailed;

		/// <summary>
		/// If the notice that sending and requesting money need a connection shows. It shows when the app has been offline
		/// for a moment.
		/// </summary>
		[ObservableProperty]
		private bool showsOffline;

		/// <summary>
		/// If the provider's branding has loaded, so the banner can show.
		/// </summary>
		[ObservableProperty]
		private bool themeLoaded;

		/// <summary>
		/// The newest requests that need the user, at most three.
		/// </summary>
		public ObservableCollection<NeedsYouItem> NeedsYou { get; } = [];

		/// <summary>
		/// If the page has read the ID card and the requests once.
		/// </summary>
		public bool IsLoaded => !this.IsLoading;

		/// <summary>
		/// If the ID card shows.
		/// </summary>
		public bool HasCard => !this.IsLoading && this.Card is not null;

		/// <summary>
		/// If there are requests under Needs you.
		/// </summary>
		public bool HasNeedsYou => this.NeedsYou.Count > 0;

		/// <summary>
		/// If Needs you says that nothing needs the user. It does not when the requests could not be read.
		/// </summary>
		public bool ShowsNeedsYouEmpty => this.NeedsYou.Count == 0 && !this.NeedsYouFailed;

		/// <summary>
		/// If the ID card or the requests could not be read, which a notice with Try again says.
		/// </summary>
		public bool HasLoadError => this.IdCardFailed || this.NeedsYouFailed;

		/// <summary>
		/// If the Contacts row shows the number of contacts.
		/// </summary>
		public bool HasContactsCount => !string.IsNullOrEmpty(this.ContactsCount);

		/// <summary>
		/// The provider's large banner for the light theme.
		/// </summary>
		public string BannerUriLight => ServiceRef.ThemeService.GetImageUri(Constants.Branding.BannerLargeLight);

		/// <summary>
		/// The provider's large banner for the dark theme.
		/// </summary>
		public string BannerUriDark => ServiceRef.ThemeService.GetImageUri(Constants.Branding.BannerLargeDark);

		/// <summary>
		/// The provider's banner for the theme the user chose.
		/// </summary>
		public string BannerUri => Application.Current?.UserAppTheme == AppTheme.Dark ? this.BannerUriDark : this.BannerUriLight;

		#endregion

		#region Life cycle

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			this.isStarted = true;
			MainThread.BeginInvokeOnMainThread(this.UpdateOfflineNotice);
			_ = this.RefreshAsync();
			await this.OnIsConnectedChangedAsync();
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			this.Subscribe();

			// The header, the card and the requests are stored on the phone, so they do not wait for the connection below.
			_ = this.LoadProfileHeaderAsync();
			_ = this.ShowBannerWhenThemeLoadedAsync();
			await this.RefreshAsync();

			try
			{
				if (!await ServiceRef.SettingsService.RestoreBoolState(Constants.Settings.PushNotificationAsked, false))
					await ServiceRef.PermissionService.CheckNotificationPermissionAsync();

				await ServiceRef.SettingsService.SaveState(Constants.Settings.PushNotificationAsked, true);
			}
			catch (Exception Ex)
			{
				// Normal when notifications are not supported or are denied.
				ServiceRef.LogService.LogDebug("Notification permission not asked: " + Ex.Message);
			}

			try
			{
				_ = await ServiceRef.XmppService.WaitForConnectedState(Constants.Timeouts.XmppConnect);
				await ServiceRef.IntentService.ProcessQueuedIntentsAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <inheritdoc/>
		public override Task OnDisappearingAsync()
		{
			this.Unsubscribe();
			return base.OnDisappearingAsync();
		}

		/// <inheritdoc/>
		public override Task OnDisposeAsync()
		{
			this.Unsubscribe();

			if (Application.Current is not null)
				Application.Current.RequestedThemeChanged -= this.Application_RequestedThemeChanged;

			return base.OnDisposeAsync();
		}

		/// <inheritdoc/>
		protected override void OnPropertyChanged(PropertyChangedEventArgs Args)
		{
			base.OnPropertyChanged(Args);

			if (Args.PropertyName == nameof(this.IsConnected))
			{
				this.SendMoneyCommand.NotifyCanExecuteChanged();
				this.RequestMoneyCommand.NotifyCanExecuteChanged();

				if (this.isStarted)
				{
					this.UpdateOfflineNotice();
					_ = this.OnIsConnectedChangedAsync();
				}
			}
		}

		/// <summary>
		/// Starts listening to the services that change what the page shows.
		/// </summary>
		private void Subscribe()
		{
			if (this.isSubscribed)
				return;

			ProfileService.Changed += this.ProfileService_Changed;
			ServiceRef.XmppService.IdentityApplicationChanged += this.XmppService_IdentityApplicationChanged;
			ServiceRef.XmppService.LegalIdentityChanged += this.XmppService_LegalIdentityChanged;
			ServiceRef.TagProfile.OnPropertiesChanged += this.TagProfile_OnPropertiesChanged;
			ServiceRef.TagProfile.Changed += this.TagProfile_Changed;
			ServiceRef.KycService.ApplicationReviewUpdated += this.KycService_ApplicationReviewUpdated;
			this.notificationService.OnNotificationAdded += this.NotificationService_OnNotificationAdded;
			ContactStore.Changed += this.ContactStore_Changed;

			this.isSubscribed = true;
		}

		/// <summary>
		/// Stops listening to the services.
		/// </summary>
		private void Unsubscribe()
		{
			if (!this.isSubscribed)
				return;

			ProfileService.Changed -= this.ProfileService_Changed;
			ServiceRef.XmppService.IdentityApplicationChanged -= this.XmppService_IdentityApplicationChanged;
			ServiceRef.XmppService.LegalIdentityChanged -= this.XmppService_LegalIdentityChanged;
			ServiceRef.TagProfile.OnPropertiesChanged -= this.TagProfile_OnPropertiesChanged;
			ServiceRef.TagProfile.Changed -= this.TagProfile_Changed;
			ServiceRef.KycService.ApplicationReviewUpdated -= this.KycService_ApplicationReviewUpdated;
			this.notificationService.OnNotificationAdded -= this.NotificationService_OnNotificationAdded;
			ContactStore.Changed -= this.ContactStore_Changed;

			this.isSubscribed = false;
		}

		#endregion

		#region Loading

		/// <summary>
		/// Reads the ID card, the requests and the number of contacts, and ends the loading state the first time.
		/// </summary>
		private async Task RefreshAsync()
		{
			await Task.WhenAll(this.LoadIdCardAsync(), this.LoadNotificationsAsync(), this.LoadContactsCountAsync());
			MainThread.BeginInvokeOnMainThread(() => this.IsLoading = false);
		}

		/// <summary>
		/// Works out the ID card and shows it, unless a later one has been asked for meanwhile. When it fails, the card shown
		/// before stays, and the error notice says that something could not be read.
		/// </summary>
		private async Task LoadIdCardAsync()
		{
			int Version = Interlocked.Increment(ref this.idCardVersion);

			try
			{
				IdCard Loaded = await this.idCardService.GetAsync();
				HomeIdCard Shown = HomeIdCard.From(Loaded);

				MainThread.BeginInvokeOnMainThread(() =>
				{
					if (Version != Volatile.Read(ref this.idCardVersion))
						return;

					this.idCard = Loaded;
					this.Card = Shown;
					this.IdCardFailed = false;
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);

				MainThread.BeginInvokeOnMainThread(() =>
				{
					if (Version == Volatile.Read(ref this.idCardVersion))
						this.IdCardFailed = true;
				});
			}
		}

		/// <summary>
		/// Reads the notifications that are not answered, for the count on the bell and the rows under Needs you.
		/// </summary>
		private async Task LoadNotificationsAsync()
		{
			try
			{
				NotificationQuery Query = new()
				{
					States = [NotificationState.New, NotificationState.Delivered, NotificationState.Read]
				};

				IReadOnlyList<NotificationRecord> Records = await this.notificationService.GetAsync(Query, CancellationToken.None);
				int Unread = Records.Count(Record => Record.State is NotificationState.New or NotificationState.Delivered);
				List<NeedsYouItem> Newest = [];
				int Waiting = 0;

				// The records come newest first.
				foreach (NotificationRecord Record in Records)
				{
					NeedsYouKind Kind = NeedsYouClassifier.Classify(Record.Action, Record.Channel, Record.ExtrasJson);
					if (Kind == NeedsYouKind.None)
						continue;

					Waiting++;
					if (Newest.Count < maxNeedsYou)
						Newest.Add(NeedsYouItem.From(Record, Kind));
				}

				MainThread.BeginInvokeOnMainThread(() =>
				{
					this.UnreadNotificationCount = Unread;
					this.ShowNeedsYou(Newest, Waiting);
					this.NeedsYouFailed = false;
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				MainThread.BeginInvokeOnMainThread(() => this.NeedsYouFailed = true);
			}
		}

		/// <summary>
		/// Shows the rows under Needs you and their count. Runs on the main thread.
		/// </summary>
		/// <param name="Items">The newest requests.</param>
		/// <param name="Count">The number of requests in all.</param>
		private void ShowNeedsYou(IReadOnlyList<NeedsYouItem> Items, int Count)
		{
			this.NeedsYou.Clear();

			foreach (NeedsYouItem Item in Items)
				this.NeedsYou.Add(Item);

			this.NeedsYouCount = Count > 0 ? Count.ToString(CultureInfo.CurrentCulture) : null;
			this.OnPropertyChanged(nameof(this.HasNeedsYou));
			this.OnPropertyChanged(nameof(this.ShowsNeedsYouEmpty));
		}

		/// <summary>
		/// Counts the user's contacts, as the contacts list shows them, without the blocked ones.
		/// </summary>
		private async Task LoadContactsCountAsync()
		{
			try
			{
				IReadOnlyList<Services.Contacts.Contact> Stored = await ContactStore.GetAllAsync();
				int Count = Stored.Count(Item => !Item.IsBlocked);

				MainThread.BeginInvokeOnMainThread(() =>
					this.ContactsCount = Count > 0 ? Count.ToString(CultureInfo.CurrentCulture) : null);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Reads the user's card, for the picture that opens Profile and the greeting.
		/// </summary>
		private async Task LoadProfileHeaderAsync()
		{
			try
			{
				MyProfile Profile = await ProfileService.GetAsync();
				string? LegalFirstName = ServiceRef.TagProfile.LegalIdentity?[Constants.XmppProperties.FirstName];
				string? CardName = string.IsNullOrWhiteSpace(Profile.Name) ? null : Profile.Name;
				string? PhotoPath = Profile.Photo is null ? null : await PhotoCache.StoreAsync(Profile.Photo);

				MainThread.BeginInvokeOnMainThread(() =>
				{
					this.ProfileName = CardName ?? LegalFirstName;
					this.Greeting = GreetingFor(FirstWord(CardName) ?? FirstWord(LegalFirstName));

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
			}
		}

		/// <summary>
		/// Shows the provider banner once branding has loaded, without delaying the rest of the page.
		/// </summary>
		private async Task ShowBannerWhenThemeLoadedAsync()
		{
			try
			{
				await ServiceRef.ThemeService.ThemeLoaded.Task;

				MainThread.BeginInvokeOnMainThread(() =>
				{
					this.ThemeLoaded = true;
					this.OnPropertyChanged(nameof(this.BannerUri));
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Gets the greeting for a first name.
		/// </summary>
		/// <param name="FirstName">The user's first name, or null if it is not known.</param>
		/// <returns>The greeting.</returns>
		private static string GreetingFor(string? FirstName)
		{
			return FirstName is null
				? ServiceRef.Localizer[nameof(AppResources.HomeGreetingNoName)]
				: ServiceRef.Localizer[nameof(AppResources.HomeGreeting), FirstName];
		}

		/// <summary>
		/// Gets the first word of a name.
		/// </summary>
		/// <param name="Name">The name.</param>
		/// <returns>The first word, or null if the name is empty.</returns>
		private static string? FirstWord(string? Name)
		{
			if (string.IsNullOrWhiteSpace(Name))
				return null;

			string[] Words = Name.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);
			return Words.Length > 0 ? Words[0] : null;
		}

		#endregion

		#region Connection

		/// <summary>
		/// Shows the notice that money needs a connection when the app is still offline after a moment, the same moment the
		/// connection bar waits, and hides it at once when the app connects. Runs on the main thread.
		/// </summary>
		private void UpdateOfflineNotice()
		{
			int Version = ++this.offlineVersion;

			if (this.IsConnected)
			{
				this.ShowsOffline = false;
				return;
			}

			_ = this.ShowOfflineNoticeAfterGraceAsync(Version);
		}

		/// <summary>
		/// Shows the offline notice after <see cref="MainConnectionStatus.GraceDelay"/>, unless the connection changed
		/// meanwhile.
		/// </summary>
		/// <param name="Version">The change this is for.</param>
		private async Task ShowOfflineNoticeAfterGraceAsync(int Version)
		{
			try
			{
				await Task.Delay(MainConnectionStatus.GraceDelay);

				MainThread.BeginInvokeOnMainThread(() =>
				{
					if (Version == this.offlineVersion && !this.IsConnected)
						this.ShowsOffline = true;
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Fetches the user's identity again when the app connects and the stored one is old.
		/// </summary>
		private async Task OnIsConnectedChangedAsync()
		{
			try
			{
				if (this.IsConnected && ServiceRef.TagProfile.LegalIdentityNeedsRefreshing())
				{
					LegalIdentity RefreshedIdentity = await ServiceRef.XmppService.GetLegalIdentity(ServiceRef.TagProfile.LegalIdentity?.Id);
					await MainThread.InvokeOnMainThreadAsync(async () => await ServiceRef.TagProfile.SetLegalIdentity(RefreshedIdentity, false));
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		#endregion

		#region Events

		private void Application_RequestedThemeChanged(object? Sender, AppThemeChangedEventArgs Args)
		{
			this.OnPropertyChanged(nameof(this.BannerUri));
		}

		private void ProfileService_Changed(object? Sender, EventArgs Args)
		{
			_ = this.LoadProfileHeaderAsync();
		}

		private void TagProfile_OnPropertiesChanged(object? Sender, EventArgs Args)
		{
			_ = this.LoadIdCardAsync();
		}

		private void TagProfile_Changed(object? Sender, PropertyChangedEventArgs Args)
		{
			if (string.IsNullOrEmpty(Args.PropertyName) ||
				Args.PropertyName == nameof(ITagProfile.IdentityApplication) ||
				Args.PropertyName == nameof(ITagProfile.LegalIdentity) ||
				Args.PropertyName == nameof(ITagProfile.NrReviews))
			{
				_ = this.LoadIdCardAsync();
			}
		}

		private Task XmppService_IdentityApplicationChanged(object? Sender, LegalIdentityEventArgs Args)
		{
			return this.LoadIdCardAsync();
		}

		private async Task XmppService_LegalIdentityChanged(object? Sender, LegalIdentityEventArgs Args)
		{
			await this.LoadIdCardAsync();
			await this.LoadProfileHeaderAsync();
		}

		private void KycService_ApplicationReviewUpdated(object? Sender, ApplicationReviewEventArgs Args)
		{
			_ = this.LoadIdCardAsync();
		}

		private Task NotificationService_OnNotificationAdded(object? Sender, NotificationRecordEventArgs Args)
		{
			return this.LoadNotificationsAsync();
		}

		private void ContactStore_Changed(object? Sender, EventArgs Args)
		{
			_ = this.LoadContactsCountAsync();
		}

		#endregion

		#region ID card

		/// <summary>
		/// Does what the ID card's application button says: starts, continues, fixes or renews an application, shows the
		/// application's status, or starts over with a new ID.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task IdCardActionAsync()
		{
			try
			{
				IdCard? Current = this.idCard;
				if (Current is null)
					return;

				if (Current.NeedsOnboarding)
				{
					await ServiceRef.NavigationService.GoToAsync(nameof(OnboardingPage), new OnboardingNavigationArgs() { Scenario = OnboardingScenario.FullSetup });
					return;
				}

				switch (Current.State)
				{
					case IdCardState.Checking:
					case IdCardState.WaitingForPeople:
					case IdCardState.Finishing:
					case IdCardState.NeedsChanges:
					case IdCardState.NotApproved:
						// The status page lists the reviewer's reasons, and opens the form to fix them or the list to apply again.
						// A state that comes from the ID itself, not from an application, opens the list, since the stored
						// application can be an older one.
						await OpenApplicationStatusAsync(Current.ApplicationStage == IdCardApplicationStage.None ? null : Current.Reference);
						break;

					case IdCardState.Expired when Current.FullName is null:
					case IdCardState.Blocked:
					case IdCardState.Replaced:
						// The ID in use can't be used any more, so the user signs up again for a new one, as after reporting it.
						// The basic ID from sign up is renewed the same way.
						await ServiceRef.NavigationService.GoToAsync(nameof(OnboardingPage), new OnboardingNavigationArgs() { Scenario = OnboardingScenario.ReverifyIdentity });
						break;

					case IdCardState.ExpiresSoon:
					case IdCardState.Expired:
						// A renewal that is already sent opens its status. Otherwise the user picks or resumes an application.
						if (Current.ApplicationStage is IdCardApplicationStage.Checking or IdCardApplicationStage.Finishing or IdCardApplicationStage.NeedsChanges)
							await OpenApplicationStatusAsync(Current.Reference);
						else
							await ServiceRef.NavigationService.GoToAsync(nameof(ApplicationsPage));
						break;

					default:
						await ServiceRef.NavigationService.GoToAsync(nameof(ApplicationsPage));
						break;
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Shows the user's ID, after they have confirmed who they are.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ShowIdAsync()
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
		/// Reads the ID card and the requests again, after they could not be read.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private Task RetryAsync()
		{
			return this.RefreshAsync();
		}

		/// <summary>
		/// Opens the status of an application, or the list of applications when there is none.
		/// </summary>
		/// <param name="Reference">The application, if any.</param>
		private static async Task OpenApplicationStatusAsync(KycReference? Reference)
		{
			if (Reference is not null)
				await ServiceRef.NavigationService.GoToAsync(nameof(KycApplicationStatusPage), new KycProcessNavigationArgs(Reference));
			else
				await ServiceRef.NavigationService.GoToAsync(nameof(ApplicationsPage));
		}

		#endregion

		#region Needs you

		/// <summary>
		/// Opens what a request under Needs you is about, and marks it as answered there.
		/// </summary>
		/// <param name="Item">The request.</param>
		[RelayCommand]
		private async Task OpenNeedsYouAsync(NeedsYouItem? Item)
		{
			if (Item is null)
				return;

			try
			{
				await this.notificationService.ConsumeAsync(Item.Id, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Opens all notifications.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenNotificationsAsync()
		{
			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(NotificationsPage));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		#endregion

		#region Shortcuts

		/// <summary>
		/// Sends money to someone, with the wallet's own flow, which ends on the receipt.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false, CanExecute = nameof(IsConnected))]
		private Task SendMoneyAsync()
		{
			return ServiceRef.NeuroWalletOrchestratorService.SendMoneyAsync();
		}

		/// <summary>
		/// Asks someone for money, with a code they scan.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false, CanExecute = nameof(IsConnected))]
		private async Task RequestMoneyAsync()
		{
			try
			{
				Balance Balance = ServiceRef.XmppService.CurrentEDalerBalance ?? await ServiceRef.XmppService.GetEDalerBalance();
				await ServiceRef.NavigationService.GoToAsync(nameof(RequestPaymentPage), new EDalerBalanceNavigationArgs(Balance), BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Starts a new contract from a template.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task NewContractAsync()
		{
			try
			{
				MyContractsNavigationArgs Args = new(ContractsListMode.ContractTemplates);
				await ServiceRef.NavigationService.GoToAsync(nameof(MyContractsPage), Args, BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Opens the contacts, where Add is at the top, to add a contact.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task AddContactAsync()
		{
			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(MyContactsPage), BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		#endregion

		#region More in the app

		/// <summary>
		/// Opens the contacts.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenContactsAsync()
		{
			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(MyContactsPage), BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Opens the user's tokens.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenTokensAsync()
		{
			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(MyTokensPage), BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Opens the user's things. Smart things is a preview, so without beta features it says how to try it instead.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenThingsAsync()
		{
			try
			{
				if (ServiceRef.TagProfile.HasBetaFeatures)
					await ServiceRef.NavigationService.GoToAsync(nameof(MyThingsPage));
				else
					await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.HomeSmartThingsPreviewInfo)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Opens Profile and settings, from the user's picture.
		/// </summary>
		[RelayCommand]
		private static async Task ShowSettingsAsync()
		{
			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(SettingsPage));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		#endregion
	}
}
