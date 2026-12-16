namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// What the application status page tells the user about their application for a Personal ID. The states follow the ID
	/// card on Home, so both say the same.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycStatusState
	{
		/// <summary>
		/// The application is saved on the phone but not sent.
		/// </summary>
		NotSent,

		/// <summary>
		/// The provider is checking the application.
		/// </summary>
		Checking,

		/// <summary>
		/// The application waits for confirmation: the automatic check left details open, or people have started to confirm
		/// the user. The provider checks the rest, or the user may ask people or review services to speed it up. The key stays
		/// <c>waitingforpeople</c>.
		/// </summary>
		WaitingForPeople,

		/// <summary>
		/// The reviewer asked the user to change something before the application can be approved.
		/// </summary>
		NeedsChanges,

		/// <summary>
		/// The application was approved and the Personal ID is being made.
		/// </summary>
		Finishing,

		/// <summary>
		/// The application was not approved, and the review names nothing to change.
		/// </summary>
		NotApproved,

		/// <summary>
		/// The application was approved and the Personal ID can be used.
		/// </summary>
		Approved,

		/// <summary>
		/// The ID from the application has passed its last valid day.
		/// </summary>
		Expired,

		/// <summary>
		/// The application was withdrawn, or its ID was replaced by a newer one.
		/// </summary>
		Replaced,

		/// <summary>
		/// The ID from the application was reported as misused, so nobody can use it.
		/// </summary>
		Blocked,

		/// <summary>
		/// The status could not be read, for example without a connection.
		/// </summary>
		LoadFailed,

		/// <summary>
		/// The application ran out of time before it was finished, and the user applies again.
		/// </summary>
		RanOutOfTime,

		/// <summary>
		/// The server rejected the application only because its phone number and email address could not be confirmed: they
		/// need fresh codes. The user confirms them, reads the document's chip again when the form reads it, and sends a new
		/// application that keeps the details and photos. Only the status page tells this state apart
		/// (<see cref="KycStatusRules.StatusPageStateOf"/>); elsewhere the application needs changes.
		/// </summary>
		ContactNotConfirmed
	}
}
