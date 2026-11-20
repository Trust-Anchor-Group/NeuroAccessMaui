namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// Decides if an ID that comes with someone's message, such as a contact request, is theirs: only then may the app name
	/// them by it, on the sheet that sends the user's ID back and anywhere else.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// <para>
	/// Valid signatures only say that the ID is real, not that the sender owns it. The server refuses an ID forwarded by
	/// someone else only for its own users, so a sender on another server can attach someone else's valid ID. An attached ID
	/// is taken as the sender's only when its own chat address is the sender's.
	/// </para>
	/// </remarks>
	public static class AttachedIdRules
	{
		/// <summary>
		/// Gets if an ID that came with a message counts as the sender's: its signatures are valid, and its own chat address
		/// is the sender's address.
		/// </summary>
		/// <param name="SignaturesValid">If the ID's signatures were checked and found valid.</param>
		/// <param name="IdentityAddress">The chat address in the ID, if any.</param>
		/// <param name="SenderAddress">The address the message came from.</param>
		/// <returns>If the ID is the sender's.</returns>
		public static bool IsChecked(bool SignaturesValid, string? IdentityAddress, string? SenderAddress)
		{
			return SignaturesValid && IsOwnedBy(IdentityAddress, SenderAddress);
		}

		/// <summary>
		/// Gets if an ID belongs to a chat address: the address in the ID is the same, without regard to case or to the
		/// device part after a slash. An ID without an address belongs to nobody.
		/// </summary>
		/// <param name="IdentityAddress">The chat address in the ID, if any.</param>
		/// <param name="ChatAddress">The chat address to compare with.</param>
		/// <returns>If the ID belongs to the address.</returns>
		public static bool IsOwnedBy(string? IdentityAddress, string? ChatAddress)
		{
			string? Own = BareOf(IdentityAddress);
			string? Other = BareOf(ChatAddress);

			return Own is not null && Other is not null && string.Equals(Own, Other, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets the bare form of a chat address: trimmed, and without the device part after a slash.
		/// </summary>
		/// <param name="Address">The address, if any.</param>
		/// <returns>The bare address, or null when there is none.</returns>
		private static string? BareOf(string? Address)
		{
			if (string.IsNullOrWhiteSpace(Address))
				return null;

			string Bare = Address.Trim();

			int Slash = Bare.IndexOf('/');
			if (Slash >= 0)
				Bare = Bare[..Slash];

			return Bare.Length == 0 ? null : Bare;
		}
	}
}
