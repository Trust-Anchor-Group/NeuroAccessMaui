namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// Decides the recipient of a payment after the user scanned someone's ID on the send page.
	/// </summary>
	/// <remarks>
	/// To get the address the payment goes to, the app asks for the scanned identity, which is signed with the user's keys
	/// and needs a fresh confirmation. The recipient changes only once the user has confirmed: a cancelled prompt leaves the
	/// recipient they had, so sending still works as before.
	/// </remarks>
	public static class ScannedRecipient
	{
		/// <summary>
		/// Decides the recipient after the confirmation prompt.
		/// </summary>
		/// <param name="Current">The recipient before the scan.</param>
		/// <param name="ScannedId">The ID that was scanned.</param>
		/// <param name="Confirmed">If the user confirmed asking for the identity.</param>
		/// <returns>The recipient to use, and if the identity is asked for.</returns>
		public static RecipientChoice AfterPrompt(RecipientChoice Current, string ScannedId, bool Confirmed)
		{
			if (!Confirmed || string.IsNullOrEmpty(ScannedId))
				return Current with { AsksForIdentity = false };

			return new RecipientChoice(ScannedId, true, true);
		}
	}
}
