namespace NeuroAccessMaui.Services.Identity.ContactChange
{
	/// <summary>
	/// What the server says about the application for the new ID.
	/// </summary>
	public enum ContactChangeServerState
	{
		/// <summary>
		/// The server no longer has the application.
		/// </summary>
		Missing,

		/// <summary>
		/// The application waits for the provider's decision.
		/// </summary>
		Waiting,

		/// <summary>
		/// The provider approved the new ID.
		/// </summary>
		Approved,

		/// <summary>
		/// The application has ended without approval: turned down, replaced or blocked.
		/// </summary>
		Ended
	}
}
