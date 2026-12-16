namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Represents the normalized local status of a KYC identity application.
	/// </summary>
	public enum KycApplicationStatusKind
	{
		/// <summary>
		/// No application state is known.
		/// </summary>
		None,

		/// <summary>
		/// A preview identity has been reserved but not submitted.
		/// </summary>
		ReservedPreview,

		/// <summary>
		/// An identity application has been submitted and is awaiting review.
		/// </summary>
		PendingReview,

		/// <summary>
		/// A preview identity has been submitted and is awaiting review.
		/// </summary>
		PreviewPendingReview,

		/// <summary>
		/// A preview identity was rejected before final promotion.
		/// </summary>
		PreviewRejected,

		/// <summary>
		/// The application is creating or waiting for the final approved identity.
		/// </summary>
		Finalizing,

		/// <summary>
		/// The approved preview identity is ready for final identity creation.
		/// </summary>
		FinalizationInProgress,

		/// <summary>
		/// The final identity has been submitted and is awaiting approval.
		/// </summary>
		FinalPendingApproval,

		/// <summary>
		/// The application completed with an approved identity.
		/// </summary>
		Approved,

		/// <summary>
		/// The application was rejected.
		/// </summary>
		Rejected,

		/// <summary>
		/// The application identity was obsoleted.
		/// </summary>
		Obsoleted,

		/// <summary>
		/// The application identity was compromised.
		/// </summary>
		Compromised,

		/// <summary>
		/// The approved identity has expired.
		/// </summary>
		Expired,

		/// <summary>
		/// The application ran out of time: the server removed its preview before it was finished.
		/// </summary>
		RanOutOfTime
	}
}
