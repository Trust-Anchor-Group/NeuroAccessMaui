using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Wallet.SellEDaler
{
	/// <summary>
	/// Cash out: the user moves money out of the wallet through a payment service.
	/// </summary>
	[XamlCompilation(XamlCompilationOptions.Compile)]
	public partial class SellEDalerPage
	{
		/// <summary>
		/// Creates the Cash out page, with the wallet's balance from the navigation arguments.
		/// </summary>
		public SellEDalerPage()
		{
			this.ContentPageModel = new SellEDalerViewModel(ServiceRef.NavigationService.PopLatestArgs<EDalerBalanceNavigationArgs>());
			this.InitializeComponent();
		}
	}
}
