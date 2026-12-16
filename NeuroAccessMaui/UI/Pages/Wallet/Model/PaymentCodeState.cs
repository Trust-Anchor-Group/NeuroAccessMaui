namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// If a payment code someone gave the user can be accepted now.
	/// </summary>
	public enum PaymentCodeState
	{
		/// <summary>
		/// The code can be accepted.
		/// </summary>
		Ready,

		/// <summary>
		/// The code is too old to be accepted.
		/// </summary>
		Expired,

		/// <summary>
		/// The code is valid, but the phone is not connected. Accepting sends the code to the server, which moves the money.
		/// </summary>
		Offline
	}
}
