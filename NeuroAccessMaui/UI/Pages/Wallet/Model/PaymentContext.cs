namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// What the user was doing when the server or a payment service turned down a request. It decides which reasons fit.
	/// </summary>
	public enum PaymentContext
	{
		/// <summary>
		/// Adding money or cashing out with a payment service, or listing the services.
		/// </summary>
		Service,

		/// <summary>
		/// Sending money to someone.
		/// </summary>
		Send,

		/// <summary>
		/// Accepting a payment code, or sending one of the user's own codes again.
		/// </summary>
		Code
	}
}
