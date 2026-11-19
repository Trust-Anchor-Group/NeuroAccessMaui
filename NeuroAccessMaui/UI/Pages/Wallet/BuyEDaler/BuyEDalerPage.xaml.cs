using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Wallet.BuyEDaler
{
	/// <summary>
	/// The amount page of Add money: the user enters how much to add with the payment service picked on Add money.
	/// </summary>
	[XamlCompilation(XamlCompilationOptions.Compile)]
	public partial class BuyEDalerPage
	{
		/// <summary>
		/// Creates the amount page, with the payment service from the navigation arguments.
		/// </summary>
		public BuyEDalerPage()
		{
			this.ContentPageModel = new BuyEDalerViewModel(ServiceRef.NavigationService.PopLatestArgs<BuyEDalerNavigationArgs>());
			this.InitializeComponent();
		}
	}
}
