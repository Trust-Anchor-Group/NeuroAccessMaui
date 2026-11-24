namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Where a request to confirm the details of an application is.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. Saved by name, so the names never change.
	/// </remarks>
	public enum KycReviewRequestState
	{
		/// <summary>
		/// The request is sent, and no answer has come.
		/// </summary>
		Waiting,

		/// <summary>
		/// The person or service confirmed the details, and the confirmation was added to the application, where the server
		/// counts it.
		/// </summary>
		Confirmed,

		/// <summary>
		/// The person said no.
		/// </summary>
		Declined,

		/// <summary>
		/// The service could not confirm the details.
		/// </summary>
		Failed,

		/// <summary>
		/// The user stopped waiting for the service on this phone, to choose another way.
		/// </summary>
		Cancelled,

		/// <summary>
		/// The person or service confirmed the details, but the confirmation is not yet added to the application, as the user
		/// chose to add it later.
		/// </summary>
		Accepted
	}
}
