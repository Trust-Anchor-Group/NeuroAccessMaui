namespace NeuroAccessMaui.UI.Pages.Applications.Applications
{
	/// <summary>
	/// Where an application in the list of the user's applications is, as its chip says it. The words are the ID card's.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum ApplicationListState
	{
		/// <summary>
		/// Saved on the phone, not sent.
		/// </summary>
		NotSent,

		/// <summary>
		/// The provider checks it.
		/// </summary>
		Checking,

		/// <summary>
		/// The automatic check left details open, or people have started to confirm it.
		/// </summary>
		WaitingForConfirmation,

		/// <summary>
		/// The reviewer asked for changes.
		/// </summary>
		NeedsChanges,

		/// <summary>
		/// Approved, and the ID is being made.
		/// </summary>
		Finishing,

		/// <summary>
		/// Turned down.
		/// </summary>
		NotApproved,

		/// <summary>
		/// Approved, and the ID is in use.
		/// </summary>
		Approved,

		/// <summary>
		/// The ID in use has passed its last valid day.
		/// </summary>
		Expired,

		/// <summary>
		/// Replaced by a newer ID or application.
		/// </summary>
		Replaced,

		/// <summary>
		/// Withdrawn by the user.
		/// </summary>
		Withdrawn,

		/// <summary>
		/// Reported as misused, so nobody can use it.
		/// </summary>
		Blocked,

		/// <summary>
		/// Ran out of time before it was finished.
		/// </summary>
		RanOutOfTime
	}
}
