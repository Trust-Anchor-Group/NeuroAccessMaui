namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// The status of an ID application as the KYC service works it out. It mirrors <c>KycApplicationStatusKind</c> name for
	/// name, so <see cref="IdCardStateMapper.StatusFromName"/> can read it without the KYC types.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. Add a name here when one is added to <c>KycApplicationStatusKind</c>.
	/// </remarks>
	public enum IdCardApplicationStatus
	{
		/// <summary>
		/// No application state is known.
		/// </summary>
		None,

		/// <summary>
		/// A preview identity is reserved but not sent.
		/// </summary>
		ReservedPreview,

		/// <summary>
		/// The application was sent and waits for review.
		/// </summary>
		PendingReview,

		/// <summary>
		/// A preview identity was sent and waits for review.
		/// </summary>
		PreviewPendingReview,

		/// <summary>
		/// A preview identity was turned down before the final identity was made.
		/// </summary>
		PreviewRejected,

		/// <summary>
		/// The final identity is being made or waits to be approved.
		/// </summary>
		Finalizing,

		/// <summary>
		/// The preview identity was approved and the final identity is being made.
		/// </summary>
		FinalizationInProgress,

		/// <summary>
		/// The final identity was sent and waits for approval.
		/// </summary>
		FinalPendingApproval,

		/// <summary>
		/// The application ended with an approved identity.
		/// </summary>
		Approved,

		/// <summary>
		/// The application was turned down.
		/// </summary>
		Rejected,

		/// <summary>
		/// The application's identity was replaced.
		/// </summary>
		Obsoleted,

		/// <summary>
		/// The application's identity was reported as misused.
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
