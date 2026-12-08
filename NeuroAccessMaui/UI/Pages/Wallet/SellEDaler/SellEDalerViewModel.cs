using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDaler;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.Wallet;
using NeuroAccessMaui.UI.Pages.Main.Calculator;
using NeuroAccessMaui.UI.Pages.Wallet.AddMoney;
using NeuroAccessMaui.UI.Pages.Wallet.Model;
using NeuroAccessMaui.UI.Pages.Wallet.ServiceProviders;
using NeuroFeatures.EventArguments;
using Waher.Persistence;
using IServiceProvider = Waher.Networking.XMPP.Contracts.IServiceProvider;

namespace NeuroAccessMaui.UI.Pages.Wallet.SellEDaler
{
	/// <summary>
	/// View model of Cash out: the user enters an amount and a payment service pays it out of the wallet.
	/// </summary>
	/// <remarks>
	/// The server offers the payment services that can cash out the wallet's currency, for an approved ID with a country.
	/// A service without a sales contract pays out on its own, and may open its own page to ask where the money goes. The
	/// server takes the money out of the wallet first, and puts it back if the payout fails. A service with a sales
	/// contract opens the contract, filled in with the amount. The amount can be at most what is available: the balance
	/// less the payment codes the user made that wait to be picked up, since the server still counts their money in the
	/// balance. The server tells the app no fees, limits or payout times.
	/// </remarks>
	public partial class SellEDalerViewModel : XmppViewModel
	{
		private readonly IAuthenticationService authenticationService = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
		private Balance? balance;
		private decimal pendingAmount;
		private string? pendingCurrency;
		private bool isLoading;
		private bool hasLoaded;
		private bool hasFailed;

		/// <summary>
		/// Creates the view model of Cash out.
		/// </summary>
		/// <param name="Args">The wallet's balance, if known.</param>
		public SellEDalerViewModel(EDalerBalanceNavigationArgs? Args)
			: base()
		{
			this.balance = Args?.Balance ?? ServiceRef.XmppService.CurrentEDalerBalance;
		}

		#region Properties

		/// <summary>
		/// The amount as the user typed it.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(AmountProblemText))]
		[NotifyPropertyChangedFor(nameof(HasAmountProblem))]
		[NotifyPropertyChangedFor(nameof(CashOutText))]
		[NotifyCanExecuteChangedFor(nameof(CashOutCommand))]
		private string? amountText;

		/// <summary>
		/// The payment service that pays out the money.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(SelectedServiceName))]
		[NotifyPropertyChangedFor(nameof(SelectedServiceLogoUrl))]
		[NotifyPropertyChangedFor(nameof(SelectedServiceLogoWidth))]
		[NotifyPropertyChangedFor(nameof(SelectedServiceLogoHeight))]
		[NotifyCanExecuteChangedFor(nameof(CashOutCommand))]
		private PaymentServiceItem? selectedService;

		/// <summary>
		/// Where cashing out has come.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsEntering))]
		[NotifyPropertyChangedFor(nameof(IsWaiting))]
		[NotifyPropertyChangedFor(nameof(IsDone))]
		[NotifyPropertyChangedFor(nameof(IsFailed))]
		[NotifyPropertyChangedFor(nameof(ShowsCashOutButton))]
		[NotifyCanExecuteChangedFor(nameof(CashOutCommand))]
		private TransferStep step = TransferStep.Entering;

		/// <summary>
		/// What was paid out, once the payout went through.
		/// </summary>
		[ObservableProperty]
		private string? doneText;

		/// <summary>
		/// Why the money couldn't be paid out.
		/// </summary>
		[ObservableProperty]
		private string? failedText;

		/// <summary>
		/// Why payment services can't be used, when the user's ID or account is the reason, or null.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsAccessProblem))]
		[NotifyPropertyChangedFor(nameof(ShowsGetId))]
		[NotifyPropertyChangedFor(nameof(GetIdText))]
		[NotifyPropertyChangedFor(nameof(ShowsFailed))]
		[NotifyPropertyChangedFor(nameof(ShowsCashOutButton))]
		[NotifyCanExecuteChangedFor(nameof(CashOutCommand))]
		private string? accessProblemText;

		/// <summary>
		/// If getting an ID solves the access problem.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsGetId))]
		[NotifyPropertyChangedFor(nameof(GetIdText))]
		private bool accessProblemNeedsId;

		/// <summary>
		/// The payment services that can cash out the wallet.
		/// </summary>
		public ObservableCollection<PaymentServiceItem> Services { get; } = [];

		/// <summary>
		/// The wallet's currency.
		/// </summary>
		public string Currency => this.balance?.Currency ?? string.Empty;

		/// <summary>
		/// The amount that can be cashed out: the balance less the payment codes waiting to be picked up.
		/// </summary>
		public decimal Available => WalletBalances.Available(this.balance?.Amount ?? 0, this.balance?.Currency, this.pendingAmount,
			this.pendingCurrency);

		/// <summary>
		/// The amount that can be cashed out, with its currency.
		/// </summary>
		public string AvailableText => AmountFormat.FormatWithCurrency(this.Available, this.Currency, LocalizationManager.Current.CurrentCulture);

		/// <summary>
		/// If the server reserves money for the wallet.
		/// </summary>
		public bool HasReserved => (this.balance?.Reserved ?? 0) > 0;

		/// <summary>
		/// The amount the server reserves, with its currency.
		/// </summary>
		public string ReservedText => AmountFormat.FormatWithCurrency(this.balance?.Reserved ?? 0, this.Currency, LocalizationManager.Current.CurrentCulture);

		/// <summary>
		/// If payment codes the user made wait to be picked up.
		/// </summary>
		public bool HasPending => this.pendingAmount > 0;

		/// <summary>
		/// The total of the payment codes waiting to be picked up, with its currency.
		/// </summary>
		public string PendingText => AmountFormat.FormatWithCurrency(this.pendingAmount,
			string.IsNullOrEmpty(this.pendingCurrency) ? this.Currency : this.pendingCurrency, LocalizationManager.Current.CurrentCulture);

		/// <summary>
		/// The number of decimals the amount may have: as many as the balance and the codes have, and at least two.
		/// </summary>
		public int MaxDecimals => AmountEntry.DecimalsFor(this.balance?.Amount ?? 0, this.pendingAmount);

		/// <summary>
		/// A zero amount, written as amounts are, shown in the empty amount field.
		/// </summary>
		public string AmountPlaceholder => AmountFormat.Format(0, LocalizationManager.Current.CurrentCulture);

		/// <summary>
		/// The amount, and what it is like. It may be at most what is available.
		/// </summary>
		public AmountCheck AmountCheck => AmountEntry.Check(this.AmountText, LocalizationManager.Current.CurrentCulture, this.Available, this.MaxDecimals);

		/// <summary>
		/// What is wrong with the amount, or null.
		/// </summary>
		public string? AmountProblemText => WalletTexts.AmountProblem(this.AmountCheck.Status, this.MaxDecimals, LocalizationManager.Current.CurrentCulture);

		/// <summary>
		/// If something is wrong with the amount.
		/// </summary>
		public bool HasAmountProblem => this.AmountCheck.HasProblem;

		/// <summary>
		/// The text of the main button, with the amount once it is valid.
		/// </summary>
		public string CashOutText => this.AmountCheck.IsValid
			? ServiceRef.Localizer[nameof(AppResources.WalletCashOutAmount),
				AmountFormat.FormatWithCurrency(this.AmountCheck.Amount, this.Currency, LocalizationManager.Current.CurrentCulture)].Value
			: ServiceRef.Localizer[nameof(AppResources.WalletCashOut)].Value;

		/// <summary>
		/// The name of the picked payment service.
		/// </summary>
		public string SelectedServiceName => this.SelectedService?.Name ?? string.Empty;

		/// <summary>
		/// The web address of the picked payment service's logo, or null or empty when it has none. The bank icon is shown
		/// then.
		/// </summary>
		public string? SelectedServiceLogoUrl => this.SelectedService?.LogoUrl;

		/// <summary>
		/// The width of the picked payment service's logo, in pixels, as the service declares it, or 0 when it doesn't.
		/// </summary>
		public int SelectedServiceLogoWidth => this.SelectedService?.LogoWidth ?? 0;

		/// <summary>
		/// The height of the picked payment service's logo, in pixels, as the service declares it, or 0 when it doesn't.
		/// </summary>
		public int SelectedServiceLogoHeight => this.SelectedService?.LogoHeight ?? 0;

		/// <summary>
		/// If there are other payment services to pick.
		/// </summary>
		public bool CanChangeService => this.Services.Count > 1;

		/// <summary>
		/// If the user enters the amount.
		/// </summary>
		public bool IsEntering => this.Step == TransferStep.Entering;

		/// <summary>
		/// If the payment service is paying out the money.
		/// </summary>
		public bool IsWaiting => this.Step == TransferStep.Waiting;

		/// <summary>
		/// If the money was paid out.
		/// </summary>
		public bool IsDone => this.Step == TransferStep.Done;

		/// <summary>
		/// If the money couldn't be paid out.
		/// </summary>
		public bool IsFailed => this.Step == TransferStep.Failed;

		/// <summary>
		/// If the page shows that payment services can't be used, because of the user's ID or account.
		/// </summary>
		public bool ShowsAccessProblem => this.AccessProblemText is not null;

		/// <summary>
		/// If the page offers to get an ID.
		/// </summary>
		public bool ShowsGetId => this.ShowsAccessProblem && this.AccessProblemNeedsId;

		/// <summary>
		/// The text of the action that opens where the user gets an ID, or null when an ID doesn't help.
		/// </summary>
		public string? GetIdText => this.ShowsGetId ? ServiceRef.Localizer[nameof(AppResources.ScanGetId)].Value : null;

		/// <summary>
		/// If the main button is shown: while entering the amount, with a payment service to pay out with.
		/// </summary>
		public bool ShowsCashOutButton => this.IsEntering && this.ShowsServices && !this.ShowsAccessProblem;

		/// <summary>
		/// If the money can be cashed out: a valid amount and a payment service, while connected.
		/// </summary>
		public bool CanCashOut => this.Step == TransferStep.Entering && this.IsConnected && this.AmountCheck.IsValid &&
			this.SelectedService is not null && !this.ShowsAccessProblem;

		/// <summary>
		/// What the list of payment services shows.
		/// </summary>
		public WalletLoadState ServicesState => WalletLoadStates.Evaluate(this.isLoading, this.hasLoaded, this.hasFailed, this.IsConnected,
			this.Services.Count);

		/// <summary>
		/// If the page shows that the payment services are loading.
		/// </summary>
		public bool ShowsLoading => this.ServicesState == WalletLoadState.Loading;

		/// <summary>
		/// If the page shows the amount and the payment service.
		/// </summary>
		public bool ShowsServices => this.ServicesState == WalletLoadState.Loaded;

		/// <summary>
		/// If the page shows that no payment service can cash out the wallet.
		/// </summary>
		public bool ShowsEmpty => this.ServicesState == WalletLoadState.Empty;

		/// <summary>
		/// If the page shows that the payment services couldn't be loaded.
		/// </summary>
		public bool ShowsFailed => this.ServicesState == WalletLoadState.Failed && !this.ShowsAccessProblem;

		/// <summary>
		/// If the page shows that the phone is offline.
		/// </summary>
		public bool ShowsOffline => this.ServicesState == WalletLoadState.Offline;

		#endregion

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();
			this.Load();
		}

		/// <inheritdoc/>
		protected override void OnPropertyChanged(PropertyChangedEventArgs Args)
		{
			base.OnPropertyChanged(Args);

			if (Args.PropertyName == nameof(this.IsConnected))
			{
				this.NotifyState();
				this.CashOutCommand.NotifyCanExecuteChanged();

				if (this.IsConnected && this.hasFailed && !this.isLoading)
					this.Load();
			}
		}

		#region Commands

		/// <summary>
		/// Cashes out the amount, after the user confirms it's them, and waits for the payment service to report.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false, CanExecute = nameof(CanCashOut))]
		private async Task CashOutAsync()
		{
			PaymentServiceItem? Service = this.SelectedService;
			AmountCheck Check = this.AmountCheck;

			if (Service?.Provider is not ISellEDalerServiceProvider Provider || !Check.IsValid)
				return;

			PaymentTransaction Transaction;

			try
			{
				// The user confirms a sales contract when signing it.
				if (Service.UsesContract)
				{
					await this.SellWithContractAsync(Provider, Check.Amount);
					return;
				}

				// The prompt shows the amount and the service, so the user sees what they confirm.
				string Details = ServiceRef.Localizer[nameof(AppResources.WalletConfirmCashOut),
					AmountFormat.FormatWithCurrency(Check.Amount, this.Currency, LocalizationManager.Current.CurrentCulture), Service.Name].Value;

				if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.SendPayment, true, Details))
					return;

				this.Step = TransferStep.Waiting;

				// The payment service only accepts currency codes in capitals.
				Transaction = await ServiceRef.XmppService.InitiateSellEDaler(Provider.Id, Provider.Type, Check.Amount,
					this.Currency.ToUpperInvariant());
			}
			catch (Exception Ex)
			{
				await this.ShowRequestFailedAsync(Ex);
				return;
			}

			try
			{
				decimal? Paid = await Transaction.Wait();

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.DoneText = ServiceRef.Localizer[nameof(AppResources.WalletCashedOut),
						AmountFormat.FormatWithCurrency(Paid ?? Check.Amount, this.Currency, LocalizationManager.Current.CurrentCulture)].Value;
					this.Step = TransferStep.Done;
				});
			}
			catch (Exception Ex)
			{
				// The payment service's own reason, such as too little money.
				ServiceRef.LogService.LogException(Ex);
				await this.ShowFailedAsync(FailureText(Ex));
			}
		}

		/// <summary>
		/// Opens the calculator, to work out the amount.
		/// </summary>
		[RelayCommand]
		private async Task OpenCalculatorAsync()
		{
			try
			{
				CalculatorNavigationArgs Args = new(this, nameof(this.AmountText));
				await ServiceRef.NavigationService.GoToAsync(nameof(CalculatorPage), Args, BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletCalculatorNotOpenedTitle)]);
			}
		}

		/// <summary>
		/// Lets the user pick another payment service to pay out with.
		/// </summary>
		[RelayCommand]
		private async Task ChangeServiceAsync()
		{
			try
			{
				IServiceProvider[] Providers = [.. this.Services.Select(Row => Row.Provider)];
				ServiceProvidersNavigationArgs Args = new(Providers, ServiceRef.Localizer[nameof(AppResources.WalletPayOutTo)].Value,
					ServiceRef.Localizer[nameof(AppResources.WalletPayOutPick)].Value);

				await ServiceRef.NavigationService.GoToAsync(nameof(ServiceProvidersPage), Args, BackMethod.Pop);

				if (Args.ServiceProvider is null)
					return;

				IServiceProvider? Picked = await Args.ServiceProvider.Task;
				PaymentServiceItem? PickedRow = this.Services.FirstOrDefault(Row => ReferenceEquals(Row.Provider, Picked));

				if (PickedRow is not null)
					this.SelectedService = PickedRow;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletServiceNotChangedTitle)]);
			}
		}

		/// <summary>
		/// Loads the payment services again, after it failed.
		/// </summary>
		[RelayCommand]
		private void Reload()
		{
			this.Load();
		}

		/// <summary>
		/// Opens where the user gets, renews or follows their ID, when payment services need one.
		/// </summary>
		[RelayCommand]
		private async Task GetIdAsync()
		{
			try
			{
				await ServiceRef.IdentityApplicationGateService.OpenIdApplicationAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletIdNotOpenedTitle)]);
			}
		}

		/// <summary>
		/// Lets the user change the amount and try again, after the payout failed.
		/// </summary>
		[RelayCommand]
		private void TryAgain()
		{
			this.Step = TransferStep.Entering;
		}

		/// <summary>
		/// Goes back to the wallet, after the money was paid out.
		/// </summary>
		[RelayCommand]
		private async Task DoneAsync()
		{
			try
			{
				await ServiceRef.NavigationService.PopToRootAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		#endregion

		#region Loading

		/// <summary>
		/// Opens a payment service's sales contract, filled in with the wallet's currency and the amount. The contract asks
		/// the service for its terms once it has opened, and fills them in before the user can go on. The money is paid out
		/// when the signed contract is carried out.
		/// </summary>
		/// <param name="Provider">The payment service.</param>
		/// <param name="Amount">The amount to cash out.</param>
		private async Task SellWithContractAsync(ISellEDalerServiceProvider Provider, decimal Amount)
		{
			CreationAttributesEventArgs Attributes = await ServiceRef.XmppService.GetNeuroFeatureCreationAttributes();
			Dictionary<CaseInsensitiveString, object> Parameters = new()
			{
				{ "Visibility", "CreatorAndParts" },
				{ "Role", "Seller" },
				{ "Currency", this.balance?.Currency ?? Attributes.Currency },
				{ "Amount", Amount },
				{ "TrustProvider", Attributes.TrustProviderId }
			};

			ContractOpenOptions Options = new()
			{
				ParameterValues = Parameters,
				ServiceTerms = Cancel => GetSellTermsAsync(Provider, Cancel)
			};

			await ServiceRef.ContractOrchestratorService.OpenContractAsync(Provider.SellEDalerTemplateContractId, Options);
		}

		/// <summary>
		/// Asks a payment service for its terms for a sales contract, and waits for them. The service has a time limit to
		/// answer or open a page for the user; once a page is open, the user takes the time they need.
		/// </summary>
		/// <param name="Provider">The payment service.</param>
		/// <param name="Cancel">Stops waiting when the user leaves.</param>
		/// <returns>The service's offers.</returns>
		private static async Task<IDictionary<CaseInsensitiveString, object>[]> GetSellTermsAsync(ISellEDalerServiceProvider Provider,
			CancellationToken Cancel)
		{
			// Nothing is asked of the service once the user has left.
			Cancel.ThrowIfCancellationRequested();

			OptionsTransaction Transaction = await ServiceRef.XmppService.InitiateSellEDalerGetOptions(Provider.Id, Provider.Type);
			return await Transaction.WaitAsync(Constants.Timeouts.GenericRequest, Cancel);
		}

		/// <summary>
		/// Shows why the server turned down a request. A reason about the user's ID or account is shown on the page, with a
		/// way to get an ID when that helps. Other reasons are shown as the payout that couldn't be made, and an unknown
		/// reason is also shown as an error message.
		/// </summary>
		/// <param name="Ex">The error.</param>
		private async Task ShowRequestFailedAsync(Exception Ex)
		{
			ServiceRef.LogService.LogException(Ex);

			PaymentProblem Problem = WalletTexts.ProblemOf(Ex, PaymentContext.Service);

			if (PaymentProblems.IsAccessProblem(Problem))
			{
				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.AccessProblemNeedsId = PaymentProblems.NeedsId(Problem);
					this.AccessProblemText = WalletTexts.Problem(Problem);
					this.Step = TransferStep.Entering;
				});
				return;
			}

			string? Reason = FailureText(Ex);
			await this.ShowFailedAsync(Reason);

			if (Reason is null)
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletCashOutFailedTitle)]);
		}

		/// <summary>
		/// Shows that the money couldn't be paid out.
		/// </summary>
		/// <param name="Reason">Why, in plain words, or null when it isn't known.</param>
		private Task ShowFailedAsync(string? Reason)
		{
			return MainThread.InvokeOnMainThreadAsync(() =>
			{
				this.FailedText = Reason ?? ServiceRef.Localizer[nameof(AppResources.WalletCashOutFailed)].Value;
				this.Step = TransferStep.Failed;
			});
		}

		/// <summary>
		/// Says why the money couldn't be paid out: in plain words when the reason is known, else in the payment service's
		/// own words.
		/// </summary>
		/// <param name="Ex">The error.</param>
		/// <returns>The text, or null when there is no reason to show.</returns>
		private static string? FailureText(Exception Ex)
		{
			string? Reason = WalletTexts.Problem(WalletTexts.ProblemOf(Ex, PaymentContext.Service));
			if (Reason is not null)
				return Reason;

			string? ServerText = WalletTexts.ServerTextOf(Ex);
			return ServerText is null ? null : ServiceRef.Localizer[nameof(AppResources.WalletCashOutFailedBecause), ServerText].Value;
		}

		/// <summary>
		/// Adds up the payment codes that still wait to be picked up. A code that has expired can't be used any more, so its
		/// money is no longer promised, even while the phone still lists the code.
		/// </summary>
		/// <param name="Payments">The payment codes the phone keeps.</param>
		/// <param name="Currency">The wallet's currency.</param>
		/// <returns>The total.</returns>
		private static decimal WaitingTotal(EDaler.PendingPayment[] Payments, string? Currency)
		{
			IEnumerable<PendingCode> Codes = Payments.Select(Payment => new PendingCode(Payment.Amount, Payment.Currency?.Value, Payment.Expires));
			return WalletBalances.WaitingTotal(Codes, Currency, DateTime.Now);
		}

		/// <summary>
		/// Gives the calculator the amount in the form it reads, and other properties as they are.
		/// </summary>
		/// <param name="PropertyName">Name of property.</param>
		/// <returns>Property value.</returns>
		public override object? GetValue(string PropertyName)
		{
			if (PropertyName == nameof(this.AmountText))
				return AmountEntry.ForCalculator(this.AmountText, LocalizationManager.Current.CurrentCulture);

			return base.GetValue(PropertyName);
		}

		/// <summary>
		/// Puts the calculator's result in the amount field, written in the phone's language, and sets other properties as
		/// they are.
		/// </summary>
		/// <param name="PropertyName">Name of property.</param>
		/// <param name="Value">The value.</param>
		public override void SetValue(string PropertyName, object? Value)
		{
			if (PropertyName == nameof(this.AmountText))
				this.AmountText = AmountEntry.FromCalculator(Value?.ToString(), LocalizationManager.Current.CurrentCulture);
			else
				base.SetValue(PropertyName, Value);
		}

		/// <summary>
		/// Loads the balance, the payment codes waiting to be picked up, and the payment services.
		/// </summary>
		private void Load()
		{
			this.isLoading = true;
			this.NotifyState();

			_ = this.LoadAsync();
		}

		/// <summary>
		/// Loads the balance, the payment codes and the payment services from the server, shows them, and picks the first
		/// service.
		/// </summary>
		private async Task LoadAsync()
		{
			try
			{
				if (!await ServiceRef.XmppService.WaitForConnectedState(Constants.Timeouts.XmppConnect))
					throw new TimeoutException();

				Balance Balance = await ServiceRef.XmppService.GetEDalerBalance();
				(decimal _, string PendingCurrency, EDaler.PendingPayment[] Payments) = await ServiceRef.XmppService.GetPendingEDalerPayments();
				decimal PendingAmount = WaitingTotal(Payments, Balance.Currency);
				ISellEDalerServiceProvider[] Providers = await ServiceRef.XmppService.GetServiceProvidersForSellingEDalerAsync();

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.balance = Balance;
					this.pendingAmount = PendingAmount;
					this.pendingCurrency = PendingCurrency;
					this.AccessProblemText = null;
					this.Services.Clear();

					foreach (ISellEDalerServiceProvider Provider in Providers)
						this.Services.Add(new PaymentServiceItem(Provider, Provider.SellEDalerTemplateContractId));

					this.SelectedService = this.Services.FirstOrDefault();
					this.isLoading = false;
					this.hasLoaded = true;
					this.hasFailed = false;

					this.NotifyAmounts();
					this.NotifyState();
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);

				// The user's ID or account is shown as its own state, and an unknown reason as an error message. A timeout
				// while offline shows as offline.
				PaymentProblem Problem = WalletTexts.ProblemOf(Ex, PaymentContext.Service);
				bool AccessProblem = PaymentProblems.IsAccessProblem(Problem);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (AccessProblem)
					{
						this.AccessProblemNeedsId = PaymentProblems.NeedsId(Problem);
						this.AccessProblemText = WalletTexts.Problem(Problem);
					}

					this.isLoading = false;
					this.hasFailed = true;
					this.NotifyState();
				});

				if (!AccessProblem && Ex is not TimeoutException)
					await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletServicesNotLoadedTitle)]);
			}
		}

		/// <summary>
		/// Tells the page that the amounts and the amount check may have changed.
		/// </summary>
		private void NotifyAmounts()
		{
			this.OnPropertyChanged(nameof(this.Currency));
			this.OnPropertyChanged(nameof(this.Available));
			this.OnPropertyChanged(nameof(this.AvailableText));
			this.OnPropertyChanged(nameof(this.HasReserved));
			this.OnPropertyChanged(nameof(this.ReservedText));
			this.OnPropertyChanged(nameof(this.HasPending));
			this.OnPropertyChanged(nameof(this.PendingText));
			this.OnPropertyChanged(nameof(this.CanChangeService));
			this.OnPropertyChanged(nameof(this.AmountProblemText));
			this.OnPropertyChanged(nameof(this.HasAmountProblem));
			this.OnPropertyChanged(nameof(this.CashOutText));
			this.CashOutCommand.NotifyCanExecuteChanged();
		}

		/// <summary>
		/// Tells the page that the state of the list of payment services may have changed.
		/// </summary>
		private void NotifyState()
		{
			this.OnPropertyChanged(nameof(this.ServicesState));
			this.OnPropertyChanged(nameof(this.ShowsLoading));
			this.OnPropertyChanged(nameof(this.ShowsServices));
			this.OnPropertyChanged(nameof(this.ShowsEmpty));
			this.OnPropertyChanged(nameof(this.ShowsFailed));
			this.OnPropertyChanged(nameof(this.ShowsOffline));
			this.OnPropertyChanged(nameof(this.ShowsCashOutButton));
		}

		#endregion
	}
}
