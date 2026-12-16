namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// A step on the timeline of the application status page.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycTimelineStep
	{
		/// <summary>
		/// The application was sent.
		/// </summary>
		Sent,

		/// <summary>
		/// The provider checks the application, as the ID is being made or once it is ready.
		/// </summary>
		Checked,

		/// <summary>
		/// The provider checks the details automatically.
		/// </summary>
		CheckedAutomatically,

		/// <summary>
		/// The Personal ID is ready.
		/// </summary>
		Ready
	}
}
