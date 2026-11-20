using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Identity.ViewIdentity
{
	/// <summary>
	/// An older ID of the user's, as the list of older IDs shows it: when it was made, and its state in words.
	/// </summary>
	/// <param name="Identity">The ID.</param>
	/// <param name="Title">When the ID was made, in words.</param>
	/// <param name="Subtitle">The ID's state, in words.</param>
	public sealed class OlderIdItem(LegalIdentity Identity, string Title, string Subtitle)
	{
		/// <summary>
		/// The ID.
		/// </summary>
		public LegalIdentity Identity { get; } = Identity;

		/// <summary>
		/// When the ID was made, in words, such as "ID from 3 Mar 2024".
		/// </summary>
		public string Title { get; } = Title;

		/// <summary>
		/// The ID's state, in words, such as "Replaced".
		/// </summary>
		public string Subtitle { get; } = Subtitle;
	}
}
