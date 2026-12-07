namespace NeuroAccessMaui.Services.Identity.ContactChange
{
	/// <summary>
	/// How far a change of the phone number or email address has come, as the phone keeps it, so a change the app was closed
	/// in the middle of goes on where it was left.
	/// </summary>
	public enum ContactChangeStage
	{
		/// <summary>
		/// The application for the new ID is on the server, but not yet marked ready for approval.
		/// </summary>
		Applied,

		/// <summary>
		/// The application is marked ready, and waits for the provider's decision.
		/// </summary>
		Sent,

		/// <summary>
		/// The new ID is approved and in use, and the ID it replaces, and the user's other approved IDs made before it, are
		/// still to be marked as replaced on the server.
		/// </summary>
		Approved,

		/// <summary>
		/// The new ID is in use, and the ID it replaced and the user's older approved IDs are marked as replaced.
		/// </summary>
		Done,

		/// <summary>
		/// The provider turned the new ID down, or it ended before it was approved. The current ID is left as it was.
		/// </summary>
		Rejected
	}
}
