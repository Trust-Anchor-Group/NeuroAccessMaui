namespace NeuroAccessMaui.Services.Identity.ContactChange
{
	/// <summary>
	/// What the app does next with a kept change, once it knows what the server says about the application for the new ID.
	/// </summary>
	public enum ContactChangeAction
	{
		/// <summary>
		/// Nothing: the change waits for the provider, or has ended.
		/// </summary>
		None,

		/// <summary>
		/// Marks the application ready for approval, since the app stopped before it was.
		/// </summary>
		MarkReady,

		/// <summary>
		/// Takes the approved new ID into use, and then marks the ID it replaces as replaced.
		/// </summary>
		TakeIn,

		/// <summary>
		/// Marks the ID the new one replaces as replaced, since the app stopped before it was.
		/// </summary>
		ReplaceOld,

		/// <summary>
		/// Keeps that the new ID was not approved. The current ID stays as it is.
		/// </summary>
		Reject
	}
}
