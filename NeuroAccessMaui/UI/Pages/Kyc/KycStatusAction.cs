namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// The main action the application status page offers, which follows the state of the application.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycStatusAction
	{
		/// <summary>
		/// Continue filling in an application that is not sent.
		/// </summary>
		Continue,

		/// <summary>
		/// See what was sent, while the provider checks it.
		/// </summary>
		SeeWhatYouSent,

		/// <summary>
		/// Change what the reviewer asked for, and send the application again.
		/// </summary>
		FixAndSend,

		/// <summary>
		/// Start a new application, after one was not approved or the ID can no longer be used.
		/// </summary>
		ApplyAgain,

		/// <summary>
		/// Show the approved ID.
		/// </summary>
		ShowId,

		/// <summary>
		/// Read the status again, after it could not be read.
		/// </summary>
		TryAgain,

		/// <summary>
		/// Start a new application from this one, keeping its details and photos, whose summary asks for fresh codes for the
		/// phone number and email address before it is sent.
		/// </summary>
		ConfirmContact
	}
}
