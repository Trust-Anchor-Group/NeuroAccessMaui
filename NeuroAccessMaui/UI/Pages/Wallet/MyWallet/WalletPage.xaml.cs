using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Wallet.MyWallet
{
	/// <summary>
	/// The Wallet tab: the balance and what can be done with it, the tokens, and the latest payments. It can also be
	/// opened as a page of its own, with a back button.
	/// </summary>
	public partial class WalletPage
	{
		/// <summary>
		/// Creates the Wallet page.
		/// </summary>
		/// <param name="ViewModel">The page's view model.</param>
		public WalletPage(WalletViewModel ViewModel)
		{
			this.BindingContext = ViewModel;
			this.InitializeComponent();
			ActionTile.ArrangeGrid(this.ActionGrid, this.WordProbe);
		}
	}
}
