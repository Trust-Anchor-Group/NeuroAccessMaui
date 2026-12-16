using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Decides what the application status page shows for an application: its state, the step bar and the colour of its
	/// status chip, the timeline, which sections show (<see cref="KycStatusSections"/>), the open and confirmed details, if
	/// the ways to confirm the user are offered, if the application can be withdrawn, and the main action.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The state is read the same way as the ID card on Home (<see cref="IdCardStateMapper"/>), so the card and the page
	/// always agree: a review that names details to change wins over checking, and an application whose automatic check left
	/// details open, or that people have started to confirm, waits for confirmation. Only then are people and review services
	/// offered, and only as an option. The step bar and the chip's tint follow Home's application card
	/// (<see cref="KycApplicationProgress"/>), so needs changes is red on both.
	/// </para>
	/// <para>
	/// An application whose automatic check left details open is in review: an operator checks the open details by hand, and
	/// the page shows them compactly, as chips in one card, with the actions as rows in a card of their own. No text names
	/// the provider.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycStatusRules
	{
		/// <summary>
		/// The most details a folded row, Not confirmed yet or Already confirmed, names under its title. When there are more,
		/// the row ends in "and more", without a count.
		/// </summary>
		public const int MaxSummaryNames = 3;

		/// <summary>
		/// The name of the text that ends a list of details that goes on, with the names as {0}, such as "Name, birth date,
		/// passport and more".
		/// </summary>
		private const string andMoreKey = "KycConfirmedAndMore";

		/// <summary>
		/// Gets the status the Personal ID pages work with. An application sent directly, without a preview, is recorded by
		/// the KYC service as a final application waiting for approval, but the provider is still checking it, so it counts
		/// as waiting for review. A final application made from an approved preview is being finished.
		/// </summary>
		/// <param name="Status">The application's status, as the KYC service resolves it.</param>
		/// <param name="IsDirectApplication">If the application was sent without a preview.</param>
		/// <returns>The status to show and act on.</returns>
		public static IdCardApplicationStatus StatusOf(IdCardApplicationStatus Status, bool IsDirectApplication)
		{
			return IsDirectApplication && Status == IdCardApplicationStatus.FinalPendingApproval
				? IdCardApplicationStatus.PendingReview
				: Status;
		}

		/// <summary>
		/// Gets how many people have confirmed the application shown. The profile counts confirmations only for the
		/// application it holds, so another application shows none.
		/// </summary>
		/// <param name="ShownApplicationId">The identifier of the application the page shows.</param>
		/// <param name="ProfileApplicationId">The identifier of the application the profile holds, if any.</param>
		/// <param name="ProfileCount">How many confirmations the profile counts for its application.</param>
		/// <returns>The number of confirmations of the application shown.</returns>
		public static int ConfirmedCountFor(string? ShownApplicationId, string? ProfileApplicationId, int ProfileCount)
		{
			return KycWithdrawRules.SameApplication(ShownApplicationId, ProfileApplicationId) ? Math.Max(0, ProfileCount) : 0;
		}

		/// <summary>
		/// Gets if the page offers to turn on notifications, so the user hears when the application is decided: only while
		/// the application is checked or the ID is made, only when notifications are off, and only on phones that can ask.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <param name="NotificationsAllowed">If the app may show notifications.</param>
		/// <param name="CanAskForNotifications">If the phone can ask the user to allow notifications.</param>
		/// <returns>If the page shows the offer.</returns>
		public static bool ShowsNotificationsOffer(KycStatusState State, bool NotificationsAllowed, bool CanAskForNotifications)
		{
			return CanAskForNotifications &&
				!NotificationsAllowed &&
				State is KycStatusState.Checking or KycStatusState.WaitingForPeople or KycStatusState.Finishing;
		}

		/// <summary>
		/// Gets the state of an application.
		/// </summary>
		/// <param name="Status">The application's status, as the KYC service resolves it.</param>
		/// <param name="Review">The latest review of the application shown, if any. Pass a review only when it is for that
		/// application (<see cref="IdCardStateMapper.IsFor"/>).</param>
		/// <param name="ConfirmedPeerReviews">How many people have confirmed the user's details.</param>
		/// <returns>The state.</returns>
		public static KycStatusState StateOf(IdCardApplicationStatus Status, ApplicationReview? Review, int ConfirmedPeerReviews)
		{
			bool AsksForChanges = IdCardStateMapper.AsksForChanges(Review);

			switch (IdCardStateMapper.StageOf(Status, false))
			{
				case IdCardApplicationStage.Draft:
					return KycStatusState.NotSent;

				case IdCardApplicationStage.Checking:
					if (AsksForChanges)
						return KycStatusState.NeedsChanges;

					return ConfirmedPeerReviews > 0 || IdCardStateMapper.LeavesDetailsOpen(Review)
						? KycStatusState.WaitingForPeople
						: KycStatusState.Checking;

				case IdCardApplicationStage.NeedsChanges:
					return KycStatusState.NeedsChanges;

				case IdCardApplicationStage.Finishing:
					return KycStatusState.Finishing;

				case IdCardApplicationStage.Rejected:
					return AsksForChanges ? KycStatusState.NeedsChanges : KycStatusState.NotApproved;

				case IdCardApplicationStage.RanOutOfTime:
					return KycStatusState.RanOutOfTime;
			}

			return Status switch
			{
				IdCardApplicationStatus.Approved => KycStatusState.Approved,
				IdCardApplicationStatus.Expired => KycStatusState.Expired,
				IdCardApplicationStatus.Obsoleted => KycStatusState.Replaced,
				IdCardApplicationStatus.Compromised => KycStatusState.Blocked,
				_ => KycStatusState.NotSent
			};
		}

		/// <summary>
		/// Gets the state the application status page shows. It is the state of the application (<see cref="StateOf"/>),
		/// except that an application the server rejected only because its phone number and email address could not be
		/// confirmed (<see cref="KycContactRules.IsOnlyContactRejection"/>) says so, rather than that it needs changes: the
		/// form holds nothing to change, and the codes are asked for before the new application is sent. A review that also
		/// names other details still needs changes.
		/// </summary>
		/// <param name="Status">The application's status, as the KYC service resolves it.</param>
		/// <param name="Review">The latest review of the application shown, if any. Pass a review only when it is for that
		/// application (<see cref="IdCardStateMapper.IsFor"/>).</param>
		/// <param name="ConfirmedPeerReviews">How many people have confirmed the user's details.</param>
		/// <returns>The state.</returns>
		public static KycStatusState StatusPageStateOf(IdCardApplicationStatus Status, ApplicationReview? Review, int ConfirmedPeerReviews)
		{
			KycStatusState State = StateOf(Status, Review, ConfirmedPeerReviews);

			return State == KycStatusState.NeedsChanges && KycContactRules.IsOnlyContactRejection(Review)
				? KycStatusState.ContactNotConfirmed
				: State;
		}

		/// <summary>
		/// Gets the stable key of a state, for automation ids and logs. Keys never change, also if the states are renamed.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <returns>The key, in lower case letters.</returns>
		public static string KeyOf(KycStatusState State)
		{
			return State switch
			{
				KycStatusState.NotSent => "notsent",
				KycStatusState.Checking => "checking",
				KycStatusState.WaitingForPeople => "waitingforpeople",
				KycStatusState.NeedsChanges => "needschanges",
				KycStatusState.Finishing => "finishing",
				KycStatusState.NotApproved => "notapproved",
				KycStatusState.Approved => "approved",
				KycStatusState.Expired => "expired",
				KycStatusState.Replaced => "replaced",
				KycStatusState.Blocked => "blocked",
				KycStatusState.LoadFailed => "error",
				KycStatusState.RanOutOfTime => "ranoutoftime",
				KycStatusState.ContactNotConfirmed => "contactnotconfirmed",
				_ => throw new ArgumentOutOfRangeException(nameof(State), State, "No key is defined for the state.")
			};
		}

		/// <summary>
		/// Gets the phase of a state, as Home's application card names it, for the step bar and the chip's tint
		/// (<see cref="KycApplicationProgress"/>): checking, in review while the application waits for confirmation, needs
		/// changes, and finishing while the ID is made.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <returns>The phase, or <see cref="KycApplicationPhase.None"/> for a state that is not a running application.</returns>
		public static KycApplicationPhase PhaseOf(KycStatusState State)
		{
			return State switch
			{
				KycStatusState.Checking => KycApplicationPhase.Checking,
				KycStatusState.WaitingForPeople => KycApplicationPhase.InReview,
				KycStatusState.NeedsChanges => KycApplicationPhase.NeedsChanges,
				KycStatusState.Finishing => KycApplicationPhase.Finishing,
				_ => KycApplicationPhase.None
			};
		}

		/// <summary>
		/// Gets if the page shows the step bar: only for an application that is sent and not finished, as on Home.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <returns>If the step bar shows.</returns>
		public static bool ShowsStepBar(KycStatusState State)
		{
			return KycApplicationProgress.IsRunning(PhaseOf(State));
		}

		/// <summary>
		/// Gets the tint of the status chip, the same as on Home's application card and the ID card: blue while the
		/// application is checked, orange in review, red when it needs changes or has ended badly, and teal while the ID is
		/// made and once it is ready. The chip always has a text too, so the state never rests on colour alone.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <returns>The tint.</returns>
		public static Tint TintOf(KycStatusState State)
		{
			KycApplicationPhase Phase = PhaseOf(State);
			if (KycApplicationProgress.IsRunning(Phase))
				return KycApplicationProgress.TintOf(Phase);

			return State switch
			{
				KycStatusState.Approved => Tint.Teal,
				KycStatusState.NotApproved or KycStatusState.Expired or KycStatusState.Blocked or KycStatusState.RanOutOfTime or
					KycStatusState.ContactNotConfirmed => Tint.Red,
				_ => Tint.Grey
			};
		}

		/// <summary>
		/// Gets the steps of the timeline of an application. Right after sending: sent, checked automatically, and the ID is
		/// ready. While the ID is made, and once it is ready: sent, checked, and the ID is ready. An application that waits
		/// for confirmation has no timeline, since the step bar and the details still open say where it is. An application
		/// that is not sent, needs changes or has ended has none either, since the page says what to do instead.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <returns>The steps in order, or an empty list when the page shows no timeline.</returns>
		public static IReadOnlyList<KycTimelineStep> StepsOf(KycStatusState State)
		{
			return State switch
			{
				KycStatusState.Checking =>
					new KycTimelineStep[] { KycTimelineStep.Sent, KycTimelineStep.CheckedAutomatically, KycTimelineStep.Ready },
				KycStatusState.Finishing or KycStatusState.Approved =>
					new KycTimelineStep[] { KycTimelineStep.Sent, KycTimelineStep.Checked, KycTimelineStep.Ready },
				_ => Array.Empty<KycTimelineStep>()
			};
		}

		/// <summary>
		/// Gets where the application is on each step of its timeline, see <see cref="StepsOf"/>.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <returns>One state per step, in order, or an empty list when the page shows no timeline.</returns>
		public static IReadOnlyList<KycTimelineStepState> TimelineOf(KycStatusState State)
		{
			return State switch
			{
				KycStatusState.Checking =>
					new KycTimelineStepState[] { KycTimelineStepState.Done, KycTimelineStepState.Current, KycTimelineStepState.Upcoming },
				KycStatusState.Finishing =>
					new KycTimelineStepState[] { KycTimelineStepState.Done, KycTimelineStepState.Done, KycTimelineStepState.Current },
				KycStatusState.Approved =>
					new KycTimelineStepState[] { KycTimelineStepState.Done, KycTimelineStepState.Done, KycTimelineStepState.Done },
				_ => Array.Empty<KycTimelineStepState>()
			};
		}

		/// <summary>
		/// Gets if the page offers to ask people who know the user to confirm their details: only once the automatic check left
		/// details open (<see cref="IdCardStateMapper.LeavesDetailsOpen"/>), never on the phone's own count of confirmations
		/// alone, and only when the provider has peer review on and asks for at least one reviewer. It is always an option,
		/// never a demand.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <param name="DetailsOpen">If the automatic check of the application left details open.</param>
		/// <param name="ProviderAllowsPeerReview">If the provider has peer review on.</param>
		/// <param name="ReviewersNeeded">How many reviewers the provider asks for.</param>
		/// <returns>If people are offered.</returns>
		public static bool ShowsPeerReview(KycStatusState State, bool DetailsOpen, bool ProviderAllowsPeerReview, int ReviewersNeeded)
		{
			return DetailsOpen &&
				ProviderAllowsPeerReview &&
				ReviewersNeeded > 0 &&
				State == KycStatusState.WaitingForPeople;
		}

		/// <summary>
		/// Gets if the page offers review services: only once the automatic check left details open, and only when the
		/// provider lists some.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <param name="DetailsOpen">If the automatic check of the application left details open.</param>
		/// <param name="ServiceCount">How many review services the provider lists.</param>
		/// <returns>If services are offered.</returns>
		public static bool ShowsServices(KycStatusState State, bool DetailsOpen, int ServiceCount)
		{
			return DetailsOpen && ServiceCount > 0 && State == KycStatusState.WaitingForPeople;
		}

		/// <summary>
		/// Gets how many confirmations the page says have come, of how many the provider asks for. The count is what the
		/// server counts, and never goes past what is needed on the page.
		/// </summary>
		/// <param name="Counted">The confirmations the server counts for the application.</param>
		/// <param name="Needed">How many the provider asks for.</param>
		/// <returns>The confirmations to show.</returns>
		public static int ConfirmationsShown(int Counted, int Needed)
		{
			return Math.Clamp(Counted, 0, Math.Max(Needed, 0));
		}

		/// <summary>
		/// Names the details of a folded row, Not confirmed yet or Already confirmed, under its title: at most
		/// <see cref="MaxSummaryNames"/> by name, joined with commas and a localized "and", and when there are more, the first
		/// <see cref="MaxSummaryNames"/> and then "and more", such as "Name, birth date, passport and more". The row gives no
		/// count. The names after the first read as part of the sentence (<see cref="KycApplicationNews.InSentence"/>).
		/// </summary>
		/// <param name="Names">The names of the details, in the order the page lists them. Empty ones are left out.</param>
		/// <param name="Culture">The culture of the app's texts.</param>
		/// <param name="Localize">Gets a localized text by its name, with its values put in.</param>
		/// <returns>The names, or an empty text when there are none.</returns>
		public static string DetailsSummary(IReadOnlyList<string> Names, CultureInfo Culture, Func<string, object[], string> Localize)
		{
			ArgumentNullException.ThrowIfNull(Names);
			ArgumentNullException.ThrowIfNull(Culture);
			ArgumentNullException.ThrowIfNull(Localize);

			List<string> Kept = new List<string>();
			foreach (string Name in Names)
			{
				if (!string.IsNullOrWhiteSpace(Name))
					Kept.Add(Kept.Count == 0 ? Name.Trim() : KycApplicationNews.InSentence(Name, Culture));
			}

			if (Kept.Count <= MaxSummaryNames)
				return KycApplicationNews.JoinAnd(Kept, Localize);

			return Localize(andMoreKey, [string.Join(", ", Kept.Take(MaxSummaryNames))]);
		}

		/// <summary>
		/// Makes the items of a card of details, in the order given, which for the details the automatic check left open is
		/// the order of the review: details first, then photos (<see cref="KycReviewDetails.Build"/>). The open details show as
		/// chips; the confirmed ones as rows, where a line separates each row from the one above it.
		/// </summary>
		/// <param name="Details">The details, in order.</param>
		/// <param name="BelowAnotherRow">If the rows follow another row in the same card, so the first one has a line above it
		/// too.</param>
		/// <returns>The rows.</returns>
		public static IReadOnlyList<KycStatusDetailRow> RowsOf(IReadOnlyList<KycReviewDetailItem> Details, bool BelowAnotherRow)
		{
			ArgumentNullException.ThrowIfNull(Details);

			List<KycStatusDetailRow> Rows = new List<KycStatusDetailRow>(Details.Count);
			foreach (KycReviewDetailItem Detail in Details)
				Rows.Add(new KycStatusDetailRow(Detail, BelowAnotherRow || Rows.Count > 0));

			return Rows;
		}

		/// <summary>
		/// Gets the confirmed details the Already confirmed row names and unfolds to: only details and photos the user gave,
		/// such as a phone number, an email address or an address, in the order given. The chat address and the device, which
		/// the app adds itself, and the ID's own attributes, which the server adds, are never among them
		/// (<see cref="IdCardStateMapper.TechnicalClaims"/>).
		/// </summary>
		/// <param name="Confirmed">The details the automatic check confirmed, in order.</param>
		/// <returns>The details to show.</returns>
		public static IReadOnlyList<KycReviewDetailItem> AlreadyConfirmedOf(IReadOnlyList<KycReviewDetailItem> Confirmed)
		{
			ArgumentNullException.ThrowIfNull(Confirmed);

			return Confirmed
				.Where(Detail => Detail is not null && (Detail.IsPhoto || IdCardStateMapper.IsUserDetail(Detail.Mapping)))
				.ToList();
		}

		/// <summary>
		/// Gets which sections the page shows. An application that waits for confirmation with details open is in review: the
		/// page shows one card of the details, with the Not confirmed yet row and, when anything was confirmed, the Already
		/// confirmed row, each folded, and a card of the application with rows to see what was sent, to send it again without
		/// the unconfirmed details, and to withdraw it. While a review service works on the application, the service shows
		/// instead of the card of the details, and the application can't be sent again. An application sent with the
		/// document's chip read is never sent again without details, as its chip check goes only with that application. Every
		/// other state keeps the quiet links to see what was sent and to withdraw.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <param name="OpenDetails">How many details and photos the automatic check left open.</param>
		/// <param name="ConfirmedDetails">How many details and photos the Already confirmed row would name
		/// (<see cref="AlreadyConfirmedOf"/>).</param>
		/// <param name="ServiceWorks">If a review service works on the application now.</param>
		/// <param name="MayWithdraw">If the application can be withdrawn now.</param>
		/// <param name="CarriesChipCheck">If the application was sent with the document's chip read.</param>
		/// <returns>The sections.</returns>
		public static KycStatusSections SectionsOf(KycStatusState State, int OpenDetails, int ConfirmedDetails, bool ServiceWorks, bool MayWithdraw,
			bool CarriesChipCheck)
		{
			bool InReview = State == KycStatusState.WaitingForPeople && OpenDetails > 0;
			bool ShowsOpenDetails = InReview && !ServiceWorks;

			return new KycStatusSections(
				InReview,
				ShowsOpenDetails,
				ShowsOpenDetails && ConfirmedDetails > 0,
				InReview && MayWithdraw && !ServiceWorks && !CarriesChipCheck,
				InReview && MayWithdraw,
				!InReview && ShowsActionAsLink(State),
				!InReview && MayWithdraw);
		}

		/// <summary>
		/// Gets if the user can withdraw the application: only a sent application that the provider still checks. Once it
		/// is approved and the ID is being made, it can no longer be withdrawn.
		/// </summary>
		/// <param name="Status">The application's status, as the KYC service resolves it.</param>
		/// <param name="HasPendingApplication">If the profile holds the application shown, as it was sent.</param>
		/// <returns>If the page offers to withdraw it.</returns>
		public static bool CanWithdraw(IdCardApplicationStatus Status, bool HasPendingApplication)
		{
			return HasPendingApplication &&
				Status is IdCardApplicationStatus.PendingReview or IdCardApplicationStatus.PreviewPendingReview;
		}

		/// <summary>
		/// Gets if the page's action is a quiet link in the page rather than the main button at the bottom: seeing what was
		/// sent, while the application is checked, waits for confirmation or the ID is made, is never the main thing to do.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <returns>If the action is a quiet link.</returns>
		public static bool ShowsActionAsLink(KycStatusState State)
		{
			return ActionOf(State) == KycStatusAction.SeeWhatYouSent;
		}

		/// <summary>
		/// Gets the main action of the page.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <returns>The action.</returns>
		public static KycStatusAction ActionOf(KycStatusState State)
		{
			return State switch
			{
				KycStatusState.NotSent => KycStatusAction.Continue,
				KycStatusState.Checking or KycStatusState.WaitingForPeople or KycStatusState.Finishing => KycStatusAction.SeeWhatYouSent,
				KycStatusState.NeedsChanges => KycStatusAction.FixAndSend,
				KycStatusState.ContactNotConfirmed => KycStatusAction.ConfirmContact,
				KycStatusState.Approved => KycStatusAction.ShowId,
				KycStatusState.LoadFailed => KycStatusAction.TryAgain,
				_ => KycStatusAction.ApplyAgain
			};
		}
	}
}
