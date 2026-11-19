using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Wallet.PaymentReceipt
{
	/// <summary>
	/// The receipt shown after the user paid someone.
	/// </summary>
	[XamlCompilation(XamlCompilationOptions.Compile)]
	public partial class PaymentReceiptPage
	{
		/// <summary>
		/// Creates the receipt, with the payment from the navigation arguments.
		/// </summary>
		public PaymentReceiptPage()
		{
			this.ContentPageModel = new PaymentReceiptViewModel(ServiceRef.NavigationService.PopLatestArgs<PaymentReceiptNavigationArgs>());
			this.InitializeComponent();
		}
	}
}
