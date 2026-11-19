using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Wallet.AddMoney
{
	/// <summary>
	/// Add money: the user picks a payment service the server offers for the wallet, or asks someone to pay.
	/// </summary>
	[XamlCompilation(XamlCompilationOptions.Compile)]
	public partial class AddMoneyPage
	{
		/// <summary>
		/// Creates the Add money page, with the wallet's balance from the navigation arguments.
		/// </summary>
		public AddMoneyPage()
		{
			this.ContentPageModel = new AddMoneyViewModel(ServiceRef.NavigationService.PopLatestArgs<EDalerBalanceNavigationArgs>());
			this.InitializeComponent();
		}
	}
}
