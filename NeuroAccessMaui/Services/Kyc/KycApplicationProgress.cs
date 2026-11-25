using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// The progress rule of a sent application for a Personal ID: its phase, which of the four steps it has reached, the
	/// tint of that step and of the state chip, and the words for each. The steps are sent, automatic check, in review and
	/// ready. The application card on Home draws them with the kit's <c>StepBar</c>, and the application status page can do
	/// the same.
	/// </summary>
	/// <remarks>
	/// <para>
	/// An application that needs changes stays on the in review step, drawn in red, since it goes back to review once it is
	/// sent again. An application whose ID is being made is on the ready step. The phase is read the same way as the ID
	/// card's state (<see cref="IdCardStateMapper"/>), so Home, Profile and the status page agree.
	/// </para>
	/// <para>
	/// Texts are given as the names of localized texts. Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycApplicationProgress
	{
		/// <summary>
		/// The number of steps: sent, automatic check, in review and ready.
		/// </summary>
		public const int StepCount = 4;

		/// <summary>
		/// The first step: the application was sent.
		/// </summary>
		public const int SentStep = 1;

		/// <summary>
		/// The second step: the provider checks the application automatically.
		/// </summary>
		public const int AutomaticCheckStep = 2;

		/// <summary>
		/// The third step: the application waits for a final check, or for the user's changes.
		/// </summary>
		public const int InReviewStep = 3;

		/// <summary>
		/// The last step: the ID is being made, or is ready.
		/// </summary>
		public const int ReadyStep = 4;

		/// <summary>
		/// The name of the text that says a step for screen readers, with the step as {0}, the number of steps as {1} and the
		/// step's name as {2}, such as "Step 3 of 4: In review".
		/// </summary>
		public const string SpokenStepKey = "ContractStepOf";

		/// <summary>
		/// Gets the phase of the application the ID card's state comes from, for a user without a usable Personal ID. Only
		/// the states of a sent application that is not finished have one.
		/// </summary>
		/// <param name="State">The ID card's state.</param>
		/// <returns>The phase, or <see cref="KycApplicationPhase.None"/> when no sent application decides the card.</returns>
		public static KycApplicationPhase PhaseOf(IdCardState State)
		{
			return State switch
			{
				IdCardState.Checking => KycApplicationPhase.Checking,
				IdCardState.WaitingForPeople => KycApplicationPhase.InReview,
				IdCardState.NeedsChanges => KycApplicationPhase.NeedsChanges,
				IdCardState.Finishing => KycApplicationPhase.Finishing,
				_ => KycApplicationPhase.None
			};
		}

		/// <summary>
		/// Gets the phase of an application on its own, without the identity in use, such as a new application of a user who
		/// has a verified Personal ID. The ID card decides it (<see cref="IdCardStateMapper.Map"/>), as for a user without an
		/// identity: a review that names details to change wins, and an application whose automatic check left details open,
		/// or that people have started to confirm, is in review.
		/// </summary>
		/// <param name="Stage">Where the application is.</param>
		/// <param name="AsksForChanges">If the reviewer's latest answer lists details or photos to change
		/// (<see cref="IdCardStateMapper.AsksForChanges"/>).</param>
		/// <param name="LeavesDetailsOpen">If the automatic check of the application left details open
		/// (<see cref="IdCardStateMapper.LeavesDetailsOpen"/>), for that application.</param>
		/// <param name="ConfirmedPeerReviews">How many people have confirmed the application.</param>
		/// <returns>The phase, or <see cref="KycApplicationPhase.None"/> when the application is not sent, was turned down
		/// with nothing to change, or has ended.</returns>
		public static KycApplicationPhase PhaseOf(IdCardApplicationStage Stage, bool AsksForChanges, bool LeavesDetailsOpen, int ConfirmedPeerReviews)
		{
			// Without an identity in use, only the application can decide the ID card, so its state is the application's.
			IdCardFacts Facts = new()
			{
				IdentityStatus = IdCardIdentityStatus.None,
				ApplicationStage = Stage,
				ReviewAsksForChanges = AsksForChanges,
				ReviewLeavesDetailsOpen = LeavesDetailsOpen,
				ConfirmedPeerReviews = ConfirmedPeerReviews
			};

			return PhaseOf(IdCardStateMapper.Map(Facts));
		}

		/// <summary>
		/// Gets the phase of the new application of a user who has a verified Personal ID, which a row at the bottom of the
		/// ID card shows. An application that the identity in use was made from is not a new one: right after it is approved,
		/// the app can still keep it as waiting for approval, while the ID card already shows the identity.
		/// </summary>
		/// <param name="Stage">Where the application is.</param>
		/// <param name="AsksForChanges">If the reviewer's latest answer lists details or photos to change
		/// (<see cref="IdCardStateMapper.AsksForChanges"/>).</param>
		/// <param name="LeavesDetailsOpen">If the automatic check of the application left details open
		/// (<see cref="IdCardStateMapper.LeavesDetailsOpen"/>), for that application.</param>
		/// <param name="ConfirmedPeerReviews">How many people have confirmed the application.</param>
		/// <param name="IsIdentityInUse">If the application is the identity in use, by one of the identities made from it.</param>
		/// <returns>The phase, as <see cref="PhaseOf(IdCardApplicationStage, bool, bool, int)"/> gives it, or
		/// <see cref="KycApplicationPhase.None"/> when the application is the identity in use.</returns>
		public static KycApplicationPhase RenewalPhaseOf(IdCardApplicationStage Stage, bool AsksForChanges, bool LeavesDetailsOpen,
			int ConfirmedPeerReviews, bool IsIdentityInUse)
		{
			if (IsIdentityInUse)
				return KycApplicationPhase.None;

			return PhaseOf(Stage, AsksForChanges, LeavesDetailsOpen, ConfirmedPeerReviews);
		}

		/// <summary>
		/// Gets if an application in a phase is sent and not finished, so Home shows it.
		/// </summary>
		/// <param name="Phase">The phase.</param>
		/// <returns>If the application is running.</returns>
		public static bool IsRunning(KycApplicationPhase Phase)
		{
			return Phase != KycApplicationPhase.None;
		}

		/// <summary>
		/// Gets the step an application in a phase is on, counted from 1. Steps before it are done, and steps after it are
		/// still to come.
		/// </summary>
		/// <param name="Phase">The phase.</param>
		/// <returns>The step: <see cref="AutomaticCheckStep"/> while it is checked, <see cref="InReviewStep"/> in review and
		/// when it needs changes, <see cref="ReadyStep"/> while the ID is made, and 0 when no application is running.</returns>
		public static int StepOf(KycApplicationPhase Phase)
		{
			return Phase switch
			{
				KycApplicationPhase.Checking => AutomaticCheckStep,
				KycApplicationPhase.InReview => InReviewStep,
				KycApplicationPhase.NeedsChanges => InReviewStep,
				KycApplicationPhase.Finishing => ReadyStep,
				_ => 0
			};
		}

		/// <summary>
		/// Gets the tint of the state chip and of the current step: blue while the application is checked, orange in review,
		/// red when it needs changes, and teal while the ID is made. The chip always has a text too, so the state never rests
		/// on colour alone.
		/// </summary>
		/// <param name="Phase">The phase.</param>
		/// <returns>The tint, grey when no application is running.</returns>
		public static Tint TintOf(KycApplicationPhase Phase)
		{
			return Phase switch
			{
				KycApplicationPhase.Checking => Tint.Blue,
				KycApplicationPhase.InReview => Tint.Orange,
				KycApplicationPhase.NeedsChanges => Tint.Red,
				KycApplicationPhase.Finishing => Tint.Teal,
				_ => Tint.Grey
			};
		}

		/// <summary>
		/// Gets the stable key of a phase, for automation ids and logs. Keys never change, also if the phases are renamed.
		/// </summary>
		/// <param name="Phase">The phase.</param>
		/// <returns>The key, in lower case letters.</returns>
		public static string KeyOf(KycApplicationPhase Phase)
		{
			return Phase switch
			{
				KycApplicationPhase.None => "none",
				KycApplicationPhase.Checking => "checking",
				KycApplicationPhase.InReview => "inreview",
				KycApplicationPhase.NeedsChanges => "needschanges",
				KycApplicationPhase.Finishing => "finishing",
				_ => throw new ArgumentOutOfRangeException(nameof(Phase), Phase, "No key is defined for the phase.")
			};
		}

		/// <summary>
		/// Gets the text of the state chip, the same words as the ID card's chip.
		/// </summary>
		/// <param name="Phase">The phase.</param>
		/// <returns>The name of the text, or null when no application is running.</returns>
		public static string? ChipKey(KycApplicationPhase Phase)
		{
			return Phase switch
			{
				KycApplicationPhase.Checking => "IdCardChipChecking",
				KycApplicationPhase.InReview => "IdCardChipWaitingConfirmation",
				KycApplicationPhase.NeedsChanges => "IdCardChipNeedsChanges",
				KycApplicationPhase.Finishing => "IdCardChipFinishing",
				_ => null
			};
		}

		/// <summary>
		/// Gets the name of a step, as screen readers say it.
		/// </summary>
		/// <param name="Step">The step, from <see cref="SentStep"/> to <see cref="ReadyStep"/>.</param>
		/// <returns>The name of the text: "Sent", "Automatic check", "In review" or "Ready".</returns>
		/// <exception cref="ArgumentOutOfRangeException">When the step is not one of the four.</exception>
		public static string StepNameKey(int Step)
		{
			return Step switch
			{
				SentStep => "KycTimelineSent",
				AutomaticCheckStep => "KycProgressAutomaticCheck",
				InReviewStep => "IdCardChipWaitingConfirmation",
				ReadyStep => "KycProgressReady",
				_ => throw new ArgumentOutOfRangeException(nameof(Step), Step, "There is no such step.")
			};
		}

		/// <summary>
		/// Gets the name of the step an application in a phase is on, as screen readers say it. An application that needs
		/// changes is on the in review step, and its name says that it needs changes.
		/// </summary>
		/// <param name="Phase">The phase.</param>
		/// <returns>The name of the text, or null when no application is running.</returns>
		public static string? SpokenStepNameKey(KycApplicationPhase Phase)
		{
			if (Phase == KycApplicationPhase.None)
				return null;

			return Phase == KycApplicationPhase.NeedsChanges ? "IdCardChipNeedsChanges" : StepNameKey(StepOf(Phase));
		}

		/// <summary>
		/// Says the step an application in a phase is on, for screen readers, such as "Step 3 of 4: In review".
		/// </summary>
		/// <param name="Phase">The phase.</param>
		/// <param name="Localize">Gets a localized text by its name, with its values put in.</param>
		/// <returns>The text, or an empty string when no application is running.</returns>
		public static string SpokenStep(KycApplicationPhase Phase, Func<string, object[], string> Localize)
		{
			string? NameKey = SpokenStepNameKey(Phase);
			if (NameKey is null)
				return string.Empty;

			string Name = Localize(NameKey, Array.Empty<object>());
			return Localize(SpokenStepKey, [StepOf(Phase), StepCount, Name]);
		}
	}
}
