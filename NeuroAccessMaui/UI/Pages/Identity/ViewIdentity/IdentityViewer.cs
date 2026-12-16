namespace NeuroAccessMaui.UI.Pages.Identity.ViewIdentity
{
	/// <summary>
	/// Whose ID the ID page shows, which decides its heading and its actions.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum IdentityViewer
	{
		/// <summary>
		/// The ID the app uses for the user. The page is "Your ID", with the ID card's state and the actions on the ID.
		/// </summary>
		Own,

		/// <summary>
		/// Another ID of the user's, such as an older one or one made from an application. The page is "Your ID", without
		/// actions.
		/// </summary>
		OwnOther,

		/// <summary>
		/// Someone else's ID, such as one opened from a request or a contact. The page names the person, and offers to
		/// message them and to add or remove them as a contact.
		/// </summary>
		Other
	}
}
