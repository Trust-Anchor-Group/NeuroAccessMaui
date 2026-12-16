namespace NeuroAccessMaui.UI.Pages.Identity.ViewIdentity
{
	/// <summary>
	/// What the user's own ID is called at the top of its card: a Personal ID, with the user's name, or the basic ID from
	/// sign up.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum IdKind
	{
		/// <summary>
		/// The card shows no name for the ID: it is someone else's, or the state chip already says it is a basic ID.
		/// </summary>
		None,

		/// <summary>
		/// A Personal ID, which has the user's name.
		/// </summary>
		PersonalId,

		/// <summary>
		/// The basic ID from sign up, with the confirmed phone number and email address.
		/// </summary>
		BasicId
	}
}
