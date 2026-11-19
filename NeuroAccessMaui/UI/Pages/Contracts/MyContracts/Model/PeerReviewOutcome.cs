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
		/// The user chose to add it later.
		/// </summary>
		Later,

		/// <summary>
		/// The user chose to add it, but didn't confirm who they are, so nothing was signed.
		/// </summary>
		NotConfirmed,

		/// <summary>
		/// The user confirmed, but the review couldn't be added, such as when the phone was offline.
		/// </summary>
		Failed,

		/// <summary>
		/// The review can't be used any more: the application it was for is no longer the user's application, or the saved
		/// review can't be read.
		/// </summary>
		Discarded
	}
}
