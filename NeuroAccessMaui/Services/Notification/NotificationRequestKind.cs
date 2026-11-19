namespace NeuroAccessMaui.Services.Notification
{
	/// <summary>
	/// What a stored notification asks the user to answer, if anything.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum NotificationRequestKind
	{
		/// <summary>
		/// The notification only tells the user something.
		/// </summary>
		None,

		/// <summary>
		/// Someone invites the user to sign a contract.
		/// </summary>
		ContractInvitation,

		/// <summary>
		/// Someone asks to see one of the user's contracts.
		/// </summary>
		ContractAccess,

		/// <summary>
		/// Someone, or a website, asks the user to sign something with their ID.
		/// </summary>
		Signature,

		/// <summary>
		/// Someone asks to see the user's ID.
		/// </summary>
		IdRequest,

		/// <summary>
		/// Someone who applies for an ID asks the user to confirm their details.
		/// </summary>
		PeerReview,

		/// <summary>
		/// Someone wants to add the user as a contact.
		/// </summary>
		ContactRequest,

		/// <summary>
		/// Someone asks for access to one of the user's things.
		/// </summary>
		ThingAccess
	}
}
