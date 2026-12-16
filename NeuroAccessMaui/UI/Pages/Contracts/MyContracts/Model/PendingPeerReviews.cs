using System.Text.Json;

namespace NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model
{
	/// <summary>
	/// Decides which accepted peer reviews are kept until the user adds them to their ID application, and saves them as
	/// JSON.
	/// </summary>
	/// <remarks>
	/// The rules:
	/// <list type="bullet">
	/// <item><description>A review is kept when the user chooses to add it later, doesn't confirm, is offline, or wasn't
	/// asked, and when adding it failed for a reason that can pass. It is dropped when it was added, also by an earlier
	/// request whose answer was lost, when the server refused it, since trying again would be refused too, and when it can't
	/// be used any more.</description></item>
	/// <item><description>Only the server's refusals are final: Forbidden, Bad request, Item not found and Not allowed. Every
	/// other error, such as a lost connection, a timeout, a failed upload or a server error, can pass.</description></item>
	/// <item><description>A review is identified by the application and the reviewer. A newer review from the same reviewer
	/// of the same application replaces the older one.</description></item>
	/// <item><description>Only reviews of the user's current application are kept. When the application changes, or there is
	/// none, the others are dropped.</description></item>
	/// <item><description>The app offers a review by itself once while it runs. The application page offers it again, though
	/// not within a few minutes of the user choosing to add it later. When adding it failed, or the user was offline or
	/// didn't confirm, the page offers it again at once.</description></item>
	/// </list>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class PendingPeerReviews
	{
		/// <summary>
		/// Checks if a review is kept after it was offered.
		/// </summary>
		/// <param name="Outcome">What happened when it was offered.</param>
		/// <returns>If the review is kept, so it can be added later.</returns>
		public static bool Keeps(PeerReviewOutcome Outcome)
		{
			return Outcome is PeerReviewOutcome.Later or PeerReviewOutcome.NotConfirmed or PeerReviewOutcome.Failed or
				PeerReviewOutcome.Offline or PeerReviewOutcome.NotShown;
		}

		/// <summary>
		/// The text the server refuses a second review from the same reviewer with. It means the review is on the server
		/// already.
		/// </summary>
		public const string AlreadyReviewedText = "can only review the application once";

		/// <summary>
		/// Decides what an error while adding a review means. Only a refusal from the server is final; a refusal saying the
		/// reviewer has reviewed the application already means an earlier request added it. Every other error can pass, so
		/// the review is kept to be tried again.
		/// </summary>
		/// <param name="IsServerRefusal">If the server answered Forbidden, Bad request, Item not found or Not allowed.</param>
		/// <param name="ErrorText">The text of the error, if any.</param>
		/// <returns><see cref="PeerReviewOutcome.AlreadyAdded"/>, <see cref="PeerReviewOutcome.Refused"/> or
		/// <see cref="PeerReviewOutcome.Failed"/>.</returns>
		public static PeerReviewOutcome OutcomeOfError(bool IsServerRefusal, string? ErrorText)
		{
			if (!IsServerRefusal)
				return PeerReviewOutcome.Failed;

			if (!string.IsNullOrEmpty(ErrorText) && ErrorText.Contains(AlreadyReviewedText, StringComparison.OrdinalIgnoreCase))
				return PeerReviewOutcome.AlreadyAdded;

			return PeerReviewOutcome.Refused;
		}

		/// <summary>
		/// Checks if an outcome starts the few minutes in which the application page doesn't offer the review again: only when
		/// the user chose to add it later.
		/// </summary>
		/// <param name="Outcome">What happened when the review was offered.</param>
		/// <returns>If the quiet period starts.</returns>
		public static bool StartsQuietPeriod(PeerReviewOutcome Outcome)
		{
			return Outcome == PeerReviewOutcome.Later;
		}

		/// <summary>
		/// Checks if an outcome leaves a quiet period as it was: only when the user wasn't asked. Any other outcome ends it,
		/// so a review that failed, or waited for a connection or a confirmation, is offered again at once.
		/// </summary>
		/// <param name="Outcome">What happened when the review was offered.</param>
		/// <returns>If the quiet period is left as it was.</returns>
		public static bool KeepsQuietPeriod(PeerReviewOutcome Outcome)
		{
			return Outcome == PeerReviewOutcome.NotShown;
		}

		/// <summary>
		/// Checks if the rest of a batch of offers waits after an outcome: when the user put one off, didn't confirm or was
		/// offline, or adding it failed, so the user isn't asked again at once.
		/// </summary>
		/// <param name="Outcome">What happened when the review was offered.</param>
		/// <returns>If the batch stops.</returns>
		public static bool StopsBatch(PeerReviewOutcome Outcome)
		{
			return Outcome is PeerReviewOutcome.Later or PeerReviewOutcome.NotConfirmed or PeerReviewOutcome.Offline or
				PeerReviewOutcome.Failed;
		}

		/// <summary>
		/// Gets the key that identifies a review: its application and its reviewer, ignoring case.
		/// </summary>
		/// <param name="Review">The review.</param>
		/// <returns>The key.</returns>
		public static string Key(PendingPeerReview Review)
		{
			return Review.ApplicationId.ToLowerInvariant() + "|" + Review.ReviewerId.ToLowerInvariant();
		}

		/// <summary>
		/// Updates the kept reviews after a review was offered: keeps it, replacing an older one with the same key, or drops
		/// it.
		/// </summary>
		/// <param name="Pending">The kept reviews.</param>
		/// <param name="Review">The review that was offered.</param>
		/// <param name="Outcome">What happened.</param>
		/// <returns>The kept reviews afterwards.</returns>
		public static IReadOnlyList<PendingPeerReview> Apply(IReadOnlyList<PendingPeerReview> Pending, PendingPeerReview Review,
			PeerReviewOutcome Outcome)
		{
			string ReviewKey = Key(Review);
			List<PendingPeerReview> Result = [.. Pending.Where(Kept => !string.Equals(Key(Kept), ReviewKey, StringComparison.Ordinal))];

			if (Keeps(Outcome))
				Result.Add(Review);

			return Result;
		}

		/// <summary>
		/// Gets the kept reviews of the user's current application, dropping those of other applications.
		/// </summary>
		/// <param name="Pending">The kept reviews.</param>
		/// <param name="ApplicationId">The ID of the user's current application, or null if there is none.</param>
		/// <returns>The reviews that can still be added.</returns>
		public static IReadOnlyList<PendingPeerReview> ForApplication(IReadOnlyList<PendingPeerReview> Pending, string? ApplicationId)
		{
			if (string.IsNullOrEmpty(ApplicationId))
				return [];

			return [.. Pending.Where(Review => string.Equals(Review.ApplicationId, ApplicationId, StringComparison.OrdinalIgnoreCase))];
		}

		/// <summary>
		/// Gets the kept reviews to offer now, leaving out those the user was asked about recently.
		/// </summary>
		/// <param name="Pending">The kept reviews.</param>
		/// <param name="Offered">When each review was last asked about, or put off, while the app runs, by
		/// <see cref="Key"/>, in UTC.</param>
		/// <param name="Now">The current time, in UTC.</param>
		/// <param name="QuietPeriod">How long after that a review is offered again, or null to never offer it again while the
		/// app runs, for offers the app makes by itself.</param>
		/// <returns>The reviews to offer.</returns>
		public static IReadOnlyList<PendingPeerReview> ToOffer(IReadOnlyList<PendingPeerReview> Pending,
			IReadOnlyDictionary<string, DateTime> Offered, DateTime Now, TimeSpan? QuietPeriod)
		{
			return [.. Pending.Where(Review =>
				!Offered.TryGetValue(Key(Review), out DateTime Asked) ||
				(QuietPeriod.HasValue && Now - Asked >= QuietPeriod.Value))];
		}

		/// <summary>
		/// Saves the kept reviews as JSON.
		/// </summary>
		/// <param name="Pending">The kept reviews.</param>
		/// <returns>The JSON.</returns>
		public static string Serialize(IReadOnlyList<PendingPeerReview> Pending)
		{
			return JsonSerializer.Serialize(Pending);
		}

		/// <summary>
		/// Reads kept reviews saved with <see cref="Serialize"/>. Reviews that are missing what is needed to add them are
		/// left out.
		/// </summary>
		/// <param name="Json">The JSON, or null if nothing was saved.</param>
		/// <returns>The kept reviews, or none if the JSON can't be read.</returns>
		public static IReadOnlyList<PendingPeerReview> Deserialize(string? Json)
		{
			if (string.IsNullOrWhiteSpace(Json))
				return [];

			try
			{
				List<PendingPeerReview>? Reviews = JsonSerializer.Deserialize<List<PendingPeerReview>>(Json);
				if (Reviews is null)
					return [];

				return [.. Reviews.Where(Review => Review is not null &&
					!string.IsNullOrEmpty(Review.ApplicationId) &&
					!string.IsNullOrEmpty(Review.ApplicationXml) &&
					!string.IsNullOrEmpty(Review.ReviewerId) &&
					!string.IsNullOrEmpty(Review.ReviewerXml) &&
					!string.IsNullOrEmpty(Review.Signature))];
			}
			catch (JsonException)
			{
				return [];
			}
		}
	}
}
