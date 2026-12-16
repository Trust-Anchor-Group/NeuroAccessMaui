namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// What happens after the send page has offered to ask a payment's recipient for their ID.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. Made by <see cref="IdRequestRules.AfterPaymentIdAsk"/>.
	/// </remarks>
	/// <param name="SendsIdRequest">If the request for the recipient's ID is sent, which carries the user's ID.</param>
	/// <param name="SendsPayment">If the payment is sent. It never is: the user pays again once the recipient has answered.</param>
	/// <param name="KeepsMessage">If the payment page keeps the amount and the message, so the user can pay again.</param>
	public sealed record PaymentIdOutcome(bool SendsIdRequest, bool SendsPayment, bool KeepsMessage);
}
