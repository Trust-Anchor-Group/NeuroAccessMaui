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
	public partial class AddMoneyViewModel : PaymentServicesViewModel
	{
		private Balance? balance;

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
		/// The wallet's balance, with its currency, or an empty string before it is known.
		/// </summary>
		public string BalanceText => this.balance is null ? string.Empty :
			AmountFormat.FormatWithCurrency(this.balance.Amount, this.balance.Currency, LocalizationManager.Current.CurrentCulture);

		/// <summary>
		/// If the balance is known.
		/// </summary>
		public bool HasBalance => this.balance is not null;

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

		/// <inheritdoc/>
		protected override async Task LoadServicesAsync()
		{
			Balance Balance = ServiceRef.XmppService.CurrentEDalerBalance ?? await ServiceRef.XmppService.GetEDalerBalance();
			IBuyEDalerServiceProvider[] Providers = await ServiceRef.XmppService.GetServiceProvidersForBuyingEDalerAsync();

			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				this.balance = Balance;
				this.AccessProblemText = null;
				this.Services.Clear();

				foreach (IBuyEDalerServiceProvider Provider in Providers)
					this.Services.Add(new PaymentServiceItem(Provider, Provider.BuyEDalerTemplateContractId));

				this.OnPropertyChanged(nameof(this.BalanceText));
				this.OnPropertyChanged(nameof(this.HasBalance));
			});
		}
	}
}
