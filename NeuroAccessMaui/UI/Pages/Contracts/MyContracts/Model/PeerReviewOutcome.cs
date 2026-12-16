namespace NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model
{
	/// <summary>
	/// What happened when the user was offered to add an accepted peer review to their ID application.
	/// </summary>
	public enum PeerReviewOutcome
	{
		/// <summary>
		/// The review was added to the application.
		/// </summary>
		Added,

		/// <summary>
		/// The server already has the review: an earlier request added it, though its answer was lost, such as after a
		/// timeout. Nothing more is needed.
		/// </summary>
		AlreadyAdded,

		/// <summary>
		/// The user chose to add it later.
		/// </summary>
		Later,

		/// <summary>
		/// The user chose to add it, but didn't confirm who they are, so nothing was signed.
		/// </summary>
		NotConfirmed,

		/// <summary>
		/// The user confirmed, but adding it failed for a reason that can pass, such as a lost connection, a timeout or a
		/// server error, so it can be tried again.
		/// </summary>
		Failed,

		/// <summary>
		/// The user chose to add it while the app was offline, so nothing was signed.
		/// </summary>
		Offline,

		/// <summary>
		/// The user wasn't asked, because the app was offline or something else was on screen.
		/// </summary>
		NotShown,

		/// <summary>
		/// The server refused the review, such as when the reviewer may not review the application. Trying again would be
		/// refused too.
		/// </summary>
		Refused,

		/// <summary>
		/// The saved review can't be read, or its signature no longer checks out.
		/// </summary>
		Unusable,

		/// <summary>
		/// The review is for an application that is no longer the user's application.
		/// </summary>
		Discarded
	}
}
