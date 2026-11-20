namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// Which words the sheet and the PIN sheet use when the user asks someone to show their ID. Asking sends the user's own
	/// ID with the request, so the words always name who is asked when the app knows.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. Chosen by <see cref="IdRequestRules.WordingFor"/>.
	/// </remarks>
	public enum IdRequestWording
	{
		/// <summary>
		/// One person, named: "Ask {name} to show their ID".
		/// </summary>
		Named,

		/// <summary>
		/// One person the app has no name for: "Ask to see this ID".
		/// </summary>
		Unnamed,

		/// <summary>
		/// Several people at once, such as the parts of a new contract: "Ask {count} people to show their ID".
		/// </summary>
		Many,

		/// <summary>
		/// The recipient of a payment, whose ID is needed to encrypt its message: "Ask {name} for their ID", or "Ask the
		/// recipient for their ID" without a name.
		/// </summary>
		Payment
	}
}
