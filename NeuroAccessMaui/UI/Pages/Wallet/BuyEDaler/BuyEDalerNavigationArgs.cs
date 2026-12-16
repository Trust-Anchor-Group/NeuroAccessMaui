using EDaler;
using NeuroAccessMaui.Services.UI;

namespace NeuroAccessMaui.UI.Pages.Wallet.BuyEDaler
{
	/// <summary>
	/// Navigation arguments of the amount page of Add money: the payment service the user picked, and the wallet's balance.
	/// </summary>
	public class BuyEDalerNavigationArgs : NavigationArgs
	{
		/// <summary>
		/// Creates empty arguments, as required by the navigation service.
		/// </summary>
		public BuyEDalerNavigationArgs()
		{
		}

		/// <summary>
		/// Creates arguments for adding money with a payment service.
		/// </summary>
		/// <param name="ServiceProvider">The payment service. It takes the payment on its own page, without a contract.</param>
		/// <param name="Balance">The wallet's balance, if known.</param>
		public BuyEDalerNavigationArgs(IBuyEDalerServiceProvider ServiceProvider, Balance? Balance)
		{
			this.ServiceProvider = ServiceProvider;
			this.Balance = Balance;
		}

		/// <summary>
		/// The payment service.
		/// </summary>
		public IBuyEDalerServiceProvider? ServiceProvider { get; }

		/// <summary>
		/// The wallet's balance, if known.
		/// </summary>
		public Balance? Balance { get; }
	}
}
