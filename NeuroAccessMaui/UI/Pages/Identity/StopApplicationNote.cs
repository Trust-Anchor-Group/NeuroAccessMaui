namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// What the sheet that asks before the user stops using a Personal ID says about the user's new application, which is
	/// withdrawn at the same time. Decided by <see cref="OwnIdLifecycleRules.NoteFor"/>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum StopApplicationNote
	{
		/// <summary>
		/// Nothing: no sent application waits for a decision.
		/// </summary>
		None,

		/// <summary>
		/// The new application, which an operator reviews, is withdrawn too.
		/// </summary>
		InReview,

		/// <summary>
		/// The new application, which is checked automatically, is withdrawn too.
		/// </summary>
		Checking,

		/// <summary>
		/// The new application, in another state such as being finished, is withdrawn too.
		/// </summary>
		Other
	}
}
