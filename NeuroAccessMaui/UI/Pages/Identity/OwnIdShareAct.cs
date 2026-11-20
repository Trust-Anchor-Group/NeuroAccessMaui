namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// The ways the app shows or sends the user's ID to someone. Each goes through
	/// <see cref="OwnIdActions.ShareAsync"/>, which asks as
	/// <see cref="IdShareRules.CheckFor(OwnIdShareAct)"/> decides.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum OwnIdShareAct
	{
		/// <summary>
		/// Opening Show my ID, which shows the code of the ID on the screen. Whoever scans it can only ask for the ID, which
		/// the user answers as <see cref="AnswerRequest"/>.
		/// </summary>
		ShowCode,

		/// <summary>
		/// "Share the code": the code of the ID, as an image, through the phone's share menu.
		/// </summary>
		ShareCode,

		/// <summary>
		/// "Copy link": the link to the ID, copied to the clipboard, from the share sheet or by tapping the code on Show my ID.
		/// </summary>
		CopyLink,

		/// <summary>
		/// A contact request, which carries the user's whole ID: adding a contact, asking to see when someone is online, or
		/// asking back when the user accepts someone's request.
		/// </summary>
		ContactRequest,

		/// <summary>
		/// The user's whole ID, sent in a chat message.
		/// </summary>
		ChatMessage,

		/// <summary>
		/// The user's whole ID, sent in a group chat, where every member gets it, also those who join later and read the
		/// history.
		/// </summary>
		GroupMessage,

		/// <summary>
		/// Saying yes to someone's request to see the user's ID.
		/// </summary>
		AnswerRequest
	}
}
