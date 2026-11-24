using System;
using System.Collections.Generic;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Decides what the application status page shows for an application: its state, the colour of its status chip, the
	/// timeline, if the ways to confirm the user are offered, if the application can be withdrawn, and the main action.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The state is read the same way as the ID card on Home (<see cref="IdCardStateMapper"/>), so the card and the page
	/// always agree: a review that names details to change wins over checking, and an application whose automatic check left
	/// details open, or that people have started to confirm, waits for confirmation. Only then are people and review services
	/// offered, and only as an option.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycStatusRules
	{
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
				_ => throw new ArgumentOutOfRangeException(nameof(State), State, "No key is defined for the state.")
			};
		}

		/// <summary>
		/// Gets the tint of the status chip, the same as on the ID card. The chip always has a text too, so the state never
		/// rests on colour alone.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <returns>The tint.</returns>
		public static Tint TintOf(KycStatusState State)
		{
			return State switch
			{
				KycStatusState.Checking => Tint.Blue,
				KycStatusState.WaitingForPeople or KycStatusState.NeedsChanges => Tint.Orange,
				KycStatusState.Finishing or KycStatusState.Approved => Tint.Teal,
				KycStatusState.NotApproved or KycStatusState.Expired or KycStatusState.Blocked => Tint.Red,
				_ => Tint.Grey
			};
		}

		/// <summary>
		/// Gets the steps of the timeline of an application. Right after sending: sent, checked automatically, and the ID is
		/// ready. When the automatic check left details open, a step waits for the last details before the ID is ready. While
		/// the ID is made, and once it is ready: sent, checked, and the ID is ready. An application that is not sent, needs
		/// changes or has ended has no timeline, since the page says what to do instead.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <returns>The steps in order, or an empty list when the page shows no timeline.</returns>
		public static IReadOnlyList<KycTimelineStep> StepsOf(KycStatusState State)
		{
			return State switch
			{
				KycStatusState.Checking =>
					new KycTimelineStep[] { KycTimelineStep.Sent, KycTimelineStep.CheckedAutomatically, KycTimelineStep.Ready },
				KycStatusState.WaitingForPeople =>
					new KycTimelineStep[]
					{
						KycTimelineStep.Sent, KycTimelineStep.CheckedAutomatically, KycTimelineStep.WaitingForLastDetails, KycTimelineStep.Ready
					},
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
				KycStatusState.WaitingForPeople =>
					new KycTimelineStepState[]
					{
						KycTimelineStepState.Done, KycTimelineStepState.Done, KycTimelineStepState.Current, KycTimelineStepState.Upcoming
					},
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
		/// Gets how much of an application the automatic check confirmed, which picks the page's heading.
		/// </summary>
		/// <param name="Confirmed">How many details were confirmed.</param>
		/// <param name="Open">How many details are still open.</param>
		/// <returns>Most when more were confirmed than are open, some when at least one was, and none otherwise.</returns>
		public static KycConfirmedShare ShareOf(int Confirmed, int Open)
		{
			if (Confirmed <= 0)
				return KycConfirmedShare.None;

			return Confirmed > Open ? KycConfirmedShare.Most : KycConfirmedShare.Some;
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
				KycStatusState.Approved => KycStatusAction.ShowId,
				KycStatusState.LoadFailed => KycStatusAction.TryAgain,
				_ => KycStatusAction.ApplyAgain
			};
		}
	}
}
