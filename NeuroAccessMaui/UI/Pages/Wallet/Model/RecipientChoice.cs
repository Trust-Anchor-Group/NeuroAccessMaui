namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// The recipient of a payment on the send page.
	/// </summary>
	/// <param name="To">The recipient: an ID or a chat address, or null or empty when none is chosen.</param>
	/// <param name="IsId">If <paramref name="To"/> is an ID rather than a chat address.</param>
	/// <param name="AsksForIdentity">If the app asks for the identity, to get the address the payment goes to.</param>
	public readonly record struct RecipientChoice(string? To, bool IsId, bool AsksForIdentity);
}
