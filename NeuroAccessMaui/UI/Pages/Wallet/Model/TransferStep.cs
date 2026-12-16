namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// Where adding money or cashing out through a payment service has come.
	/// </summary>
	public enum TransferStep
	{
		/// <summary>
		/// The user enters the amount.
		/// </summary>
		Entering,

		/// <summary>
		/// The payment service is handling the payment. It may have opened its own page.
		/// </summary>
		Waiting,

		/// <summary>
		/// The payment service reported that the money was moved.
		/// </summary>
		Done,

		/// <summary>
		/// The payment service reported an error, or the request could not be sent.
		/// </summary>
		Failed
	}
}
