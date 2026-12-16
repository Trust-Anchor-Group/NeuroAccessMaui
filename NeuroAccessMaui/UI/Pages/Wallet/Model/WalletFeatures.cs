namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// Switches for wallet features that are turned off for now. The pages and code of a feature that is off are kept;
	/// only the ways to reach it are hidden, so it can be turned on again here.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class WalletFeatures
	{
		/// <summary>
		/// If Cash out can be reached: selling eDaler, which pays the wallet's credits out through a payment service.
		/// </summary>
		/// <remarks>
		/// It is off because the app's provider isn't a bank, so it doesn't pay credits out for now. While it is off, the Cash
		/// out tile on the Wallet tab is hidden, the other tiles close the gap, and the tile's command does nothing. The Cash
		/// out page and its view model are kept. No scanned code or link opens Cash out. The texts WalletExplanation,
		/// WalletReservedExplanation and WalletPendingInfo don't mention cashing out while it is off, so give them that back
		/// when it is turned on.
		/// </remarks>
		public static bool IsCashOutEnabled => false;
	}
}
