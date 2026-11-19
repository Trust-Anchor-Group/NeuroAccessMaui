namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// Why the server or a payment service turned down a request about money.
	/// </summary>
	public enum PaymentProblem
	{
		/// <summary>
		/// A reason the app doesn't know.
		/// </summary>
		Unknown,

		/// <summary>
		/// The user has no approved ID, which payment services need.
		/// </summary>
		NoApprovedId,

		/// <summary>
		/// The user's approved ID has no country, which payment services need.
		/// </summary>
		IdLacksCountry,

		/// <summary>
		/// The user's account has been disabled.
		/// </summary>
		AccountDisabled,

		/// <summary>
		/// The payment code has expired.
		/// </summary>
		Expired,

		/// <summary>
		/// The payment code has already been used.
		/// </summary>
		AlreadyUsed,

		/// <summary>
		/// The wallet that pays doesn't have enough money.
		/// </summary>
		NotEnoughMoney,

		/// <summary>
		/// The payment was cancelled on the payment service's page.
		/// </summary>
		Cancelled
	}
}
