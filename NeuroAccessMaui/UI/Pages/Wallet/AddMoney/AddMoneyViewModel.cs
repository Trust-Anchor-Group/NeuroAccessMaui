using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDaler;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.Services.Wallet;
using NeuroAccessMaui.UI.Pages.Wallet.BuyEDaler;
using NeuroAccessMaui.UI.Pages.Wallet.Model;
using NeuroAccessMaui.UI.Pages.Wallet.RequestPayment;
using NeuroFeatures.EventArguments;
using Waher.Persistence;

namespace NeuroAccessMaui.UI.Pages.Wallet.AddMoney
{
	/// <summary>
	/// View model of Add money: the payment services the server offers for the wallet, and asking someone to pay.
	/// </summary>
	/// <remarks>
	/// A service without a purchase contract takes the payment on its own page, after the user enters an amount on
	/// <see cref="BuyEDalerPage"/>. A service with a purchase contract opens the contract, where the user fills in the
	/// amount and signs, and the money arrives when the contract is carried out. The server lists the services only for an
	/// approved ID with a country; without one, the page says so and offers to get an ID.
	/// </remarks>
	public partial class AddMoneyViewModel : XmppViewModel
	{
		private Balance? balance;
		private bool isLoading;
		private bool hasLoaded;
		private bool hasFailed;

		/// <summary>
		/// Creates the view model of Add money.
		/// </summary>
		/// <param name="Args">The wallet's balance, if known.</param>
		public AddMoneyViewModel(EDalerBalanceNavigationArgs? Args)
			: base()
		{
			this.balance = Args?.Balance ?? ServiceRef.XmppService.CurrentEDalerBalance;
		}

		/// <summary>
		/// Why payment services can't be used, when the user's ID or account is the reason, or null.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsAccessProblem))]
		[NotifyPropertyChangedFor(nameof(ShowsGetId))]
		[NotifyPropertyChangedFor(nameof(GetIdText))]
		private string? accessProblemText;

		/// <summary>
		/// If getting an ID solves the access problem.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsGetId))]
		[NotifyPropertyChangedFor(nameof(GetIdText))]
		private bool accessProblemNeedsId;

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
		/// The payment services that can add money to the wallet.
		/// </summary>
		public ObservableCollection<PaymentServiceItem> Services { get; } = [];

		/// <summary>
		/// The wallet's balance, with its currency, or an empty string before it is known.
		/// </summary>
		public string BalanceText => this.balance is null ? string.Empty :
			AmountFormat.FormatWithCurrency(this.balance.Amount, this.balance.Currency, LocalizationManager.Current.CurrentCulture);

		/// <summary>
		/// If the balance is known.
		/// </summary>
		public bool HasBalance => this.balance is not null;

		/// <summary>
		/// What the list of payment services shows.
		/// </summary>
		public WalletLoadState ServicesState => WalletLoadStates.Evaluate(this.isLoading, this.hasLoaded, this.hasFailed, this.IsConnected,
			this.Services.Count);

		/// <summary>
		/// If the list shows that it is loading.
		/// </summary>
		public bool ShowsLoading => this.ServicesState == WalletLoadState.Loading;

		/// <summary>
		/// If the list shows the payment services.
		/// </summary>
		public bool ShowsServices => this.ServicesState == WalletLoadState.Loaded;

		/// <summary>
		/// If the list shows that no payment service can add money to the wallet.
		/// </summary>
		public bool ShowsEmpty => this.ServicesState == WalletLoadState.Empty;

		/// <summary>
		/// If the list shows that the services couldn't be loaded.
		/// </summary>
		public bool ShowsFailed => this.ServicesState == WalletLoadState.Failed && !this.ShowsAccessProblem;

		/// <summary>
		/// If the list shows that the phone is offline.
		/// </summary>
		public bool ShowsOffline => this.ServicesState == WalletLoadState.Offline;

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

				if (this.IsConnected && this.hasFailed && !this.isLoading)
					this.Load();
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
		/// Adds money with a payment service: on the amount page for a service that takes the payment on its own page, or
		/// through a purchase contract.
		/// </summary>
		/// <param name="Item">The payment service.</param>
		[RelayCommand]
		private async Task SelectServiceAsync(PaymentServiceItem? Item)
		{
			if (Item?.Provider is not IBuyEDalerServiceProvider Provider)
				return;

			try
			{
				if (Item.UsesContract)
					await BuyWithContractAsync(Provider, this.balance);
				else
				{
					await ServiceRef.NavigationService.GoToAsync(nameof(BuyEDalerPage), new BuyEDalerNavigationArgs(Provider, this.balance),
						BackMethod.Pop);
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);

				// The reason in plain words when it is known, else in the server's own words.
				string? Reason = WalletTexts.Problem(WalletTexts.ProblemOf(Ex, PaymentContext.Service)) ?? WalletTexts.ServerTextOf(Ex);
				if (Reason is null)
					await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletAddCreditsNotStartedTitle)]);
				else
				{
					await ServiceRef.AlertService.ShowErrorAsync(ServiceRef.Localizer[nameof(AppResources.AlertWalletAddCreditsNotStartedTitle)], Reason,
						SupportDetails: AlertRules.SupportText(Ex));
				}
			}
		}

		/// <summary>
		/// Lets the user make a code or link that someone can pay. It works offline.
		/// </summary>
		[RelayCommand]
		private async Task AskSomeoneAsync()
		{
			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(RequestPaymentPage), new EDalerBalanceNavigationArgs(this.balance), BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletRequestNotStartedTitle)]);
			}
		}

		/// <summary>
		/// Opens a payment service's purchase contract, filled in with the wallet's currency. The contract asks the service
		/// for its terms once it has opened, and fills them in before the user can go on. The money arrives when the signed
		/// contract is carried out.
		/// </summary>
		/// <param name="Provider">The payment service.</param>
		/// <param name="Balance">The wallet's balance, if known.</param>
		private static async Task BuyWithContractAsync(IBuyEDalerServiceProvider Provider, Balance? Balance)
		{
			CreationAttributesEventArgs Attributes = await ServiceRef.XmppService.GetNeuroFeatureCreationAttributes();
			Dictionary<CaseInsensitiveString, object> Parameters = new()
			{
				{ "Visibility", "CreatorAndParts" },
				{ "Role", "Buyer" },
				{ "Currency", Balance?.Currency ?? Attributes.Currency },
				{ "TrustProvider", Attributes.TrustProviderId }
			};

			ContractOpenOptions Options = new()
			{
				ParameterValues = Parameters,
				ServiceTerms = Cancel => GetBuyTermsAsync(Provider, Cancel)
			};

			await ServiceRef.ContractOrchestratorService.OpenContractAsync(Provider.BuyEDalerTemplateContractId, Options);
		}

		/// <summary>
		/// Asks a payment service for its terms for a purchase contract, and waits for them. The service has a time limit
		/// to answer or open a page for the user; once a page is open, the user takes the time they need.
		/// </summary>
		/// <param name="Provider">The payment service.</param>
		/// <param name="Cancel">Stops waiting when the user leaves.</param>
		/// <returns>The service's offers.</returns>
		private static async Task<IDictionary<CaseInsensitiveString, object>[]> GetBuyTermsAsync(IBuyEDalerServiceProvider Provider,
			CancellationToken Cancel)
		{
			// Nothing is asked of the service once the user has left.
			Cancel.ThrowIfCancellationRequested();

			OptionsTransaction Transaction = await ServiceRef.XmppService.InitiateBuyEDalerGetOptions(Provider.Id, Provider.Type);
			return await Transaction.WaitAsync(Constants.Timeouts.GenericRequest, Cancel);
		}

		/// <summary>
		/// Loads the balance and the payment services.
		/// </summary>
		private void Load()
		{
			this.isLoading = true;
			this.NotifyState();

			_ = this.LoadAsync();
		}

		/// <summary>
		/// Loads the balance and the payment services from the server, and shows them.
		/// </summary>
		private async Task LoadAsync()
		{
			try
			{
				if (!await ServiceRef.XmppService.WaitForConnectedState(Constants.Timeouts.XmppConnect))
					throw new TimeoutException();

				Balance Balance = ServiceRef.XmppService.CurrentEDalerBalance ?? await ServiceRef.XmppService.GetEDalerBalance();
				IBuyEDalerServiceProvider[] Providers = await ServiceRef.XmppService.GetServiceProvidersForBuyingEDalerAsync();

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.balance = Balance;
					this.AccessProblemText = null;
					this.Services.Clear();

					foreach (IBuyEDalerServiceProvider Provider in Providers)
						this.Services.Add(new PaymentServiceItem(Provider, Provider.BuyEDalerTemplateContractId));

					this.isLoading = false;
					this.hasLoaded = true;
					this.hasFailed = false;
					this.OnPropertyChanged(nameof(this.BalanceText));
					this.OnPropertyChanged(nameof(this.HasBalance));
					this.NotifyState();
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);

				// The user's ID or account is shown as its own state, and an unknown reason as an error message. A timeout
				// while offline shows as offline.
				PaymentProblem Problem = WalletTexts.ProblemOf(Ex, PaymentContext.Service);
				bool IsAccessProblem = PaymentProblems.IsAccessProblem(Problem);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (IsAccessProblem)
					{
						this.AccessProblemNeedsId = PaymentProblems.NeedsId(Problem);
						this.AccessProblemText = WalletTexts.Problem(Problem);
					}

					this.isLoading = false;
					this.hasFailed = true;
					this.NotifyState();
				});

				if (!IsAccessProblem && Ex is not TimeoutException)
					await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertWalletServicesNotLoadedTitle)]);
			}
		}

		/// <summary>
		/// Tells the page that the list's state may have changed.
		/// </summary>
		private void NotifyState()
		{
			this.OnPropertyChanged(nameof(this.ServicesState));
			this.OnPropertyChanged(nameof(this.ShowsLoading));
			this.OnPropertyChanged(nameof(this.ShowsServices));
			this.OnPropertyChanged(nameof(this.ShowsEmpty));
			this.OnPropertyChanged(nameof(this.ShowsFailed));
			this.OnPropertyChanged(nameof(this.ShowsOffline));
		}
	}
}
