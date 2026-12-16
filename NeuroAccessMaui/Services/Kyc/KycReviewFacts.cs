namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// What the app knows about a review message from the server, which decides what it is (<see cref="KycReviewFacts.Route"/>).
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class KycReviewFacts
	{
		/// <summary>
		/// The application the message names, or null when it names none.
		/// </summary>
		public string? ApplicationId { get; init; }

		/// <summary>
		/// The code of the message, such as <c>ManualReview</c> or <c>UnableReview</c>, if any.
		/// </summary>
		public string? Code { get; init; }

		/// <summary>
		/// If the message comes from the provider's legal component, which sends the automatic result.
		/// </summary>
		public bool FromLegalComponent { get; init; }

		/// <summary>
		/// If a review service the user chose works on the application, and the message comes from the address that holds
		/// that service's legal ID.
		/// </summary>
		public bool FromWaitingService { get; init; }

		/// <summary>
		/// If the app has recorded the application the message names as sent.
		/// </summary>
		public bool HasReference { get; init; }

		/// <summary>
		/// If a review is stored with that application, also one an earlier version of the app stored without naming it.
		/// </summary>
		public bool HasStoredReview { get; init; }

		/// <summary>
		/// If a review service the user chose for the application has answered or was cancelled, which happens only after the
		/// automatic result.
		/// </summary>
		public bool ServiceWasUsed { get; init; }

		/// <summary>
		/// The code a review service's answer has when it could not confirm the user.
		/// </summary>
		private const string unableReviewCode = "UnableReview";

		/// <summary>
		/// Distinguishes the initial automatic review from a requested service response.
		/// A requested review can only follow the automatic result. An early automatic result waits for its application.
		/// </summary>
		/// <returns>What the message is.</returns>
		public KycReviewRoute Route()
		{
			if (string.IsNullOrWhiteSpace(this.ApplicationId))
				return KycReviewRoute.Ignored;

			if (this.FromWaitingService && this.HasStoredReview)
				return KycReviewRoute.ServiceResult;

			if (!this.FromLegalComponent ||
				string.Equals(this.Code?.Trim(), unableReviewCode, StringComparison.OrdinalIgnoreCase) ||
				this.HasStoredReview ||
				this.ServiceWasUsed)
			{
				return KycReviewRoute.Ignored;
			}

			return this.HasReference ? KycReviewRoute.AutomaticResult : KycReviewRoute.Held;
		}
	}
}
