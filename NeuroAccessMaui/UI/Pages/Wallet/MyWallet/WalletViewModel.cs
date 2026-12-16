using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDaler;
using EDaler.Events;
using EDaler.Uris;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.Wallet.Tokens;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.MVVM;
using NeuroAccessMaui.UI.Pages.Wallet.AccountEvent;
using NeuroAccessMaui.UI.Pages.Wallet.AddMoney;
using NeuroAccessMaui.UI.Pages.Wallet.Model;
using NeuroAccessMaui.UI.Pages.Wallet.MyTokens;
using NeuroAccessMaui.UI.Pages.Wallet.MyWallet.ObjectModels;
using NeuroAccessMaui.UI.Pages.Wallet.PendingPayment;
using NeuroAccessMaui.UI.Pages.Wallet.RequestPayment;
using NeuroAccessMaui.UI.Pages.Wallet.SellEDaler;
using NeuroAccessMaui.UI.Pages.Wallet.TransactionHistory;
using NeuroAccessMaui.UI.Popups;
using NeuroFeatures;
using NeuroFeatures.EventArguments;
using Waher.Persistence;

namespace NeuroAccessMaui.UI.Pages.Wallet.MyWallet
{
	/// <summary>
	/// View model of the Wallet tab: the balance and what can be done with it, the tokens, and the latest payments.
	/// </summary>
	/// <remarks>
	/// Payment codes the user made are kept on the phone, so they are shown first and also offline. Their total is still
	/// part of the balance the server reports, since the server holds nothing for a code until it is used, so it is shown
	/// on its own line. Money the server reserves is shown on another line.
	/// </remarks>
	public partial class WalletViewModel : XmppViewModel
	{
		/// <summary>
		/// How many of the most recent tokens the Tokens section shows.
		/// </summary>
		private const int recentTokenCount = 3;

		/// <summary>
		/// How many of the latest payments the History section shows, after the payment codes waiting to be picked up.
		/// </summary>
		private const int historyEventCount = 4;

		/// <summary>
		/// How long the sections wait after a change before they load again, so a burst of changes is loaded once.
		/// </summary>
		private static readonly TimeSpan refreshDelay = TimeSpan.FromSeconds(1);

		/// <summary>
		/// How long the History section waits for the payment codes on the phone before it goes on without them.
		/// </summary>
		private static readonly TimeSpan pendingWait = TimeSpan.FromSeconds(2);

		private CancellationTokenSource? tokensRefreshCancel;
		private CancellationTokenSource? historyRefreshCancel;
		private DateTime lastTokenEvent;
		private DateTime lastHistoryEvent;
		private int historyVersion;
		private bool isHistoryLoading;
		private bool hasHistoryLoaded;
		private bool hasHistoryFailed;
		private string? pendingCurrency;

		/// <summary>
		/// If the view model has added its event handlers. Both the page and the tab view start and stop the view model, so
		/// it ignores the second call.
		/// </summary>
		private bool hasStarted;

		/// <summary>
		/// If the Wallet tab is shown.
		/// </summary>
		private bool isShown;

		/// <summary>
		/// The passes asked for that mark the notifications of balance changes as seen: 0 when none runs, 1 while one runs,
		/// and more when another pass was asked for while it ran.
		/// </summary>
		private int noticePasses;

		/// <summary>
		/// Creates the view model of the Wallet tab.
		/// </summary>
		public WalletViewModel()
			: base()
		{
			this.GetBalanceTask.StateChanged += this.GetBalanceTask_StateChanged;
			this.RecentTokensTask.StateChanged += this.RecentTokensTask_StateChanged;
		}

		#region Balance

		/// <summary>
		/// The balance shown: the last one received from the server, also before the app started, or null when none is known.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(BalanceText))]
		[NotifyPropertyChangedFor(nameof(Currency))]
		[NotifyPropertyChangedFor(nameof(HasReserved))]
		[NotifyPropertyChangedFor(nameof(ReservedText))]
		[NotifyPropertyChangedFor(nameof(WaitingText))]
		[NotifyPropertyChangedFor(nameof(BalanceDescription))]
		private Balance? fetchedBalance;

		/// <summary>
		/// When, in UTC, the server last sent the balance shown or answered a request for it, or null before then.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(UpdatedText))]
		[NotifyPropertyChangedFor(nameof(ShowsUpdated))]
		private DateTime? balanceUpdated;

		/// <summary>
		/// The total of the payment codes the user made that wait to be picked up.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasPending))]
		[NotifyPropertyChangedFor(nameof(WaitingText))]
		private decimal pendingTotal;

		/// <summary>
		/// If the page is opened on its own, with a back button, rather than as a tab of the main page. The main page sets
		/// it to false.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HeaderBackCommand))]
		private bool showBottomNavigation = true;

		/// <summary>
		/// If the user pulled the page down to load it again.
		/// </summary>
		[ObservableProperty]
		private bool isRefreshing;

		/// <summary>
		/// Loads the balance.
		/// </summary>
		public ObservableTask<bool> GetBalanceTask { get; } = new();

		/// <summary>
		/// The wallet's currency, or an empty string before the balance is known.
		/// </summary>
		public string Currency => this.FetchedBalance?.Currency ?? string.Empty;

		/// <summary>
		/// The balance the server reports, without the currency. It includes the payment codes waiting to be picked up.
		/// </summary>
		public string BalanceText => AmountFormat.Format(this.FetchedBalance?.Amount ?? 0, LocalizationManager.Current.CurrentCulture);

		/// <summary>
		/// If the server reserves money for the wallet.
		/// </summary>
		public bool HasReserved => (this.FetchedBalance?.Reserved ?? 0) > 0;

		/// <summary>
		/// The amount the server reserves, with its label.
		/// </summary>
		public string ReservedText => ServiceRef.Localizer[nameof(AppResources.WalletReservedAmount),
			AmountFormat.FormatWithCurrency(this.FetchedBalance?.Reserved ?? 0, this.Currency, LocalizationManager.Current.CurrentCulture)].Value;

		/// <summary>
		/// If payment codes the user made wait to be picked up.
		/// </summary>
		public bool HasPending => this.PendingTotal > 0;

		/// <summary>
		/// The total of the payment codes waiting to be picked up, with its label.
		/// </summary>
		public string WaitingText => ServiceRef.Localizer[nameof(AppResources.WalletWaitingAmount),
			AmountFormat.FormatWithCurrency(this.PendingTotal, string.IsNullOrEmpty(this.pendingCurrency) ? this.Currency : this.pendingCurrency,
				LocalizationManager.Current.CurrentCulture)].Value;

		/// <summary>
		/// What screen readers say for the balance.
		/// </summary>
		public string BalanceDescription => ServiceRef.Localizer[nameof(AppResources.WalletBalance)].Value + ", " +
			AmountFormat.FormatWithCurrency(this.FetchedBalance?.Amount ?? 0, this.Currency, LocalizationManager.Current.CurrentCulture);

		/// <summary>
		/// When the balance was last checked with the server, for the line under the amount, or an empty string before then.
		/// </summary>
		public string UpdatedText => this.BalanceUpdated is DateTime Updated
			? ServiceRef.Localizer[nameof(AppResources.WalletBalanceUpdated),
				WalletDateText.Checked(Updated.ToLocalTime(), DateTime.Now, LocalizationManager.Current.CurrentCulture)].Value
			: string.Empty;

		/// <summary>
		/// What the balance card shows: the balance once it is known, or that it is loading, offline or failed. A load that
		/// was stopped counts as failed, so the card never keeps loading.
		/// </summary>
		public WalletLoadState BalanceState => WalletLoadStates.Evaluate(this.GetBalanceTask.IsRunning || this.GetBalanceTask.IsPending,
			this.FetchedBalance is not null, this.GetBalanceTask.IsFailed || this.GetBalanceTask.IsCanceled, this.IsConnected,
			this.FetchedBalance is null ? 0 : 1);

		/// <summary>
		/// If the balance card shows the balance.
		/// </summary>
		public bool ShowsBalance => this.BalanceState == WalletLoadState.Loaded;

		/// <summary>
		/// If the balance card says when the balance was last checked with the server.
		/// </summary>
		public bool ShowsUpdated => this.ShowsBalance && this.BalanceUpdated is not null;

		/// <summary>
		/// If the balance card says that the phone is offline, so the balance shown may not be the latest. While the balance
		/// loads, it says so only when the phone has no network, so not while the app connects.
		/// </summary>
		public bool ShowsBalanceOfflineNote => WalletLoadStates.IsLastKnown(
			(this.GetBalanceTask.IsRunning || this.GetBalanceTask.IsPending) && ServiceRef.NetworkService.IsOnline,
			this.IsConnected, this.FetchedBalance is null ? 0 : 1);

		/// <summary>
		/// If the balance card shows that the balance is loading.
		/// </summary>
		public bool ShowsBalanceLoading => this.BalanceState == WalletLoadState.Loading;

		/// <summary>
		/// If the balance card shows that the balance shows when the phone is online.
		/// </summary>
		public bool ShowsBalanceOffline => this.BalanceState == WalletLoadState.Offline;

		/// <summary>
		/// If the balance card shows that the balance couldn't be loaded.
		/// </summary>
		public bool ShowsBalanceFailed => this.BalanceState is WalletLoadState.Failed or WalletLoadState.Empty;

		/// <summary>
		/// The back command of the header, when the page is opened on its own. The Wallet tab has no back button.
		/// </summary>
		public IAsyncRelayCommand? HeaderBackCommand => this.ShowBottomNavigation ? this.GoBackCommand : null;

		#endregion

		#region Tokens

		/// <summary>
		/// If the Tokens section is shown: when the server offers tokens.
		/// </summary>
		public bool AreTokensEnabled => ServiceRef.NeuroWalletOrchestratorService.AreTokensEnabled;

		/// <summary>
		/// Loads the token totals, which give the number of tokens.
		/// </summary>
		public ObservableTask TokenTotalsTask { get; } = new();

		/// <summary>
		/// Loads the most recent tokens.
		/// </summary>
		public ObservableTask RecentTokensTask { get; } = new();

		/// <summary>
		/// The most recent tokens.
		/// </summary>
		public ObservableCollection<TokenItem> RecentTokens { get; } = [];

		/// <summary>
		/// The number of tokens in the wallet, shown after the section's title, or null when it isn't known.
		/// </summary>
		[ObservableProperty]
		private string? tokenCountText;

		/// <summary>
		/// What the tokens are worth, per currency, or null when that isn't known or they are worth nothing.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasTokenWorth))]
		private string? tokenWorthText;

		/// <summary>
		/// If the Tokens section shows what the tokens are worth.
		/// </summary>
		public bool HasTokenWorth => this.TokenWorthText is not null;

		/// <summary>
		/// Text shown when the Tokens section couldn't be loaded.
		/// </summary>
		[ObservableProperty]
		private string? tokensErrorText;

		/// <summary>
		/// What the Tokens section shows.
		/// </summary>
		public WalletLoadState TokensState => WalletLoadStates.Evaluate(this.RecentTokensTask.IsRunning || this.RecentTokensTask.IsPending,
			this.RecentTokensTask.IsSucceeded || this.RecentTokens.Count > 0, this.RecentTokensTask.IsFailed || this.RecentTokensTask.IsCanceled,
			this.IsConnected, this.RecentTokens.Count);

		/// <summary>
		/// If the Tokens section shows that it is loading.
		/// </summary>
		public bool ShowsTokensLoading => this.TokensState == WalletLoadState.Loading;

		/// <summary>
		/// If the Tokens section shows the tokens.
		/// </summary>
		public bool ShowsTokens => this.TokensState == WalletLoadState.Loaded;

		/// <summary>
		/// If the Tokens section shows that there are no tokens.
		/// </summary>
		public bool ShowsTokensEmpty => this.TokensState == WalletLoadState.Empty;

		/// <summary>
		/// If the Tokens section shows that the tokens couldn't be loaded.
		/// </summary>
		public bool ShowsTokensFailed => this.TokensState == WalletLoadState.Failed;

		/// <summary>
		/// If the Tokens section shows that the phone is offline.
		/// </summary>
		public bool ShowsTokensOffline => this.TokensState == WalletLoadState.Offline;

		#endregion

		#region History

		/// <summary>
		/// The payment codes waiting to be picked up, then the latest payments.
		/// </summary>
		public ObservableCollection<WalletHistoryItem> HistoryItems { get; } = [];

		/// <summary>
		/// What the History section shows.
		/// </summary>
		public WalletLoadState HistoryState => WalletLoadStates.Evaluate(this.isHistoryLoading, this.hasHistoryLoaded, this.hasHistoryFailed,
			this.IsConnected, this.HistoryItems.Count);

		/// <summary>
		/// If the History section shows that it is loading.
		/// </summary>
		public bool ShowsHistoryLoading => this.HistoryState == WalletLoadState.Loading;

		/// <summary>
		/// If the History section shows the payments.
		/// </summary>
		public bool ShowsHistory => this.HistoryState == WalletLoadState.Loaded;

		/// <summary>
		/// If the History section shows that there are no payments.
		/// </summary>
		public bool ShowsHistoryEmpty => this.HistoryState == WalletLoadState.Empty;

		/// <summary>
		/// If the History section shows that the payments couldn't be loaded.
		/// </summary>
		public bool ShowsHistoryFailed => this.HistoryState == WalletLoadState.Failed;

		/// <summary>
		/// If the History section shows that the phone is offline.
		/// </summary>
		public bool ShowsHistoryOffline => this.HistoryState == WalletLoadState.Offline;

		#endregion

		#region Lifecycle

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			if (this.hasStarted)
				return;

			this.hasStarted = true;

			await base.OnInitializeAsync();

			ServiceRef.XmppService.EDalerBalanceUpdated += this.Wallet_BalanceUpdated;
			ServiceRef.XmppService.NeuroFeatureAdded += this.Wallet_TokensChanged;
			ServiceRef.XmppService.NeuroFeatureRemoved += this.Wallet_TokensChanged;
			ServiceRef.TokenUnreadTracker.UnreadChanged += this.TokenUnreadTracker_UnreadChanged;
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			this.isShown = true;

			// The balance is asked for each time the tab is shown. The page and the tab view both say that it is shown, so a
			// load that is still running goes on.
			if (!this.GetBalanceTask.IsRunning)
				this.LoadBalance();

			// The day may have changed since the time was written.
			this.OnPropertyChanged(nameof(this.UpdatedText));

			if (!this.hasHistoryLoaded && !this.isHistoryLoading)
				this.LoadHistory(false);
			else if (this.lastHistoryEvent != ServiceRef.XmppService.LastEDalerEvent)
				this.ScheduleHistoryRefresh();

			this.OnPropertyChanged(nameof(this.AreTokensEnabled));

			if (this.AreTokensEnabled)
			{
				if (this.RecentTokensTask.IsSucceeded)
				{
					if (this.lastTokenEvent != ServiceRef.XmppService.LastNeuroFeatureEvent)
						this.ScheduleTokensRefresh();
				}
				else if (!this.RecentTokensTask.IsRunning)
					this.LoadTokens();
			}
		}

		/// <inheritdoc/>
		public override async Task OnDisappearingAsync()
		{
			this.isShown = false;

			await base.OnDisappearingAsync();
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			if (!this.hasStarted)
				return;

			this.hasStarted = false;
			this.isShown = false;

			ServiceRef.XmppService.EDalerBalanceUpdated -= this.Wallet_BalanceUpdated;
			ServiceRef.XmppService.NeuroFeatureAdded -= this.Wallet_TokensChanged;
			ServiceRef.XmppService.NeuroFeatureRemoved -= this.Wallet_TokensChanged;
			ServiceRef.TokenUnreadTracker.UnreadChanged -= this.TokenUnreadTracker_UnreadChanged;

			// The handlers of the view model's own tasks, added when it was created, stay, so a view model started again
			// still shows how its loads end.

			this.tokensRefreshCancel?.Cancel();
			this.historyRefreshCancel?.Cancel();
			this.TokenTotalsTask.Cancel();
			this.RecentTokensTask.Cancel();

			await base.OnDisposeAsync();
		}

		/// <inheritdoc/>
		protected override void OnPropertyChanged(PropertyChangedEventArgs Args)
		{
			base.OnPropertyChanged(Args);

			if (Args.PropertyName == nameof(this.IsConnected))
			{
				this.SendMoneyCommand.NotifyCanExecuteChanged();
				this.NotifyBalanceState();
				this.NotifyTokensState();
				this.NotifyHistoryState();

				if (this.IsConnected)
				{
					// The balance is asked for again on each new connection, such as when the app comes back from the
					// background, since changes the server sent while the app was away were not received. Other sections
					// that could not load while offline load again.
					this.LoadBalance();

					if (this.AreTokensEnabled && (this.RecentTokensTask.IsFailed || this.RecentTokensTask.IsCanceled))
						this.LoadTokens();

					if (this.hasHistoryFailed && !this.isHistoryLoading)
						this.LoadHistory(this.HistoryItems.Count > 0);
				}
			}
			else if (Args.PropertyName == nameof(this.FetchedBalance))
				this.NotifyBalanceState();
		}

		#endregion

		/// <summary>
		/// Controls both the Cash out tile and its command. The current provider does not offer payouts.
		/// </summary>
		public static bool IsCashOutEnabled => false;

		#region Commands

		/// <summary>
		/// Shows what the wallet is for.
		/// </summary>
		[RelayCommand]
		private async Task ExplainAsync()
		{
			try
			{
				ExplainerPopup Sheet = new(nameof(AppResources.WalletWhatIsIt),
					nameof(AppResources.WalletExplanation), nameof(AppResources.WalletReservedExplanation))
				{
					AutomationId = AutomationIds.PopupWalletMainExplain
				};
				await Sheet.ShowAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Loads the balance again, after it failed.
		/// </summary>
		[RelayCommand]
		private void ReloadBalance()
		{
			this.LoadBalance();
		}

		/// <summary>
		/// Opens Add money, where the user picks a payment service or asks someone to pay.
		/// </summary>
		[RelayCommand]
		private async Task AddMoneyAsync()
		{
			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(AddMoneyPage), new EDalerBalanceNavigationArgs(this.FetchedBalance), BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletAddCreditsNotStartedTitle)]);
			}
		}

		/// <summary>
		/// Opens Cash out, where the user moves credits out of the wallet through a payment service. Does nothing while
		/// <see cref="IsCashOutEnabled"/> switches Cash out off.
		/// </summary>
		[RelayCommand]
		private async Task CashOutAsync()
		{
			if (!IsCashOutEnabled)
				return;

			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(SellEDalerPage), new EDalerBalanceNavigationArgs(this.FetchedBalance), BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletCashOutNotStartedTitle)]);
			}
		}

		/// <summary>
		/// Lets the user pay someone, and shows the receipt when the payment went through. Disabled while offline.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false, CanExecute = nameof(IsConnected))]
		private Task SendMoneyAsync()
		{
			return ServiceRef.NeuroWalletOrchestratorService.SendMoneyAsync();
		}

		/// <summary>
		/// Lets the user make a code or link that someone can pay.
		/// </summary>
		[RelayCommand]
		private async Task RequestMoneyAsync()
		{
			try
			{
				EDalerBalanceNavigationArgs Args = new(this.FetchedBalance);
				await ServiceRef.NavigationService.GoToAsync(nameof(RequestPaymentPage), Args, BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletRequestNotStartedTitle)]);
			}
		}

		/// <summary>
		/// Creates tokens from a token creation template.
		/// </summary>
		[RelayCommand]
		private async Task CreateTokenAsync()
		{
			try
			{
				await ServiceRef.NeuroWalletOrchestratorService.CreateTokenAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertTokenCreateNotStartedTitle)]);
			}
		}

		/// <summary>
		/// Opens the full list of tokens.
		/// </summary>
		[RelayCommand]
		private async Task SeeAllTokensAsync()
		{
			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(MyTokensPage), BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertTokenListNotOpenedTitle)]);
			}
		}

		/// <summary>
		/// Loads the Tokens section again, after it failed.
		/// </summary>
		[RelayCommand]
		private void ReloadTokens()
		{
			this.LoadTokens();
		}

		/// <summary>
		/// Opens the full history of payments.
		/// </summary>
		[RelayCommand]
		private async Task OpenTransactionHistoryAsync()
		{
			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(TransactionHistoryPage), BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletHistoryNotOpenedTitle)]);
			}
		}

		/// <summary>
		/// Loads the History section again, after it failed.
		/// </summary>
		[RelayCommand]
		private void ReloadHistory()
		{
			this.LoadHistory(false);
		}

		/// <summary>
		/// Opens a payment of the History section: a payment code waiting to be picked up, or a payment that came in or went
		/// out.
		/// </summary>
		/// <param name="Item">The row that was tapped.</param>
		[RelayCommand]
		private async Task OpenHistoryItemAsync(WalletHistoryItem? Item)
		{
			try
			{
				if (Item?.Pending is PendingPaymentItem Pending)
					await OpenPendingPaymentAsync(Pending);
				else if (Item?.Event is AccountEventItem Event)
					await ServiceRef.NavigationService.GoToAsync(nameof(AccountEventPage), new AccountEventNavigationArgs(Event), BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletPaymentNotOpenedTitle)]);
			}
		}

		/// <summary>
		/// Loads the balance, the tokens and the history again, when the user pulls the page down.
		/// </summary>
		[RelayCommand]
		private async Task RefreshAsync()
		{
			try
			{
				this.GetBalanceTask.Refresh();
				this.LoadHistory(this.HistoryItems.Count > 0);

				if (this.AreTokensEnabled)
				{
					if (this.RecentTokensTask.IsSucceeded)
						this.ScheduleTokensRefresh();
					else
						this.LoadTokens();
				}

				await this.GetBalanceTask.WaitCurrentAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				// The wait may end off the main thread.
				MainThread.BeginInvokeOnMainThread(() => this.IsRefreshing = false);
			}
		}

		#endregion

		#region Balance loading

		/// <summary>
		/// Starts loading the balance, and shows that it loads. The task only reports its state when it ends.
		/// </summary>
		private void LoadBalance()
		{
			this.GetBalanceTask.Load(this.LoadBalanceAsync);
			MainThread.BeginInvokeOnMainThread(this.NotifyBalanceState);
		}

		/// <summary>
		/// Asks the server for the balance. Until it answers, the last balance received is shown, with when it was received,
		/// also when it was received before the app started. A connection that doesn't come in time fails the load, so the
		/// card shows that the phone is offline, or that the balance couldn't be loaded, instead of loading on. Once the
		/// server's balance is shown on the visible tab, the notifications of balance changes have been seen.
		/// </summary>
		/// <param name="Ctx">Task context</param>
		private async Task LoadBalanceAsync(TaskContext<bool> Ctx)
		{
			await MainThread.InvokeOnMainThreadAsync(this.ShowKeptBalance);

			if (!await ServiceRef.XmppService.WaitForConnectedState(Constants.Timeouts.XmppConnect).WaitAsync(Ctx.CancellationToken))
				throw new TimeoutException("Not connected in time to load the balance.");

			// A request lost with a dropped connection is never answered, so the wait has a limit, and a newer load stops
			// it. A request left behind that fails later is logged.
			Task<Balance> Request = ServiceRef.XmppService.GetEDalerBalance();

			try
			{
				await Request.WaitAsync(Constants.Timeouts.GenericRequest, Ctx.CancellationToken);
			}
			catch (Exception) when (!Request.IsCompleted)
			{
				_ = Request.ContinueWith(LogFault, TaskContinuationOptions.OnlyOnFaulted);
				throw;
			}

			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				this.ShowKeptBalance();

				if (this.isShown)
					_ = this.MarkBalanceNoticesSeenAsync();
			});
		}

		/// <summary>
		/// Shows the balance the app keeps for the account, with when it was received: the newest one from the server, or,
		/// before the first one since the app started, the one stored on the phone. The app decides which balance is the
		/// newest when it receives it, and this runs on the main thread, so the last call shows the newest balance, whichever
		/// load or change of the balance it comes from.
		/// </summary>
		private void ShowKeptBalance()
		{
			Balance? Kept = ServiceRef.XmppService.GetLastEDalerBalance(out DateTime Received);
			if (Kept is null)
				return;

			this.FetchedBalance = Kept;
			this.BalanceUpdated = Received > DateTime.MinValue ? Received : null;
		}

		/// <summary>
		/// Shows the new balance the server sent, and loads the history again, since a payment changed it. While the tab is
		/// shown, the notification of the change has been seen.
		/// </summary>
		/// <param name="Sender">The sender of the event.</param>
		/// <param name="Args">The new balance.</param>
		private async Task Wallet_BalanceUpdated(object? Sender, BalanceEventArgs Args)
		{
			// The notifications are marked in the background, so the server's messages are not held up.
			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				this.ShowKeptBalance();

				if (this.isShown)
					_ = this.MarkBalanceNoticesSeenAsync();
			});

			this.ScheduleHistoryRefresh();
		}

		/// <summary>
		/// Marks the notifications of balance changes as seen, since the tab shows the balance. One pass runs at a time. A
		/// call while a pass runs makes it run once more, so a notification stored meanwhile is marked too.
		/// </summary>
		private async Task MarkBalanceNoticesSeenAsync()
		{
			if (Interlocked.Increment(ref this.noticePasses) > 1)
				return;

			do
			{
				Interlocked.Exchange(ref this.noticePasses, 1);
				await MarkBalanceNoticesOnceAsync();
			}
			while (Interlocked.CompareExchange(ref this.noticePasses, 0, 1) != 1);
		}

		/// <summary>
		/// Marks the stored notifications of balance changes as seen. Errors are logged, since the notifications stay in the
		/// list and are marked the next time the tab is shown.
		/// </summary>
		private static async Task MarkBalanceNoticesOnceAsync()
		{
			try
			{
				INotificationServiceV2 NotificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
				IReadOnlyList<NotificationRecord> Records = await NotificationService.GetAsync(new NotificationQuery()
				{
					Channels = [Constants.PushChannels.EDaler],
					States = [NotificationState.New, NotificationState.Delivered, NotificationState.Read]
				}, CancellationToken.None);

				string OpenBalance = NotificationAction.OpenBalance.ToString();

				foreach (NotificationRecord Record in Records)
				{
					if (string.Equals(Record.Action, OpenBalance, StringComparison.Ordinal))
						await NotificationService.MarkConsumedAsync(Record.Id, CancellationToken.None);
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Tells the page that the balance card's state may have changed.
		/// </summary>
		private void NotifyBalanceState()
		{
			this.OnPropertyChanged(nameof(this.BalanceState));
			this.OnPropertyChanged(nameof(this.ShowsBalance));
			this.OnPropertyChanged(nameof(this.ShowsUpdated));
			this.OnPropertyChanged(nameof(this.ShowsBalanceOfflineNote));
			this.OnPropertyChanged(nameof(this.ShowsBalanceLoading));
			this.OnPropertyChanged(nameof(this.ShowsBalanceOffline));
			this.OnPropertyChanged(nameof(this.ShowsBalanceFailed));
		}

		private void GetBalanceTask_StateChanged(object? Sender, ObservableTaskStatus State)
		{
			MainThread.BeginInvokeOnMainThread(this.NotifyBalanceState);
		}

		#endregion

		#region History loading

		/// <summary>
		/// Opens a payment code waiting to be picked up. A code that has expired can't be read as a code any more, so it is
		/// opened from what the phone keeps about it.
		/// </summary>
		/// <param name="Pending">The payment code.</param>
		private static async Task OpenPendingPaymentAsync(PendingPaymentItem Pending)
		{
			if (ServiceRef.XmppService.TryParseEDalerUri(Pending.Uri, out EDalerUri Uri, out string Reason))
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(PendingPaymentPage), new EDalerUriNavigationArgs(Uri, Pending.FriendlyName),
					BackMethod.Pop);
			}
			else if (WalletEntryDisplay.HasExpired(Pending.Expires, DateTime.Now))
				await ServiceRef.NavigationService.GoToAsync(nameof(PendingPaymentPage), new EDalerUriNavigationArgs(Pending), BackMethod.Pop);
			else
			{
				ServiceRef.LogService.LogWarning("Unable to read the code of a payment waiting to be picked up.",
					new KeyValuePair<string, object?>("Reason", Reason));
				await ServiceRef.AlertService.ShowErrorAsync(ServiceRef.Localizer[nameof(AppResources.AlertWalletPaymentNotOpenedTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertWalletPaymentUnreadableBody)], SupportDetails: Reason);
			}
		}

		/// <summary>
		/// Loads the History section.
		/// </summary>
		/// <param name="Quietly">If the rows already shown stay while the section loads, rather than the loading state.</param>
		private void LoadHistory(bool Quietly)
		{
			int Version = Interlocked.Increment(ref this.historyVersion);

			if (!Quietly)
			{
				this.isHistoryLoading = true;
				this.NotifyHistoryState();
			}

			_ = this.LoadHistoryAsync(Version);
		}

		/// <summary>
		/// Loads the History section: first the payment codes kept on the phone, which also works offline, then the latest
		/// payments from the server, and then the codes again. A code that was used in between is then shown once, as a
		/// payment.
		/// </summary>
		/// <param name="Version">The number of this load. A newer load replaces what this one shows.</param>
		private async Task LoadHistoryAsync(int Version)
		{
			try
			{
				string? WalletCurrency = this.FetchedBalance?.Currency ?? ServiceRef.XmppService.LastEDalerBalance?.Currency;

				(decimal Amount, string Currency, EDaler.PendingPayment[] Payments)? Early = await TryGetPendingQuicklyAsync();
				if (Early.HasValue)
				{
					List<WalletHistoryItem> EarlyItems = await this.BuildHistoryAsync(Early.Value.Payments, [], WalletCurrency);

					await MainThread.InvokeOnMainThreadAsync(() =>
					{
						if (Version != this.historyVersion)
							return;

						this.ShowPendingTotal(WaitingTotal(Early.Value.Payments, WalletCurrency), Early.Value.Currency);

						// Rows already shown are kept until the payments are loaded.
						if (this.HistoryItems.Count == 0)
							this.ShowHistory(EarlyItems);
					});
				}

				if (!await ServiceRef.XmppService.WaitForConnectedState(Constants.Timeouts.XmppConnect))
					throw new TimeoutException();

				DateTime LastEvent = ServiceRef.XmppService.LastEDalerEvent;
				(EDaler.AccountEvent[] Events, bool _) = await ServiceRef.XmppService.GetEDalerAccountEvents(historyEventCount);
				(decimal _, string PendingCurrency, EDaler.PendingPayment[] Payments) = await ServiceRef.XmppService.GetPendingEDalerPayments();
				decimal PendingAmount = WaitingTotal(Payments, WalletCurrency);
				List<WalletHistoryItem> Items = await this.BuildHistoryAsync(Payments, Events, WalletCurrency);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (Version != this.historyVersion)
						return;

					this.lastHistoryEvent = LastEvent;
					this.ShowPendingTotal(PendingAmount, PendingCurrency);
					this.ShowHistory(Items);
					this.isHistoryLoading = false;
					this.hasHistoryLoaded = true;
					this.hasHistoryFailed = false;
					this.NotifyHistoryState();
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (Version != this.historyVersion)
						return;

					this.isHistoryLoading = false;
					this.hasHistoryFailed = true;
					this.NotifyHistoryState();
				});
			}
		}

		/// <summary>
		/// Gets the payment codes kept on the phone, without waiting long. Before the first balance of a session, getting them
		/// needs the server, and then the History section goes on without them.
		/// </summary>
		/// <returns>The total, its currency and the codes, or null if they couldn't be read in time.</returns>
		private static async Task<(decimal Amount, string Currency, EDaler.PendingPayment[] Payments)?> TryGetPendingQuicklyAsync()
		{
			try
			{
				Task<(decimal, string, EDaler.PendingPayment[])> Pending = ServiceRef.XmppService.GetPendingEDalerPayments();
				Task Finished = await Task.WhenAny(Pending, Task.Delay(pendingWait));

				if (Finished != Pending)
				{
					_ = Pending.ContinueWith(LogFault, TaskContinuationOptions.OnlyOnFaulted);
					return null;
				}

				return await Pending;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		/// <summary>
		/// Logs the error of a task that was left to finish on its own.
		/// </summary>
		/// <param name="Faulted">The task.</param>
		private static void LogFault(Task Faulted)
		{
			if (Faulted.Exception is not null)
				ServiceRef.LogService.LogException(Faulted.Exception);
		}

		/// <summary>
		/// Adds up the payment codes that still wait to be picked up. A code that has expired can't be used any more, so its
		/// money is no longer promised, even while the phone still lists the code.
		/// </summary>
		/// <param name="Payments">The payment codes the phone keeps.</param>
		/// <param name="Currency">The wallet's currency, or null when it isn't known.</param>
		/// <returns>The total.</returns>
		private static decimal WaitingTotal(EDaler.PendingPayment[] Payments, string? Currency)
		{
			IEnumerable<PendingCode> Codes = Payments.Select(Payment => new PendingCode(Payment.Amount, Payment.Currency?.Value, Payment.Expires));
			return WalletBalances.WaitingTotal(Codes, Currency, DateTime.Now);
		}

		/// <summary>
		/// Shows the total of the payment codes waiting to be picked up. Called on the main thread.
		/// </summary>
		/// <param name="Amount">The total.</param>
		/// <param name="Currency">Its currency.</param>
		private void ShowPendingTotal(decimal Amount, string? Currency)
		{
			this.pendingCurrency = Currency;
			this.PendingTotal = Amount;
			this.OnPropertyChanged(nameof(this.WaitingText));
		}

		/// <summary>
		/// Shows the rows of the History section. Called on the main thread.
		/// </summary>
		/// <param name="Items">The rows.</param>
		private void ShowHistory(List<WalletHistoryItem> Items)
		{
			this.HistoryItems.Clear();

			foreach (WalletHistoryItem Item in Items)
				this.HistoryItems.Add(Item);

			this.NotifyHistoryState();
		}

		/// <summary>
		/// Makes the rows of the History section: the payment codes waiting to be picked up first, then the latest payments.
		/// A code that is also among the payments has been used, and is shown only as the payment.
		/// </summary>
		/// <param name="Payments">Payment codes waiting to be picked up.</param>
		/// <param name="Events">The latest payments, newest first.</param>
		/// <param name="WalletCurrency">The wallet's currency, if known.</param>
		/// <returns>The rows.</returns>
		private async Task<List<WalletHistoryItem>> BuildHistoryAsync(EDaler.PendingPayment[] Payments, EDaler.AccountEvent[] Events,
			string? WalletCurrency)
		{
			Dictionary<string, string> FriendlyNames = [];
			HashSet<Guid> Used = [.. Events.Select(Paid => Paid.TransactionId)];
			SortedDictionary<CaseInsensitiveString, NotificationEvent[]> NotificationEvents =
				ServiceRef.NotificationService.GetEventsByCategory(NotificationEventType.Wallet);
			List<WalletHistoryItem> Items = new(Payments.Length + Events.Length);
			DateTime Now = DateTime.Now;

			foreach (EDaler.PendingPayment Payment in Payments)
			{
				if (Used.Contains(Payment.Id))
					continue;

				string FriendlyName = await GetFriendlyNameAsync(Payment.To, FriendlyNames);
				Items.Add(WalletHistoryItem.FromPending(new PendingPaymentItem(Payment, FriendlyName), Now));
			}

			foreach (EDaler.AccountEvent Event in Events)
			{
				string FriendlyName = await GetFriendlyNameAsync(Event.Remote, FriendlyNames);

				if (!NotificationEvents.TryGetValue(Event.TransactionId.ToString(), out NotificationEvent[]? CategoryEvents))
					CategoryEvents = [];

				AccountEventItem EventItem = new(Event, WalletCurrency, FriendlyName, CategoryEvents);

				// A payment shown on the visible tab has been seen, so its notifications are cleared.
				if (this.isShown)
					_ = EventItem.New;

				Items.Add(WalletHistoryItem.FromEvent(EventItem, Now));
			}

			return Items;
		}

		/// <summary>
		/// Gets the name of the other party of a payment, looking up each party once.
		/// </summary>
		/// <param name="Remote">The other party.</param>
		/// <param name="FriendlyNames">Names already looked up.</param>
		/// <returns>The name.</returns>
		private static async Task<string> GetFriendlyNameAsync(string Remote, Dictionary<string, string> FriendlyNames)
		{
			if (!FriendlyNames.TryGetValue(Remote, out string? FriendlyName))
			{
				FriendlyName = await ContactInfo.GetFriendlyName(Remote);
				FriendlyNames[Remote] = FriendlyName;
			}

			return FriendlyName;
		}

		/// <summary>
		/// Loads the History section again shortly, keeping the rows shown. Repeated calls are merged.
		/// </summary>
		private void ScheduleHistoryRefresh()
		{
			CancellationTokenSource Cancel = new();
			Interlocked.Exchange(ref this.historyRefreshCancel, Cancel)?.Cancel();

			_ = this.RefreshHistoryAfterDelayAsync(Cancel.Token);
		}

		/// <summary>
		/// Waits for changes to settle, then loads the History section again.
		/// </summary>
		/// <param name="Cancel">Cancelled when a newer refresh replaces this one.</param>
		private async Task RefreshHistoryAfterDelayAsync(CancellationToken Cancel)
		{
			try
			{
				await Task.Delay(refreshDelay, Cancel);
				await MainThread.InvokeOnMainThreadAsync(() => this.LoadHistory(this.HistoryItems.Count > 0));
			}
			catch (OperationCanceledException)
			{
				// A newer refresh replaced this one.
			}
		}

		/// <summary>
		/// Tells the page that the History section's state may have changed.
		/// </summary>
		private void NotifyHistoryState()
		{
			this.OnPropertyChanged(nameof(this.HistoryState));
			this.OnPropertyChanged(nameof(this.ShowsHistoryLoading));
			this.OnPropertyChanged(nameof(this.ShowsHistory));
			this.OnPropertyChanged(nameof(this.ShowsHistoryEmpty));
			this.OnPropertyChanged(nameof(this.ShowsHistoryFailed));
			this.OnPropertyChanged(nameof(this.ShowsHistoryOffline));
		}

		#endregion

		#region Token loading

		/// <summary>
		/// Loads the Tokens section through its tasks, which show the loading and error states.
		/// </summary>
		private void LoadTokens()
		{
			this.TokenTotalsTask.Load(this.LoadTokenTotalsAsync);
			this.RecentTokensTask.Load(this.LoadRecentTokensAsync);
		}

		/// <summary>
		/// Loads the token totals, to count the tokens. When they can't be loaded, the count is left out.
		/// </summary>
		/// <param name="Context">Task context.</param>
		private async Task LoadTokenTotalsAsync(TaskContext<int> Context)
		{
			TokenTotal[] Totals = await FetchTokenTotalsAsync();

			await MainThread.InvokeOnMainThreadAsync(() => this.SetTokenTotals(Totals));
		}

		/// <summary>
		/// Loads the most recent tokens.
		/// </summary>
		/// <param name="Context">Task context.</param>
		private async Task LoadRecentTokensAsync(TaskContext<int> Context)
		{
			try
			{
				this.lastTokenEvent = ServiceRef.XmppService.LastNeuroFeatureEvent;

				Token[] Tokens = await FetchRecentTokensAsync();

				await MainThread.InvokeOnMainThreadAsync(() => this.SetRecentTokens(Tokens));
			}
			catch (Exception Ex)
			{
				await MainThread.InvokeOnMainThreadAsync(() =>
					this.TokensErrorText = TokenErrors.ToMessage(Ex) ?? ServiceRef.Localizer[nameof(AppResources.TokensLoadFailed)].Value);
				throw;
			}
		}

		/// <summary>
		/// Waits for the connection to the server.
		/// </summary>
		/// <exception cref="TimeoutException">If the app couldn't connect.</exception>
		private static async Task WaitForTokenConnectionAsync()
		{
			if (!await ServiceRef.XmppService.WaitForConnectedState(Constants.Timeouts.XmppConnect))
				throw new TimeoutException();
		}

		/// <summary>
		/// Gets the token totals per currency from the server.
		/// </summary>
		/// <returns>The totals.</returns>
		private static async Task<TokenTotal[]> FetchTokenTotalsAsync()
		{
			await WaitForTokenConnectionAsync();

			TokenTotalsEventArgs Args = await ServiceRef.XmppService.GetNeuroFeatureTotals();
			if (!Args.Ok)
				throw Args.StanzaError ?? new Exception(Args.ErrorText);

			return Args.Totals ?? [];
		}

		/// <summary>
		/// Gets the most recent tokens from the server.
		/// </summary>
		/// <returns>The tokens, newest first.</returns>
		private static async Task<Token[]> FetchRecentTokensAsync()
		{
			await WaitForTokenConnectionAsync();
			await ServiceRef.TokenUnreadTracker.EnsureLoadedAsync();

			TokensEventArgs Args = await ServiceRef.XmppService.GetNeuroFeatures(0, recentTokenCount);
			if (!Args.Ok)
				throw Args.StanzaError ?? new Exception(Args.ErrorText);

			return Args.Tokens ?? [];
		}

		/// <summary>
		/// Counts the tokens from their totals, and says what they are worth in each currency. Called on the main thread.
		/// </summary>
		/// <param name="Totals">Totals per currency.</param>
		private void SetTokenTotals(TokenTotal[] Totals)
		{
			int Count = 0;
			List<string> Values = [];

			foreach (TokenTotal Total in Totals)
			{
				Count += Total.NrTokens;

				if (Total.Total > 0)
					Values.Add(AmountFormat.FormatWithCurrency(Total.Total, Total.Currency, LocalizationManager.Current.CurrentCulture));
			}

			this.TokenCountText = Count > 0 ? Count.ToString(LocalizationManager.Current.CurrentCulture) : null;
			this.TokenWorthText = Values.Count > 0
				? ServiceRef.Localizer[nameof(AppResources.WalletTokensWorth), string.Join(", ", Values)].Value
				: null;
		}

		/// <summary>
		/// Shows the most recent tokens. Called on the main thread.
		/// </summary>
		/// <param name="Tokens">The tokens, newest first.</param>
		private void SetRecentTokens(Token[] Tokens)
		{
			this.RecentTokens.Clear();

			foreach (Token Token in Tokens)
			{
				ServiceRef.TokenNameCache.Remember(Token);

				this.RecentTokens.Add(new TokenItem(Token)
				{
					UnreadCount = ServiceRef.TokenUnreadTracker.GetUnreadCount(Token.TokenId)
				});
			}

			this.NotifyTokensState();
		}

		/// <summary>
		/// Refreshes the Tokens section shortly, without showing the loading state. Repeated calls are merged.
		/// </summary>
		private void ScheduleTokensRefresh()
		{
			CancellationTokenSource Cancel = new();
			Interlocked.Exchange(ref this.tokensRefreshCancel, Cancel)?.Cancel();

			_ = this.RefreshTokensQuietlyAsync(Cancel.Token);
		}

		/// <summary>
		/// Waits for changes to settle, then loads the tokens and their totals again, keeping the rows shown.
		/// </summary>
		/// <param name="Cancel">Cancelled when a newer refresh replaces this one.</param>
		private async Task RefreshTokensQuietlyAsync(CancellationToken Cancel)
		{
			try
			{
				await Task.Delay(refreshDelay, Cancel);

				if (this.RecentTokensTask.IsFailed || this.RecentTokensTask.IsCanceled)
				{
					await MainThread.InvokeOnMainThreadAsync(this.LoadTokens);
					return;
				}

				if (!this.RecentTokensTask.IsSucceeded)
					return;

				this.lastTokenEvent = ServiceRef.XmppService.LastNeuroFeatureEvent;

				Task<TokenTotal[]> TotalsTask = FetchTokenTotalsAsync();
				Token[] Tokens = await FetchRecentTokensAsync();
				TokenTotal[] Totals = await TotalsTask;

				Cancel.ThrowIfCancellationRequested();

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.SetRecentTokens(Tokens);
					this.SetTokenTotals(Totals);
				});
			}
			catch (OperationCanceledException)
			{
				// A newer refresh replaced this one.
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Tells the page that the Tokens section's state may have changed.
		/// </summary>
		private void NotifyTokensState()
		{
			this.OnPropertyChanged(nameof(this.TokensState));
			this.OnPropertyChanged(nameof(this.ShowsTokensLoading));
			this.OnPropertyChanged(nameof(this.ShowsTokens));
			this.OnPropertyChanged(nameof(this.ShowsTokensEmpty));
			this.OnPropertyChanged(nameof(this.ShowsTokensFailed));
			this.OnPropertyChanged(nameof(this.ShowsTokensOffline));
		}

		private void RecentTokensTask_StateChanged(object? Sender, ObservableTaskStatus State)
		{
			MainThread.BeginInvokeOnMainThread(this.NotifyTokensState);
		}

		private Task Wallet_TokensChanged(object? Sender, TokenEventArgs Args)
		{
			if (this.AreTokensEnabled)
				this.ScheduleTokensRefresh();

			return Task.CompletedTask;
		}

		private void TokenUnreadTracker_UnreadChanged(object? Sender, string TokenId)
		{
			int Count = ServiceRef.TokenUnreadTracker.GetUnreadCount(TokenId);

			MainThread.BeginInvokeOnMainThread(() =>
			{
				foreach (TokenItem Item in this.RecentTokens)
				{
					if (string.Equals(Item.TokenId, TokenId, StringComparison.OrdinalIgnoreCase))
					{
						Item.UnreadCount = Count;
						break;
					}
				}
			});
		}

		#endregion
	}
}
