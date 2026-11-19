namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// What a list in the wallet shows while it is loaded from the server: the payments in the history, or the payment
	/// services that add money or cash out.
	/// </summary>
	public enum WalletLoadState
	{
		/// <summary>
		/// The list is being loaded.
		/// </summary>
		Loading,

		/// <summary>
		/// The list has items to show.
		/// </summary>
		Loaded,

		/// <summary>
		/// The list was loaded, and has no items.
		/// </summary>
		Empty,

		/// <summary>
		/// The list could not be loaded.
		/// </summary>
		Failed,

		/// <summary>
		/// The list could not be loaded, since the phone is not connected.
		/// </summary>
		Offline
	}
}
