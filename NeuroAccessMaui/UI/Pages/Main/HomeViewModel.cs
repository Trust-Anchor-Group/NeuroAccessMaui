using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDaler;
using Microsoft.Extensions.DependencyInjection;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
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
using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model;
using NeuroAccessMaui.UI.Pages.Identity;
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
	/// Home: the user's picture, the cog and notifications, the ID card, the requests that need the user, four shortcuts, the rest of the
	/// app, and the banner of the provider of the user's ID. The ID card always shows the ID the user has now. The latest
	/// application for a Personal ID is one row at the bottom of the card.
	/// </summary>
	public partial class HomeViewModel : QrXmppViewModel
	{
		/// <summary>
		/// The most notifications shown under Needs you. Notifications lists them all. The row for an application that needs
		/// changes comes in addition, above them.
		/// </summary>
		private const int maxNeedsYou = 3;

		/// <summary>
		/// How long the count of contracts that need the user waits for more changes before it counts again, so a sync that
		/// changes many contracts counts once.
		/// </summary>
		private static readonly TimeSpan contractsCountDelay = TimeSpan.FromMilliseconds(300);

		private readonly INotificationServiceV2 notificationService;
		private readonly IIdCardService idCardService;

		/// <summary>
		/// Reads what Home shows about the latest application for a Personal ID.
		/// </summary>
		private readonly HomeApplicationReader applicationReader = new();

		/// <summary>
		/// The ID card last worked out, which decides where the card's buttons and the row for the application lead.
		/// </summary>
		private IdCard? idCard;

		/// <summary>
		/// The newest notifications that need the user, at most <see cref="maxNeedsYou"/>. Only used on the main thread.
		/// </summary>
		private IReadOnlyList<NeedsYouItem> notificationsNeedingYou = [];

		/// <summary>
		/// The number of notifications that need the user. Only used on the main thread.
		/// </summary>
		private int notificationsNeedingYouCount;

		/// <summary>
		/// The row under Needs you for an application that needs changes, or null. Only used on the main thread.
		/// </summary>
		private NeedsYouItem? applicationNeedingYou;

		/// <summary>
		/// Counts the times the ID card is worked out, so only the latest result is shown.
		/// </summary>
		private int idCardVersion;

		/// <summary>
		/// Counts the changes to stored contracts and requests to see a contract, so only the latest change in a burst counts
		/// the contracts again.
		/// </summary>
		private int contractsCountVersion;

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

			// Until the user's card is read, the picture's initials come from the first given name in the user's ID.
			string LegalFirstName = PersonName.FirstGiven(ServiceRef.TagProfile.LegalIdentity?[Constants.XmppProperties.FirstName]);
			this.ProfileName = LegalFirstName.Length > 0 ? LegalFirstName : null;

			if (Application.Current is not null)
				Application.Current.RequestedThemeChanged += this.Application_RequestedThemeChanged;
		}

		#region Header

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
		[NotifyPropertyChangedFor(nameof(ShowsNeedsYou))]
		private bool isLoading = true;

		/// <summary>
		/// What the ID card shows, or null before it has been worked out.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasCard))]
		private HomeIdCard? card;

		/// <summary>
		/// The latest application for a Personal ID, whose state the row for applications at the bottom of the ID card shows,
		/// or null when none is under way.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasApplicationRow))]
		[NotifyPropertyChangedFor(nameof(ApplicationsRowStateKey))]
		[NotifyPropertyChangedFor(nameof(ApplicationsRowDescription))]
		private HomeApplicationRow? applicationRow;

		/// <summary>
		/// The number of notifications that need the user, next to the Needs you heading, or null when there are none. It is
		/// the number See all leads to, so the row for an application that needs changes, which is no notification, is not
		/// counted.
		/// </summary>
		[ObservableProperty]
		private string? needsYouCount;

		/// <summary>
		/// The number of contracts and requests to see a contract that need the user, on the Contracts row: what the contracts
		/// list shows under "Needs you".
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasContractsNeedYou))]
		[NotifyPropertyChangedFor(nameof(ContractsNeedYouText))]
		[NotifyPropertyChangedFor(nameof(ContractsNeedYouDescription))]
		private int contractsNeedYouCount;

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
		/// The rows under Needs you: the application when it needs changes, then the newest notifications that need the user,
		/// at most three.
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
		/// If the row for applications at the bottom of the ID card shows the state of the latest application.
		/// </summary>
		public bool HasApplicationRow => this.ApplicationRow is not null;

		/// <summary>
		/// The key of the latest application's state, which keys the automation id of the row for applications, or the key of
		/// no application.
		/// </summary>
		public string ApplicationsRowStateKey => this.ApplicationRow?.StateKey ?? IdApplicationRowMapper.KeyOf(IdApplicationRowState.None);

		/// <summary>
		/// What screen readers say for the row for applications: its name, and the state of the latest sent application, if
		/// one is under way.
		/// </summary>
		public string ApplicationsRowDescription
		{
			get
			{
				string Name = ServiceRef.Localizer[nameof(AppResources.IdApplications)];
				return this.ApplicationRow is null ? Name : string.Join(", ", Name, this.ApplicationRow.StatusText);
			}
		}

		/// <summary>
		/// If the Needs you section shows. It is hidden while nothing needs the user, rather than saying so.
		/// </summary>
		public bool ShowsNeedsYou => !this.IsLoading && this.NeedsYou.Count > 0;

		/// <summary>
		/// If the ID card or the requests could not be read, which a notice with Try again says.
		/// </summary>
		public bool HasLoadError => this.IdCardFailed || this.NeedsYouFailed;

		/// <summary>
		/// If the Contracts row shows how many contracts need the user.
		/// </summary>
		public bool HasContractsNeedYou => this.ContractsNeedYouCount > 0;

		/// <summary>
		/// The number on the Contracts row, written as the contracts list writes it, such as "3" or "99+", or null while
		/// nothing needs the user.
		/// </summary>
		public string? ContractsNeedYouText =>
			ContractListRules.CountText(this.ContractsNeedYouCount, false, CultureInfo.CurrentCulture);

		/// <summary>
		/// What screen readers say for the number on the Contracts row, such as "2 need you", or null while nothing needs the
		/// user.
		/// </summary>
		public string? ContractsNeedYouDescription => this.ContractsNeedYouCount > 0
			? ServiceRef.Localizer[nameof(AppResources.HomeContractsNeedYou), this.ContractsNeedYouCount].Value
			: null;

		/// <summary>
		/// The provider's large banner for the light theme.
		/// </summary>
		public string BannerUriLight => ServiceRef.ThemeService.GetImageUri(Constants.Branding.BannerLargeLight);

		/// <summary>
		/// The provider's large banner for the dark theme.
		/// </summary>
		public string BannerUriDark => ServiceRef.ThemeService.GetImageUri(Constants.Branding.BannerLargeDark);

		/// <summary>
		/// The provider's banner for the theme the app shows now, which is the phone's when the user follows it.
		/// </summary>
		public string BannerUri => Application.Current?.RequestedTheme == AppTheme.Dark ? this.BannerUriDark : this.BannerUriLight;

		/// <summary>
		/// The domain of the provider of the user's ID, which screen readers say for the banner.
		/// </summary>
		public string ProviderDomain => ServiceRef.TagProfile.Domain ?? string.Empty;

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
			ServiceRef.ContractStore.ContractChanged += this.ContractStore_ContractChanged;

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
			ServiceRef.ContractStore.ContractChanged -= this.ContractStore_ContractChanged;

			this.isSubscribed = false;
		}

		#endregion

		#region Loading

		/// <summary>
		/// Reads the ID card, the requests and the number of contracts that need the user, and ends the loading state the first
		/// time.
		/// </summary>
		private async Task RefreshAsync()
		{
			await Task.WhenAll(this.LoadIdCardAsync(), this.LoadNotificationsAsync(), this.LoadContractsCountAsync());
			MainThread.BeginInvokeOnMainThread(() => this.IsLoading = false);
		}

		/// <summary>
		/// Works out the ID card, and the row for the latest application, if any, and shows them, unless a later one has been
		/// asked for meanwhile. When it fails, the card shown before stays, and the error notice says that something could
		/// not be read.
		/// </summary>
		private async Task LoadIdCardAsync()
		{
			int Version = Interlocked.Increment(ref this.idCardVersion);

			try
			{
				IdCard Loaded = await this.idCardService.GetAsync();
				HomeApplicationView ApplicationView = await this.ReadApplicationAsync(Loaded);
				HomeIdCard Shown = HomeIdCard.From(Loaded, ApplicationView.Row is not null);

				MainThread.BeginInvokeOnMainThread(() =>
				{
					if (Version != Volatile.Read(ref this.idCardVersion))
						return;

					this.idCard = Loaded;
					this.Card = Shown;
					this.ApplicationRow = ApplicationView.Row;
					this.IdCardFailed = false;

					// The ID card is read again on many changes, so the rows are only built again when the application's row
					// changed, to keep them from flickering.
					if (!SameRow(this.applicationNeedingYou, ApplicationView.NeedsYou))
					{
						this.applicationNeedingYou = ApplicationView.NeedsYou;
						this.ShowNeedsYou();
					}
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
					// A request the user removed from Notifications is not listed here either.
					if (Record.DismissedAt is not null)
						continue;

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
					this.notificationsNeedingYou = Newest;
					this.notificationsNeedingYouCount = Waiting;
					this.ShowNeedsYou();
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
		/// Shows the rows under Needs you and their count: the application first when it needs changes, then the newest
		/// notifications, at most <see cref="maxNeedsYou"/> of them. The count is that of the notifications, which See all
		/// lists. Runs on the main thread.
		/// </summary>
		private void ShowNeedsYou()
		{
			this.NeedsYou.Clear();

			if (this.applicationNeedingYou is not null)
				this.NeedsYou.Add(this.applicationNeedingYou);

			foreach (NeedsYouItem Item in this.notificationsNeedingYou.Take(maxNeedsYou))
				this.NeedsYou.Add(Item);

			int Count = this.notificationsNeedingYouCount;
			this.NeedsYouCount = Count > 0 ? Count.ToString(CultureInfo.CurrentCulture) : null;
			this.OnPropertyChanged(nameof(this.ShowsNeedsYou));
		}

		/// <summary>
		/// Checks if two rows for the application under Needs you show the same: both are missing, or they say the same.
		/// </summary>
		/// <param name="Shown">The row shown now, if any.</param>
		/// <param name="Read">The row just read, if any.</param>
		/// <returns>If the rows show the same.</returns>
		private static bool SameRow(NeedsYouItem? Shown, NeedsYouItem? Read)
		{
			if (Shown is null || Read is null)
				return Shown is null && Read is null;

			return Shown.Kind == Read.Kind &&
				string.Equals(Shown.Id, Read.Id, StringComparison.Ordinal) &&
				string.Equals(Shown.Title, Read.Title, StringComparison.Ordinal) &&
				string.Equals(Shown.Subtitle, Read.Subtitle, StringComparison.Ordinal) &&
				string.Equals(Shown.TimeText, Read.TimeText, StringComparison.Ordinal);
		}

		/// <summary>
		/// Reads what Home shows about the latest application. When that can't be read, Home shows the ID card, as without an
		/// application.
		/// </summary>
		/// <param name="Loaded">The ID card, as just worked out.</param>
		/// <returns>What Home shows about the application.</returns>
		private async Task<HomeApplicationView> ReadApplicationAsync(IdCard Loaded)
		{
			try
			{
				return await this.applicationReader.ReadAsync(Loaded);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return HomeApplicationView.None;
			}
		}

		/// <summary>
		/// Counts the contracts and requests to see a contract that need the user, as the contracts list's "Needs you" does.
		/// </summary>
		private async Task LoadContractsCountAsync()
		{
			try
			{
				int Count = await ContractsNeedingYou.CountAsync();
				MainThread.BeginInvokeOnMainThread(() => this.ContractsNeedYouCount = Count);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Counts the contracts that need the user again, unless another change comes in during the wait.
		/// </summary>
		/// <param name="Version">The change this count is for.</param>
		private async Task LoadContractsCountAfterDelayAsync(int Version)
		{
			await Task.Delay(contractsCountDelay);

			if (Version == Volatile.Read(ref this.contractsCountVersion))
				await this.LoadContractsCountAsync();
		}

		/// <summary>
		/// Reads the user's card, for the picture that opens Profile.
		/// </summary>
		private async Task LoadProfileHeaderAsync()
		{
			try
			{
				MyProfile Profile = await ProfileService.GetAsync();
				LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
				string? LegalFirstName = PersonName.FirstGiven(Identity?[Constants.XmppProperties.FirstName]);
				if (LegalFirstName.Length == 0)
					LegalFirstName = null;

				// A name on the card that is the whole name in the ID gives way to the ID's first given name, with capitals
				// where names have them. A name the user wrote themselves is used as they wrote it.
				string? CardName = string.IsNullOrWhiteSpace(Profile.Name) || (LegalFirstName is not null &&
					PersonName.IsWholeName(Profile.Name, Identity?[Constants.XmppProperties.FirstName],
					Identity?[Constants.XmppProperties.MiddleNames], Identity?[Constants.XmppProperties.LastNames])) ? null : Profile.Name;
				string? PhotoPath = Profile.Photo is null ? null : await PhotoCache.StoreAsync(Profile.Photo);

				MainThread.BeginInvokeOnMainThread(() =>
				{
					this.ProfileName = CardName ?? LegalFirstName;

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
			// A request to see a contract counts on the Contracts row too.
			if (string.Equals(Args.Record.Channel, Constants.PushChannels.Petitions, StringComparison.Ordinal))
				_ = this.LoadContractsCountAfterDelayAsync(Interlocked.Increment(ref this.contractsCountVersion));

			return this.LoadNotificationsAsync();
		}

		private Task ContractStore_ContractChanged(object? Sender, Services.Contracts.ContractChangedEventArgs Args)
		{
			_ = this.LoadContractsCountAfterDelayAsync(Interlocked.Increment(ref this.contractsCountVersion));
			return Task.CompletedTask;
		}

		#endregion

		#region ID card

		/// <summary>
		/// Does what the ID card's button says.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task IdCardActionAsync()
		{
			try
			{
				IdCard? Current = this.idCard;
				HomeIdCard? Shown = this.Card;
				if (Current is null || Shown is null)
					return;

				await RunCardActionAsync(Current, Shown.Action);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertHomeOpenIdFailedTitle)]);
			}
		}

		/// <summary>
		/// Does an action of the ID card: gets a Personal ID or renews it, confirms the phone number and email address again
		/// for a new basic ID, or opens the ID in use while it waits for approval or after it was not approved. Getting or
		/// renewing a Personal ID carries on with an application that is not sent. Before the user has finished signing up,
		/// every action leads there.
		/// </summary>
		/// <param name="Current">The ID card.</param>
		/// <param name="Action">The action.</param>
		private static async Task RunCardActionAsync(IdCard Current, IdCardAction Action)
		{
			if (Current.NeedsOnboarding)
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(OnboardingPage), new OnboardingNavigationArgs() { Scenario = OnboardingScenario.FullSetup });
				return;
			}

			switch (Action)
			{
				case IdCardAction.ConfirmPhoneAndEmail:
					// The ID in use can't be used, or there is none, so the user confirms the phone number and email address again
					// for a new basic ID, as after reporting it. A basic ID that expires soon is renewed the same way.
					await ServiceRef.NavigationService.GoToAsync(nameof(OnboardingPage), new OnboardingNavigationArgs() { Scenario = OnboardingScenario.ReverifyIdentity });
					break;

				case IdCardAction.SeeStatus:
				case IdCardAction.ApplyAgain:
					// The status page says where the ID in use is, or why it was not approved, and offers to apply again. A state
					// whose application is not known opens the list of applications.
					await OpenApplicationStatusAsync(Current.ApplicationStage == IdCardApplicationStage.None ? null : Current.Reference);
					break;

				case IdCardAction.Renew:
					// A renewal that is already sent opens its status. Otherwise the user carries on with one that is not sent, or
					// picks an application.
					if (Current.ApplicationStage is IdCardApplicationStage.Checking or IdCardApplicationStage.Finishing or IdCardApplicationStage.NeedsChanges)
						await OpenApplicationStatusAsync(Current.Reference);
					else
						await ContinueOrPickApplicationAsync(Current);
					break;

				case IdCardAction.GetPersonalId:
					await ContinueOrPickApplicationAsync(Current);
					break;

				default:
					await ServiceRef.NavigationService.GoToAsync(nameof(ApplicationsPage));
					break;
			}
		}

		/// <summary>
		/// Opens the list of the user's ID applications, from the row at the bottom of the ID card. The latest application is
		/// at the top of the list. When the row showed one that was not approved, that is remembered, so the row stops saying
		/// so.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenApplicationsAsync()
		{
			try
			{
				HomeApplicationRow? Row = this.ApplicationRow;
				if (Row is not null)
					await this.applicationReader.MarkOpenedAsync(Row);

				await ServiceRef.NavigationService.GoToAsync(nameof(ApplicationsPage));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertHomeOpenApplicationFailedTitle)]);
			}
		}

		/// <summary>
		/// Opens the status of the latest application, from the row under Needs you, or the list of applications when its
		/// application is not known.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenApplicationAsync()
		{
			try
			{
				IdCard? Current = this.idCard;
				if (Current is null)
					return;

				await OpenApplicationStatusAsync(Current.ApplicationStage == IdCardApplicationStage.None ? null : Current.Reference);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertHomeOpenApplicationFailedTitle)]);
			}
		}

		/// <summary>
		/// Shows the user's ID on Show my ID when the ID card is tapped, once the user has confirmed who they are, as the card is
		/// the ID. Your ID, where the user looks after it, is one tap further, under See all details. When there is no ID to
		/// show, the tap does what the state calls for, as the card's button does, or else opens the list of applications.
		/// Before the user has finished signing up, the tap leads there.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenIdCardAsync()
		{
			try
			{
				IdCard? Current = this.idCard;
				HomeIdCard? Shown = this.Card;
				if (Current is null || Shown is null)
					return;

				if (Shown.CanShowId)
					await OwnIdActions.ShowMyIdAsync();
				else if (Shown.TapAction != IdCardAction.None || Current.NeedsOnboarding)
					await RunCardActionAsync(Current, Shown.TapAction);
				else
					await ServiceRef.NavigationService.GoToAsync(nameof(ApplicationsPage));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertHomeOpenIdFailedTitle)]);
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

		/// <summary>
		/// Carries on with the latest application when it is not sent, in its form where the user left it, as the list of
		/// applications does. Home shows no state for such an application, so the card's button leads back to it. Otherwise
		/// opens the list of applications, where the user picks one.
		/// </summary>
		/// <param name="Current">The ID card.</param>
		private static async Task ContinueOrPickApplicationAsync(IdCard Current)
		{
			if (Current.ApplicationStage == IdCardApplicationStage.Draft && Current.Reference is not null)
				await ApplicationsViewModel.ContinueFormAsync(Current.Reference);
			else
				await ServiceRef.NavigationService.GoToAsync(nameof(ApplicationsPage));
		}

		#endregion

		#region Needs you

		/// <summary>
		/// Opens what a request under Needs you is about. It stays under Needs you until it is answered. The row for an
		/// application that needs changes opens the application.
		/// </summary>
		/// <param name="Item">The request.</param>
		[RelayCommand]
		private async Task OpenNeedsYouAsync(NeedsYouItem? Item)
		{
			if (Item is null)
				return;

			if (Item.Kind == NeedsYouKind.IdApplication)
			{
				await this.OpenApplicationAsync();
				return;
			}

			try
			{
				await this.notificationService.OpenAsync(Item.Id, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertHomeOpenRequestFailedTitle)]);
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
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertHomeRequestMoneyFailedTitle)]);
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
		/// Shows the Contacts tab, where Add is at the top, to add a contact. Should Home show outside the main page, it opens
		/// the contacts as a page instead.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task AddContactAsync()
		{
			try
			{
				if (ServiceRef.NavigationService.CurrentPage?.BindingContext is MainViewModel Tabs &&
					Tabs.SelectTab(MainTabKeys.Contacts))
				{
					return;
				}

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
		/// Opens the user's contracts as a page, with those that need the user first, and New contract at the top. Back
		/// returns to Home.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenContractsAsync()
		{
			try
			{
				MyContractsNavigationArgs Args = new(ContractsListMode.Contracts);
				await ServiceRef.NavigationService.GoToAsync(nameof(MyContractsPage), Args, BackMethod.Pop);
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
