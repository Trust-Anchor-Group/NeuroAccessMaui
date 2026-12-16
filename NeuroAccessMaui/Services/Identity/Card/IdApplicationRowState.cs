namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// The state of the row at the bottom of the ID card that shows the user's latest application for a Personal ID.
	/// <see cref="IdApplicationRowMapper"/> decides it, and names each state with a stable key and its words.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum IdApplicationRowState
	{
		/// <summary>
		/// No row: there is no application, it ended well or was withdrawn, it is the ID the card shows, or the user has
		/// seen that it was not approved.
		/// </summary>
		None,

		/// <summary>
		/// The application is saved on the phone but not sent. Home shows no state for it; it waits in the list of
		/// applications.
		/// </summary>
		NotSent,

		/// <summary>
		/// The provider checks the application automatically.
		/// </summary>
		Checking,

		/// <summary>
		/// The automatic check left details open, or people have started to confirm the user, so a person reviews the
		/// application.
		/// </summary>
		InReview,

		/// <summary>
		/// The reviewer asked the user to change something before the application can be approved.
		/// </summary>
		NeedsChanges,

		/// <summary>
		/// The application was not approved, and the user has not opened it since.
		/// </summary>
		NotApproved,

		/// <summary>
		/// The application ran out of time before it was finished, and the user applies again.
		/// </summary>
		RanOutOfTime,

		/// <summary>
		/// The application was approved and the Personal ID is being made.
		/// </summary>
		Finishing
	}
}
