namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// Where the user's latest application for a Personal ID is, as the ID card sees it.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. An application that was approved, or whose identity was later
	/// replaced, blocked or expired, has no stage of its own: the identity in use then decides the card.
	/// </remarks>
	public enum IdCardApplicationStage
	{
		/// <summary>
		/// No application is in progress or waits for an answer.
		/// </summary>
		None,

		/// <summary>
		/// An application is saved on the phone but not sent.
		/// </summary>
		Draft,

		/// <summary>
		/// An application was sent and waits for review.
		/// </summary>
		Checking,

		/// <summary>
		/// The reviewer sent the application back with things to change.
		/// </summary>
		NeedsChanges,

		/// <summary>
		/// The application was approved and the final ID is being made or approved.
		/// </summary>
		Finishing,

		/// <summary>
		/// The application was not approved.
		/// </summary>
		Rejected,

		/// <summary>
		/// The application ran out of time before it was finished, and the user applies again.
		/// </summary>
		RanOutOfTime
	}
}
