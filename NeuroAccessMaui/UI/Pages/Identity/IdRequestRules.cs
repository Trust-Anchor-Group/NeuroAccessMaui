namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// Decides how the app asks the user before it asks someone to show their ID, and what the send page does when it needs
	/// a payment's recipient's ID.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// <para>
	/// Asking someone for their ID is a different act from sharing the user's ID (<see cref="OwnIdActions.ShareAsync"/>),
	/// but the request carries the user's whole ID by design, and the one asked can open its photo and attached files for an
	/// hour. So a sheet first says so and lists what they get, and the user then confirms who they are, with a line that
	/// names who is asked. The payment's own PIN covers only the payment: a request for the recipient's ID is never sent with
	/// it, but asked for on its own.
	/// </para>
	/// </remarks>
	public static class IdRequestRules
	{
		/// <summary>
		/// Chooses the words for asking someone, or several people, to show their ID.
		/// </summary>
		/// <param name="ForPayment">If the ID is needed to encrypt a payment's message. The words then always say so, with a
		/// name or without.</param>
		/// <param name="Count">How many people are asked at once.</param>
		/// <param name="HasName">If the app has a name for the one asked.</param>
		/// <returns>The words to use.</returns>
		public static IdRequestWording WordingFor(bool ForPayment, int Count, bool HasName)
		{
			if (ForPayment)
				return IdRequestWording.Payment;

			if (Count > 1)
				return IdRequestWording.Many;

			return HasName ? IdRequestWording.Named : IdRequestWording.Unnamed;
		}

		/// <summary>
		/// Decides what the send page does when the user pays. A message that is to be encrypted is never sent in clear: it is
		/// paid only with the recipient's ID to encrypt it with.
		/// </summary>
		/// <param name="EncryptsMessage">If the user chose to encrypt the message.</param>
		/// <param name="RecipientIsId">If the payment goes to an ID, whose key encrypts the message.</param>
		/// <param name="RecipientIdReadable">If the app has the recipient's ID, read now or shown by the recipient.</param>
		/// <returns>Pay now; stop and offer to ask for the recipient's ID; or stop, as the message can't be encrypted.</returns>
		public static PaymentIdStep PaymentStepFor(bool EncryptsMessage, bool RecipientIsId, bool RecipientIdReadable)
		{
			if (!EncryptsMessage)
				return PaymentIdStep.Pay;

			if (!RecipientIsId)
				return PaymentIdStep.CantEncrypt;

			return RecipientIdReadable ? PaymentIdStep.Pay : PaymentIdStep.AskForRecipientId;
		}

		/// <summary>
		/// Decides what happens after the send page has offered to ask the recipient for their ID. The request is sent only
		/// if the user went on, on the sheet, and then confirmed who they are; after Cancel, or a cancelled prompt, nothing is
		/// sent. The payment is never sent here, and the page keeps what the user entered either way.
		/// </summary>
		/// <param name="Agreed">If the user went on and confirmed who they are.</param>
		/// <returns>What happens.</returns>
		public static PaymentIdOutcome AfterPaymentIdAsk(bool Agreed)
		{
			return new PaymentIdOutcome(Agreed, false, true);
		}
	}
}
