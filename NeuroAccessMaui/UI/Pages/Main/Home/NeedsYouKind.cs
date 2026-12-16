namespace NeuroAccessMaui.UI.Pages.Main.Home
{
	/// <summary>
	/// What a row under Needs you on Home asks the user to do: answer a notification, or fix the application for a Personal
	/// ID.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum NeedsYouKind
	{
		/// <summary>
		/// The notification only tells the user something, so it is not shown under Needs you.
		/// </summary>
		None,

		/// <summary>
		/// Someone invites the user to sign a contract.
		/// </summary>
		Contract,

		/// <summary>
		/// Someone asks to see one of the user's contracts.
		/// </summary>
		ContractAccess,

		/// <summary>
		/// Someone asks the user to sign something with their ID.
		/// </summary>
		Signature,

		/// <summary>
		/// Someone asks to see the user's ID.
		/// </summary>
		IdRequest,

		/// <summary>
		/// Someone wants to add the user as a contact.
		/// </summary>
		ContactRequest,

		/// <summary>
		/// Someone asks for access to one of the user's things.
		/// </summary>
		ThingAccess,

		/// <summary>
		/// The user's application for a Personal ID needs changes. It comes from the application, not from a notification.
		/// </summary>
		IdApplication
	}
}
