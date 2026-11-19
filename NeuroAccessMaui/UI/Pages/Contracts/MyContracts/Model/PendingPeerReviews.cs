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
	/// <item><description>A review is kept when the user chooses to add it later, doesn't confirm, or adding it fails. It is
	/// dropped when it was added, or can't be used any more.</description></item>
	/// <item><description>A review is identified by the application and the reviewer. A newer review from the same reviewer
	/// of the same application replaces the older one.</description></item>
	/// <item><description>Only reviews of the user's current application are kept. When the application changes, or there is
	/// none, the others are dropped.</description></item>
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
			return Outcome is PeerReviewOutcome.Later or PeerReviewOutcome.NotConfirmed or PeerReviewOutcome.Failed;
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
		/// Gets the kept reviews that haven't been offered yet, for offers the app makes by itself, so the user isn't asked
		/// about the same review twice while the app is open.
		/// </summary>
		/// <param name="Pending">The kept reviews.</param>
		/// <param name="Offered">The keys of the reviews already offered, see <see cref="Key"/>.</param>
		/// <returns>The reviews to offer.</returns>
		public static IReadOnlyList<PendingPeerReview> NotYetOffered(IReadOnlyList<PendingPeerReview> Pending, IReadOnlyCollection<string> Offered)
		{
			return [.. Pending.Where(Review => !Offered.Contains(Key(Review)))];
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
