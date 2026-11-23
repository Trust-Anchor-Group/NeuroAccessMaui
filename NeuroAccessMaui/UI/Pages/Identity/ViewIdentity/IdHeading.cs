namespace NeuroAccessMaui.UI.Pages.Identity.ViewIdentity
{
	/// <summary>
	/// Which heading the ID page shows, so the user always knows whose ID, and which of their own IDs, it is.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. Made by <see cref="IdentityViewRules.HeadingOf"/>.
	/// </remarks>
	public enum IdHeading
	{
		/// <summary>
		/// "Your ID": the ID the app uses for the user.
		/// </summary>
		YourId,

		/// <summary>
		/// "Your other ID": another ID of the user's, such as an older one.
		/// </summary>
		YourOtherId,

		/// <summary>
		/// "{Name}'s ID": someone else's ID.
		/// </summary>
		TheirId,

		/// <summary>
		/// "Unverified ID": an ID from someone else, or one that claims to be the user's, that the app can't find authentic. It
		/// is never named by what it says.
		/// </summary>
		Unverified
	}
}
