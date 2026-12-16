namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// What a review message from the server is taken for, see <see cref="KycReviewFacts.Route"/>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycReviewRoute
	{
		/// <summary>
		/// The result of the automatic check of the application, stored with it.
		/// </summary>
		AutomaticResult,

		/// <summary>
		/// The result of the automatic check of an application the app has not yet recorded as sent. It is kept until the app
		/// records it, so it is never lost.
		/// </summary>
		Held,

		/// <summary>
		/// The answer of the review service that works on the application: it could not confirm the user. It never replaces
		/// the automatic result.
		/// </summary>
		ServiceResult,

		/// <summary>
		/// A message that is neither: it names no application, comes from an unexpected address, is a later message about an
		/// application that already has a review, or answers for a service no longer waited for. Only logged.
		/// </summary>
		Ignored
	}
}
