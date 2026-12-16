namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Where setting up the basic ID stands, as the step that sets it up shows it.
	/// </summary>
	public enum AccountSetupState
	{
		/// <summary>
		/// The app connects to the provider and applies for the ID.
		/// </summary>
		Working,

		/// <summary>
		/// The application is sent and the provider checks it. The step moves on by itself once the ID is approved.
		/// </summary>
		Waiting,

		/// <summary>
		/// Nothing has happened for longer than usual. The user can try again.
		/// </summary>
		Slow,

		/// <summary>
		/// The phone is offline. Setting up goes on by itself once it is back online.
		/// </summary>
		Offline,

		/// <summary>
		/// The application could not be sent, or the provider turned it down. The user can try again.
		/// </summary>
		Failed
	}
}
