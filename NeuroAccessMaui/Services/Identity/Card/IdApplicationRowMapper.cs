namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// Decides the row at the bottom of the ID card that shows the user's latest application for a Personal ID: its state,
	/// its stable key, its title and its words, and where a tap leads.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The row's state comes from the application alone, never from the ID the card shows, and is read the same way as the
	/// application status page reads it: a review that names details to change wins, and an application whose automatic
	/// check left details open, or that people have started to confirm, is reviewed by a person. An application that is the
	/// ID the card shows has no row, and one that was not approved stays until the user opens it once.
	/// </para>
	/// <para>
	/// Texts are given as the names of localized texts. Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class IdApplicationRowMapper
	{
		/// <summary>
		/// The name of the text that titles the row under the basic ID, or under no ID: "Personal ID application".
		/// </summary>
		public const string ApplicationTitleKey = "HomeApplicationTitle";

		/// <summary>
		/// The name of the text that titles the row under a Personal ID: "New Personal ID".
		/// </summary>
		public const string NewPersonalIdTitleKey = "HomeApplicationRenewal";

		/// <summary>
		/// The name of the text for an application that is not sent, when the next step is not known: "Not sent".
		/// </summary>
		public const string NotSentKey = "IdCardChipNotSent";

		/// <summary>
		/// The name of the text for an application that is not sent, with the next step as {0}: "Not sent. Next: {0}".
		/// </summary>
		public const string NotSentNextKey = "HomeApplicationRowNotSentNext";

		/// <summary>
		/// The name of the text for an application the provider checks: "Checking automatically".
		/// </summary>
		public const string CheckingKey = "HomeApplicationRowChecking";

		/// <summary>
		/// The name of the text for an application a person reviews: "An operator is reviewing it".
		/// </summary>
		public const string InReviewKey = "HomeApplicationRowInReview";

		/// <summary>
		/// The name of the text for an application that needs changes: "Needs changes".
		/// </summary>
		public const string NeedsChangesKey = "IdCardChipNeedsChanges";

		/// <summary>
		/// The name of the text for an application that was not approved, under the basic ID or no ID: "Not approved. Tap to
		/// see why and apply again".
		/// </summary>
		public const string NotApprovedKey = "HomeApplicationRowNotApproved";

		/// <summary>
		/// The name of the text for an application that was not approved, under a Personal ID: "Not approved. Your current ID
		/// still works".
		/// </summary>
		public const string NotApprovedKeepsIdKey = "HomeApplicationRowNotApprovedKeepsId";

		/// <summary>
		/// The name of the text for an application that ran out of time: "Ran out of time. Apply again with your passport".
		/// </summary>
		public const string RanOutOfTimeKey = "HomeApplicationRowRanOutOfTime";

		/// <summary>
		/// The name of the text for an application whose Personal ID is being made: "Almost ready".
		/// </summary>
		public const string FinishingKey = "HomeApplicationRowFinishing";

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
		/// Gets the name of the row's title: "New Personal ID" under a Personal ID, which the new application would replace,
		/// and "Personal ID application" under the basic ID, an ID that can't be used, or no ID.
		/// </summary>
		/// <param name="CardState">The state of the ID card the row is under.</param>
		/// <returns>The name of the text.</returns>
		public static string TitleKeyOf(IdCardState CardState)
		{
			return IdCardStateMapper.IsPersonalId(CardState) ? NewPersonalIdTitleKey : ApplicationTitleKey;
		}

		/// <summary>
		/// Gets the name of the text that says the row's state. An application that was not approved says what it means for
		/// the ID the user has: under a Personal ID, that it still works, and otherwise, how to apply again.
		/// </summary>
		/// <param name="State">The row's state.</param>
		/// <param name="CardState">The state of the ID card the row is under.</param>
		/// <param name="HasNextStep">If the next step of an application that is not sent is known.</param>
		/// <returns>The name of the text, or null when no row shows.</returns>
		public static string? StatusKeyOf(IdApplicationRowState State, IdCardState CardState, bool HasNextStep)
		{
			return State switch
			{
				IdApplicationRowState.NotSent => HasNextStep ? NotSentNextKey : NotSentKey,
				IdApplicationRowState.Checking => CheckingKey,
				IdApplicationRowState.InReview => InReviewKey,
				IdApplicationRowState.NeedsChanges => NeedsChangesKey,
				// Only a Personal ID that can still be used keeps working; an expired one doesn't.
				IdApplicationRowState.NotApproved => CardState is IdCardState.Verified or IdCardState.ExpiresSoon ? NotApprovedKeepsIdKey : NotApprovedKey,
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

		/// <summary>
		/// Checks if a tap on the row continues the form, as for an application that is not sent. Any other row opens the
		/// application's status.
		/// </summary>
		/// <param name="State">The row's state.</param>
		/// <returns>If a tap continues the form.</returns>
		public static bool ContinuesForm(IdApplicationRowState State)
		{
			return State == IdApplicationRowState.NotSent;
		}

		/// <summary>
		/// Gets the title of the next step of an application that is not sent: the first page the form shows that the user
		/// has not finished. A page without a title can't be named, and when every page is finished, only sending is left.
		/// </summary>
		/// <param name="Pages">The pages of the form, in order.</param>
		/// <returns>The title, or null when the next step can't be told.</returns>
		public static string? NextPageTitle(IReadOnlyList<IdApplicationDraftPage> Pages)
		{
			ArgumentNullException.ThrowIfNull(Pages);

			foreach (IdApplicationDraftPage Page in Pages)
			{
				if (Page is null || !Page.IsVisible || Page.IsFinished)
					continue;

				return string.IsNullOrWhiteSpace(Page.Title) ? null : Page.Title.Trim();
			}

			return null;
		}
	}
}
