namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// How a move of an account from an old phone ended.
	/// </summary>
	public enum AccountMoveOutcome
	{
		/// <summary>
		/// The account is on this phone.
		/// </summary>
		Moved,

		/// <summary>
		/// The account is on this phone, but some of its older IDs could not be closed.
		/// </summary>
		MovedCleanupFailed,

		/// <summary>
		/// The account could not be reached. Nothing on this phone was changed.
		/// </summary>
		NotReached,

		/// <summary>
		/// The provider refused a request of the move. Nothing on this phone was changed.
		/// </summary>
		Refused,

		/// <summary>
		/// A request of the move got no answer in time. Nothing on this phone was changed.
		/// </summary>
		TimedOut,

		/// <summary>
		/// The move failed for another reason. Nothing on this phone was changed.
		/// </summary>
		Failed,

		/// <summary>
		/// The profile holds an approved ID, which a move never replaces. Nothing on this phone was changed.
		/// </summary>
		ApprovedIdKept
	}
}
