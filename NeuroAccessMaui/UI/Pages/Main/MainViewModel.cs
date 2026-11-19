using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Chat;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.UI.QR;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Controls.Tabs;
using NeuroAccessMaui.UI.Pages.Contracts.MyContracts;
using Waher.Networking.XMPP;

namespace NeuroAccessMaui.UI.Pages.Main
{
	/// <summary>
	/// The tab bar and the connection bar of the main page: the tabs, which one is shown, the counts on Contracts and Chats,
	/// and what the connection bar says.
	/// </summary>
	public partial class MainViewModel : BaseViewModel
	{
		/// <summary>
		/// How long the count of contracts waiting for the user waits for more changes before it counts again, so a sync
		/// that changes many contracts counts once.
		/// </summary>
		private static readonly TimeSpan contractsCountDelay = TimeSpan.FromMilliseconds(300);

		private readonly ObservableCollection<TabDefinition> tabs;
		private readonly TabDefinition contractsTab;
		private readonly TabDefinition chatsTab;
		private readonly string countFormat;
		private readonly string needsYouFormat;
		private readonly string selectedFormat;
		private readonly MainConnectionStatus connection = new();
		private Window? window;
		private INotificationServiceV2? notificationService;
		private bool isSubscribed;

		/// <summary>
		/// If the app is in the background. The app closes the connection there on purpose, so the bar neither changes nor
		/// speaks until the app returns. Only used on the main thread.
		/// </summary>
		private bool isInBackground;

		/// <summary>
		/// If a problem waits <see cref="MainConnectionStatus.GraceDelay"/> before the hidden bar shows it. Only used on the
		/// main thread.
		/// </summary>
		private bool isConnectionGracePending;

		/// <summary>
		/// Counts changes to the connection, so a wait for a problem is dropped when the bar changed meanwhile. Only used on
		/// the main thread.
		/// </summary>
		private int connectionVersion;

		/// <summary>
		/// Counts changes to stored contracts, so only the latest change in a burst counts the contracts again.
		/// </summary>
		private int contractsCountVersion;

		/// <summary>
		/// Initializes a new instance of the <see cref="MainViewModel"/> class.
		/// </summary>
		public MainViewModel()
		{
			this.countFormat = ServiceRef.Localizer[nameof(AppResources.MainTabWithCount)];
			this.needsYouFormat = ServiceRef.Localizer[nameof(AppResources.MainTabNeedsYou)];
			this.selectedFormat = ServiceRef.Localizer[nameof(AppResources.MainTabSelected)];

			this.tabs = new ObservableCollection<TabDefinition>(MainTabKeys.Order.Select(this.CreateTab));
			this.contractsTab = this.tabs.First(Tab => Tab.Key == MainTabKeys.Contracts);
			this.chatsTab = this.tabs.First(Tab => Tab.Key == MainTabKeys.Chats);

			foreach (TabDefinition Tab in this.tabs)
			{
				this.UpdateSpokenName(Tab);
				Tab.PropertyChanged += this.Tab_PropertyChanged;
			}

			this.Tabs = new ReadOnlyObservableCollection<TabDefinition>(this.tabs);
			this.SelectedTabIndex = 0;

			ConversationStore.Changed += this.ConversationStore_Changed;
			_ = this.UpdateUnreadBadgeAsync();
		}

		/// <summary>
		/// Gets the collection of tabs displayed in the navigation host, in the order of <see cref="MainTabKeys.Order"/>.
		/// </summary>
		public ReadOnlyObservableCollection<TabDefinition> Tabs { get; }

		/// <summary>
		/// Gets or sets the selected tab index.
		/// </summary>
		[ObservableProperty]
		private int selectedTabIndex;

		/// <summary>
		/// What the connection bar above the tabs shows. It is hidden while the app is connected.
		/// </summary>
		[ObservableProperty]
		private ConnectionBarState connectionState = ConnectionBarState.Connected;

		/// <summary>
		/// The connection bar's message.
		/// </summary>
		[ObservableProperty]
		private string connectionText = string.Empty;

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			if (!this.isSubscribed)
			{
				ServiceRef.XmppService.ConnectionStateChanged += this.XmppService_ConnectionStateChanged;
				ServiceRef.NetworkService.ConnectivityChanged += this.NetworkService_ConnectivityChanged;
				ServiceRef.ContractStore.ContractChanged += this.ContractStore_ContractChanged;

				// Requests to see a contract are listed under "Needs you" too, so a new one counts again.
				this.notificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
				this.notificationService.OnNotificationAdded += this.NotificationService_OnNotificationAdded;

				// The app closes its connection when its window stops, and opens it again when the window resumes.
				this.window = Application.Current?.Windows.FirstOrDefault();
				if (this.window is not null)
				{
					this.window.Stopped += this.Window_Stopped;
					this.window.Resumed += this.Window_Resumed;
				}

				this.isSubscribed = true;
			}

			MainThread.BeginInvokeOnMainThread(this.RefreshConnectionState);
			_ = this.UpdateContractsBadgeAsync();
		}

		/// <inheritdoc/>
		public override Task OnDisposeAsync()
		{
			ConversationStore.Changed -= this.ConversationStore_Changed;

			if (this.isSubscribed)
			{
				ServiceRef.XmppService.ConnectionStateChanged -= this.XmppService_ConnectionStateChanged;
				ServiceRef.NetworkService.ConnectivityChanged -= this.NetworkService_ConnectivityChanged;
				ServiceRef.ContractStore.ContractChanged -= this.ContractStore_ContractChanged;

				if (this.notificationService is not null)
				{
					this.notificationService.OnNotificationAdded -= this.NotificationService_OnNotificationAdded;
					this.notificationService = null;
				}

				if (this.window is not null)
				{
					this.window.Stopped -= this.Window_Stopped;
					this.window.Resumed -= this.Window_Resumed;
					this.window = null;
				}

				this.isSubscribed = false;
			}

			foreach (TabDefinition Tab in this.tabs)
				Tab.PropertyChanged -= this.Tab_PropertyChanged;

			return base.OnDisposeAsync();
		}

		#region Tabs

		/// <summary>
		/// Creates the tab for a key from <see cref="MainTabKeys"/>.
		/// </summary>
		/// <param name="Key">The tab's key.</param>
		/// <returns>The tab.</returns>
		private TabDefinition CreateTab(string Key)
		{
			return Key switch
			{
				MainTabKeys.Home => new TabDefinition
				{
					Key = Key,
					Title = ServiceRef.Localizer[nameof(AppResources.Home)],
					IconData = KitIcons.Home,
					AutomationId = AutomationIds.ButtonMainTabsHome
				},
				MainTabKeys.Wallet => new TabDefinition
				{
					Key = Key,
					Title = ServiceRef.Localizer[nameof(AppResources.Wallet)],
					IconData = KitIcons.Wallet,
					AutomationId = AutomationIds.ButtonMainTabsWallet
				},
				MainTabKeys.Scan => new TabDefinition
				{
					Key = Key,
					Title = ServiceRef.Localizer[nameof(AppResources.MainTabScan)],
					IconData = KitIcons.Scan,
					IsAction = true,
					IsProminent = true,
					Command = this.ScanCommand,
					AutomationId = AutomationIds.ButtonMainTabsScan
				},
				MainTabKeys.Contracts => new TabDefinition
				{
					Key = Key,
					Title = ServiceRef.Localizer[nameof(AppResources.Contracts)],
					IconData = KitIcons.Contracts,
					AutomationId = AutomationIds.ButtonMainTabsContracts
				},
				MainTabKeys.Chats => new TabDefinition
				{
					Key = Key,
					Title = ServiceRef.Localizer[nameof(AppResources.ChatsTitle)],
					IconData = KitIcons.Chats,
					AutomationId = AutomationIds.ButtonMainTabsChats
				},
				_ => throw new ArgumentException("No tab is defined for the key.", nameof(Key))
			};
		}

		private void Tab_PropertyChanged(object? Sender, PropertyChangedEventArgs Args)
		{
			if (Sender is TabDefinition Tab &&
				Args.PropertyName is nameof(TabDefinition.Title) or nameof(TabDefinition.BadgeCount) or nameof(TabDefinition.IsSelected))
			{
				this.UpdateSpokenName(Tab);
			}
		}

		/// <summary>
		/// Gives a tab the name screen readers say for it: its title, its count, and whether it is selected. The count on
		/// Contracts is the contracts that need the user, and the count on Chats is new messages.
		/// </summary>
		/// <param name="Tab">The tab.</param>
		private void UpdateSpokenName(TabDefinition Tab)
		{
			string CountFormat = Tab.Key == MainTabKeys.Contracts ? this.needsYouFormat : this.countFormat;
			Tab.SpokenName = TabSpokenName.Compose(Tab.Title, Tab.BadgeCount, Tab.IsSelected, CountFormat, this.selectedFormat);
		}

		/// <summary>
		/// Opens the scanner and handles the scanned code. The Scan tab runs it.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ScanAsync()
		{
			try
			{
				await MainThread.InvokeOnMainThreadAsync(async () => await QrCode.ScanQrCodeAndHandleResult());
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		private void ConversationStore_Changed(object? Sender, EventArgs Args)
		{
			_ = this.UpdateUnreadBadgeAsync();
		}

		/// <summary>
		/// Shows the number of unread messages, in chats that are not muted, on the Chats tab.
		/// </summary>
		private async Task UpdateUnreadBadgeAsync()
		{
			try
			{
				int Unread = await ConversationStore.GetUnreadTotalAsync();
				MainThread.BeginInvokeOnMainThread(() => this.chatsTab.BadgeCount = Unread > 0 ? Unread : null);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		private Task ContractStore_ContractChanged(object? Sender, ContractChangedEventArgs Args)
		{
			int Version = Interlocked.Increment(ref this.contractsCountVersion);
			_ = this.UpdateContractsBadgeAfterDelayAsync(Version);
			return Task.CompletedTask;
		}

		private Task NotificationService_OnNotificationAdded(object? Sender, NotificationRecordEventArgs Args)
		{
			if (string.Equals(Args.Record.Channel, Constants.PushChannels.Petitions, StringComparison.Ordinal))
				_ = this.UpdateContractsBadgeAfterDelayAsync(Interlocked.Increment(ref this.contractsCountVersion));

			return Task.CompletedTask;
		}

		/// <summary>
		/// Counts the contracts waiting for the user again, unless another change comes in during the wait.
		/// </summary>
		/// <param name="Version">The change this count is for.</param>
		private async Task UpdateContractsBadgeAfterDelayAsync(int Version)
		{
			await Task.Delay(contractsCountDelay);

			if (Version == Volatile.Read(ref this.contractsCountVersion))
				await this.UpdateContractsBadgeAsync();
		}

		/// <summary>
		/// Shows the number of contracts waiting for the user, the ones listed under "Needs you", on the Contracts tab.
		/// </summary>
		private async Task UpdateContractsBadgeAsync()
		{
			try
			{
				int Count = await ContractsNeedingYou.CountAsync();
				MainThread.BeginInvokeOnMainThread(() => this.contractsTab.BadgeCount = Count > 0 ? Count : null);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		#endregion

		#region Connection bar

		private Task XmppService_ConnectionStateChanged(object? Sender, XmppState NewState)
		{
			// The state is read again when the update runs, since the service can raise a state after the next one has begun.
			MainThread.BeginInvokeOnMainThread(this.RefreshConnectionState);
			return Task.CompletedTask;
		}

		private void NetworkService_ConnectivityChanged(object? Sender, ConnectivityChangedEventArgs Args)
		{
			MainThread.BeginInvokeOnMainThread(this.RefreshConnectionState);
		}

		private void Window_Stopped(object? Sender, EventArgs Args)
		{
			this.isInBackground = true;
			this.isConnectionGracePending = false;
			this.connectionVersion++;
		}

		private void Window_Resumed(object? Sender, EventArgs Args)
		{
			this.isInBackground = false;

			// The connection starts over after the background, so attempts that failed before no longer count.
			this.connection.Reset();
			this.RefreshConnectionState();
		}

		/// <summary>
		/// Works out what the connection bar shows, and shows it. While the bar is hidden, a problem shows only if it lasts
		/// <see cref="MainConnectionStatus.GraceDelay"/>. Does nothing in the background. Runs on the main thread.
		/// </summary>
		private void RefreshConnectionState()
		{
			if (this.isInBackground)
				return;

			ConnectionBarState State = this.ReadConnectionState();

			if (this.connection.WaitsBeforeShowing(State))
			{
				if (!this.isConnectionGracePending)
				{
					this.isConnectionGracePending = true;
					_ = this.ShowConnectionStateAfterGraceAsync(++this.connectionVersion);
				}

				return;
			}

			this.isConnectionGracePending = false;
			this.connectionVersion++;
			this.ShowConnectionState(State);
		}

		/// <summary>
		/// Shows what the connection bar should show after <see cref="MainConnectionStatus.GraceDelay"/>, unless the bar
		/// changed meanwhile or the app went to the background.
		/// </summary>
		/// <param name="Version">The change this is for.</param>
		private async Task ShowConnectionStateAfterGraceAsync(int Version)
		{
			try
			{
				await Task.Delay(MainConnectionStatus.GraceDelay);

				MainThread.BeginInvokeOnMainThread(() =>
				{
					if (Version != this.connectionVersion || this.isInBackground)
						return;

					this.isConnectionGracePending = false;
					this.ShowConnectionState(this.ReadConnectionState());
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Records the current state of the server connection, and decides what the bar should show with the phone's
		/// network access.
		/// </summary>
		/// <returns>The state to show.</returns>
		private ConnectionBarState ReadConnectionState()
		{
			MainServerState Server = ServiceRef.XmppService.State switch
			{
				XmppState.Connected => MainServerState.Connected,
				XmppState.Offline => MainServerState.Offline,
				XmppState.Error => MainServerState.Failed,
				_ => MainServerState.Connecting
			};

			this.connection.OnServerState(Server);
			return this.connection.Evaluate(ServiceRef.NetworkService.IsOnline);
		}

		/// <summary>
		/// Sets the state and the message of the connection bar, and says "Connected again" when a problem it showed ends.
		/// Runs on the main thread.
		/// </summary>
		/// <param name="State">The state to show.</param>
		private void ShowConnectionState(ConnectionBarState State)
		{
			bool Reconnected = this.connection.Show(State);
			string Text = ConnectionTextFor(State);

			if (State == this.ConnectionState && Text == this.ConnectionText)
				return;

			if (State == ConnectionBarState.Connected)
			{
				this.ConnectionState = State;
				this.ConnectionText = Text;

				// Screen readers heard the problem, so they hear that it is over. Without a screen reader, nothing is said.
				if (Reconnected)
					ScreenReader.Announce(ServiceRef.Localizer[nameof(AppResources.ConnectionBarConnectedAgain)]);

				return;
			}

			// The bar reads its message out each time its state or its message changes while it shows. Hiding it for the
			// moment the message changes makes it read the new message once.
			if (this.ConnectionState != ConnectionBarState.Connected && this.ConnectionState != State)
				this.ConnectionState = ConnectionBarState.Connected;

			this.ConnectionText = Text;
			this.ConnectionState = State;
		}

		/// <summary>
		/// Gets the message for a state of the connection bar.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <returns>The message, or an empty string while connected.</returns>
		private static string ConnectionTextFor(ConnectionBarState State)
		{
			switch (State)
			{
				case ConnectionBarState.Offline:
					return ServiceRef.Localizer[nameof(AppResources.ConnectionBarOffline)];

				case ConnectionBarState.Connecting:
					return ServiceRef.Localizer[nameof(AppResources.ConnectionBarConnecting)];

				case ConnectionBarState.Unreachable:
					// The app tries again on its own every few seconds, but does not say when, so the message names no time.
					// When it has stopped trying, for example after the server refused the account, the message promises
					// nothing.
					string? Domain = ServiceRef.TagProfile.Domain;
					if (string.IsNullOrEmpty(Domain) || !ServiceRef.XmppService.RetriesAutomatically)
						return ServiceRef.Localizer[nameof(AppResources.UnableToConnect)];

					return ServiceRef.Localizer[nameof(AppResources.ConnectionBarUnreachable), Domain];

				default:
					return string.Empty;
			}
		}

		/// <summary>
		/// Tries to reach the server again now, instead of waiting for the next automatic attempt.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task RetryConnectionAsync()
		{
			try
			{
				await ServiceRef.XmppService.ReconnectNowAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				MainThread.BeginInvokeOnMainThread(this.RefreshConnectionState);
			}
		}

		#endregion
	}
}
