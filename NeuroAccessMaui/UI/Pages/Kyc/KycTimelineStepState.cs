namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Where one step of the application's timeline is: sent, being checked, or the ID is ready.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycTimelineStepState
	{
		/// <summary>
		/// The step is done.
		/// </summary>
		Done,

		/// <summary>
		/// The application is at this step now.
		/// </summary>
		Current,

		/// <summary>
		/// The step comes later.
		/// </summary>
		Upcoming
	}
}
