namespace NeuroAccessMaui.UI.Pages.Contacts.MyContacts
{
	/// <summary>
	/// What the contacts list says when it shows no one.
	/// </summary>
	public enum ContactListEmptyKind
	{
		/// <summary>
		/// The list shows someone, is still loading, or shows only requests, so it says nothing.
		/// </summary>
		None,

		/// <summary>
		/// A search or a filter finds no one: "No contacts match ...".
		/// </summary>
		NoMatch,

		/// <summary>
		/// A pick that needs a digital ID, where no contact has one: "None of your contacts has a digital ID yet".
		/// </summary>
		NoDigitalIds,

		/// <summary>
		/// A pick, where the user has no contacts to pick from: "You have no contacts yet".
		/// </summary>
		NoContacts,

		/// <summary>
		/// The user's own contacts, with no one in them yet, where the user can add the first one.
		/// </summary>
		AddFirst
	}
}
