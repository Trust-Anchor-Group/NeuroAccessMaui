using NeuroAccessMaui.Resources.Languages;

namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// Decides the row at the bottom of the ID card that shows the user's latest application for a Personal ID: its state,
	/// its stable key, and the word or two that say where a sent application is.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The row's state comes from the application alone, never from the ID the card shows, and is read the same way as the
	/// application status page reads it: a review that names details to change wins, and an application whose automatic
	/// check left details open, or that people have started to confirm, is reviewed by a person. An application that is the
	/// ID the card shows has no row, and one that was not approved stays until the user opens it once. An application that
	/// is not sent never shows on Home (<see cref="ShowsOnHome"/>): it waits in the list of applications, where the user
	/// carries on with it or deletes it, so one the user left half done doesn't follow them around.
	/// </para>
	/// <para>
	/// Texts are given as the names of localized texts. Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class IdApplicationRowMapper
	{
		/// <summary>
		/// The name of the text for an application the provider checks: "Being checked".
		/// </summary>
		public const string CheckingKey = nameof(AppResources.HomeApplicationRowChecking);

		/// <summary>
		/// The name of the text for an application a person reviews: "In review".
		/// </summary>
		public const string InReviewKey = nameof(AppResources.HomeApplicationRowInReview);

		/// <summary>
		/// The name of the text for an application that needs changes: "Needs changes".
		/// </summary>
		public const string NeedsChangesKey = nameof(AppResources.IdCardChipNeedsChanges);

		/// <summary>
		/// The name of the text for an application that was not approved: "Not approved".
		/// </summary>
		public const string NotApprovedKey = nameof(AppResources.HomeApplicationRowNotApproved);

		/// <summary>
		/// The name of the text for an application that ran out of time: "Ran out of time".
		/// </summary>
		public const string RanOutOfTimeKey = nameof(AppResources.HomeApplicationRowRanOutOfTime);

		/// <summary>
		/// The name of the text for an application whose Personal ID is being made: "Almost ready".
		/// </summary>
		public const string FinishingKey = nameof(AppResources.HomeApplicationRowFinishing);

		/// <summary>
		/// Decides the row's state.
		/// </summary>
		/// <param name="Facts">The facts about the application.</param>
		/// <returns>The state, or <see cref="IdApplicationRowState.None"/> when no row shows.</returns>
		public static IdApplicationRowState Map(IdApplicationFacts Facts)
		{
			ArgumentNullException.ThrowIfNull(Facts);

			if (Facts.IsIdentityInUse)
				return IdApplicationRowState.None;

			switch (Facts.Stage)
			{
				case IdCardApplicationStage.Draft:
					return IdApplicationRowState.NotSent;

				case IdCardApplicationStage.Checking:
					if (Facts.ReviewAsksForChanges)
						return IdApplicationRowState.NeedsChanges;

					return Facts.ConfirmedPeerReviews > 0 || Facts.ReviewLeavesDetailsOpen
						? IdApplicationRowState.InReview
						: IdApplicationRowState.Checking;

				case IdCardApplicationStage.NeedsChanges:
					return IdApplicationRowState.NeedsChanges;

				case IdCardApplicationStage.Finishing:
					return IdApplicationRowState.Finishing;

				case IdCardApplicationStage.Rejected:
					if (Facts.ReviewAsksForChanges)
						return IdApplicationRowState.NeedsChanges;

					return Facts.OpenedAfterEnd ? IdApplicationRowState.None : IdApplicationRowState.NotApproved;

				case IdCardApplicationStage.RanOutOfTime:
					return Facts.OpenedAfterEnd ? IdApplicationRowState.None : IdApplicationRowState.RanOutOfTime;

				default:
					return IdApplicationRowState.None;
			}
		}

		/// <summary>
		/// Checks if the application needs changes from the user, also when it is the ID in use and shows no row of its own,
		/// so the item under Needs you still asks for them.
		/// </summary>
		/// <param name="Facts">The facts about the application.</param>
		/// <returns>If the application needs changes.</returns>
		public static bool NeedsChanges(IdApplicationFacts Facts)
		{
			ArgumentNullException.ThrowIfNull(Facts);

			return Map(Facts with { IsIdentityInUse = false }) == IdApplicationRowState.NeedsChanges;
		}

		/// <summary>
		/// Checks if the row for an application could say that it ended without an ID, until the user opens it: the
		/// application was turned down with nothing to change, or it ran out of time. Only then does it matter if the user has
		/// opened it.
		/// </summary>
		/// <param name="Facts">The facts about the application.</param>
		/// <returns>If the row goes away once the user has opened the application.</returns>
		public static bool GoesAwayWhenOpened(IdApplicationFacts Facts)
		{
			ArgumentNullException.ThrowIfNull(Facts);

			if (Facts.IsIdentityInUse)
				return false;

			return Facts.Stage == IdCardApplicationStage.RanOutOfTime ||
				(Facts.Stage == IdCardApplicationStage.Rejected && !Facts.ReviewAsksForChanges);
		}

		/// <summary>
		/// Checks if an application is the ID in use: the stored application made it, or the application's identifier is
		/// that of the ID in use.
		/// </summary>
		/// <param name="InUseId">The identifier of the ID in use, if any.</param>
		/// <param name="ApplicationMadeIt">If the stored application made an identity with that identifier.</param>
		/// <param name="ApplicationId">The identifier of the application, if known.</param>
		/// <returns>If the application is the ID in use.</returns>
		public static bool IsIdentityInUse(string? InUseId, bool ApplicationMadeIt, string? ApplicationId)
		{
			if (string.IsNullOrWhiteSpace(InUseId))
				return false;

			if (ApplicationMadeIt)
				return true;

			return !string.IsNullOrWhiteSpace(ApplicationId) &&
				string.Equals(ApplicationId.Trim(), InUseId.Trim(), StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets the stable key of a state, for automation ids and logs. Keys never change, also if the states are renamed.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <returns>The key, in lower case letters.</returns>
		public static string KeyOf(IdApplicationRowState State)
		{
			return State switch
			{
				IdApplicationRowState.None => "none",
				IdApplicationRowState.NotSent => "notsent",
				IdApplicationRowState.Checking => "checking",
				IdApplicationRowState.InReview => "inreview",
				IdApplicationRowState.NeedsChanges => "needschanges",
				IdApplicationRowState.NotApproved => "notapproved",
				IdApplicationRowState.RanOutOfTime => "ranoutoftime",
				IdApplicationRowState.Finishing => "finishing",
				_ => throw new ArgumentOutOfRangeException(nameof(State), State, "No key is defined for the state.")
			};
		}

		/// <summary>
		/// Checks if Home shows the row's state under the user's ID applications. It does for an application that is sent.
		/// One that is not sent stays in the list of applications, and with the basic ID, the card's Get your Personal ID
		/// carries on with it.
		/// </summary>
		/// <param name="State">The row's state.</param>
		/// <returns>If Home shows the state.</returns>
		public static bool ShowsOnHome(IdApplicationRowState State)
		{
			return State is not (IdApplicationRowState.None or IdApplicationRowState.NotSent);
		}

		/// <summary>
		/// Gets the name of the text that says where a sent application is, in a word or two. What to do next is on the
		/// application's page, one tap away.
		/// </summary>
		/// <param name="State">The row's state.</param>
		/// <returns>The name of the text, or null when Home shows no state (<see cref="ShowsOnHome"/>).</returns>
		public static string? StatusKeyOf(IdApplicationRowState State)
		{
			return State switch
			{
				IdApplicationRowState.Checking => CheckingKey,
				IdApplicationRowState.InReview => InReviewKey,
				IdApplicationRowState.NeedsChanges => NeedsChangesKey,
				IdApplicationRowState.NotApproved => NotApprovedKey,
				IdApplicationRowState.RanOutOfTime => RanOutOfTimeKey,
				IdApplicationRowState.Finishing => FinishingKey,
				_ => null
			};
		}

		/// <summary>
		/// Checks if the row's state is said in the danger colour, because the user has something to do or the application
		/// ended badly. The words always say it too, so the state never rests on colour alone.
		/// </summary>
		/// <param name="State">The row's state.</param>
		/// <returns>If the state is said in the danger colour.</returns>
		public static bool IsWarning(IdApplicationRowState State)
		{
			return State is IdApplicationRowState.NeedsChanges or IdApplicationRowState.NotApproved or IdApplicationRowState.RanOutOfTime;
		}
	}
}
