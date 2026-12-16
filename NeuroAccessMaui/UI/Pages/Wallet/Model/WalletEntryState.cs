namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// What a payment in the wallet's history is: one waiting to be picked up, or money that came in or went out.
	/// </summary>
	public enum WalletEntryState
	{
		/// <summary>
		/// A payment the user made that the recipient has not picked up yet. The money is reserved in the wallet.
		/// </summary>
		Waiting,

		/// <summary>
		/// A payment the user made that was not picked up in time. The reserved money goes back to the wallet.
		/// </summary>
		Expired,

		/// <summary>
		/// Money that came into the wallet.
		/// </summary>
		Received,

		/// <summary>
		/// Money that went out of the wallet.
		/// </summary>
		Sent,

		/// <summary>
		/// An event that did not change the balance.
		/// </summary>
		Unchanged
	}
}
