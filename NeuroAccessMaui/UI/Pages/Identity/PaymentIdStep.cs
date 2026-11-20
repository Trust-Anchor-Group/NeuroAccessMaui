namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// What the send page does when the user pays: pay, or first ask the recipient for their ID, which the app needs to
	/// encrypt the message.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. Chosen by <see cref="IdRequestRules.PaymentStepFor"/>.
	/// </remarks>
	public enum PaymentIdStep
	{
		/// <summary>
		/// Pay now: the message is not encrypted, or the app can read the recipient's ID.
		/// </summary>
		Pay,

		/// <summary>
		/// Stop, and offer to ask the recipient for their ID. Nothing is paid.
		/// </summary>
		AskForRecipientId,

		/// <summary>
		/// Stop, and say that the message can't be encrypted: it is to be encrypted, but the payment doesn't go to an ID, so
		/// the app has no key to encrypt it with. Nothing is paid, and the message is never sent in clear.
		/// </summary>
		CantEncrypt
	}
}
