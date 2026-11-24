using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks what the application status page shows for each state of an application for a Personal ID.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycStatusRulesTests
{
	/// <summary>Says an application that is saved but not sent, or only reserved for the chip read, is not sent.</summary>
	[TestMethod]
	public void Test_01_NotSent_DraftOrReserved()
	{
		Assert.AreEqual(KycStatusState.NotSent, KycStatusRules.StateOf(IdCardApplicationStatus.None, null, 0));
		Assert.AreEqual(KycStatusState.NotSent, KycStatusRules.StateOf(IdCardApplicationStatus.ReservedPreview, null, 0));
	}

	/// <summary>Says a sent application, or a sent preview, is being checked while nobody has confirmed it.</summary>
	[TestMethod]
	public void Test_02_Checking_SentApplication()
	{
		Assert.AreEqual(KycStatusState.Checking, KycStatusRules.StateOf(IdCardApplicationStatus.PendingReview, null, 0));
		Assert.AreEqual(KycStatusState.Checking, KycStatusRules.StateOf(IdCardApplicationStatus.PreviewPendingReview, null, 0));
	}

	/// <summary>Waits for confirmation once at least one person has confirmed the user, as the ID card does.</summary>
	[TestMethod]
	public void Test_03_WaitingForPeople_AfterFirstConfirmation()
	{
		Assert.AreEqual(KycStatusState.WaitingForPeople, KycStatusRules.StateOf(IdCardApplicationStatus.PendingReview, null, 1));
		Assert.AreEqual(KycStatusState.WaitingForPeople, KycStatusRules.StateOf(IdCardApplicationStatus.PreviewPendingReview, null, 2));
	}

	/// <summary>Waits for confirmation when the automatic check left details open with nothing wrong, and keeps checking
	/// before that result has come or when it left nothing open.</summary>
	[TestMethod]
	public void Test_03a_WaitingForPeople_WhenDetailsAreOpen()
	{
		ApplicationReview Open = new() { Code = "ManualReview", UnvalidatedClaims = ["ADDR"], ValidatedClaims = ["FIRST"] };
		ApplicationReview NothingOpen = new() { Code = "ManualReview" };

		Assert.AreEqual(KycStatusState.WaitingForPeople, KycStatusRules.StateOf(IdCardApplicationStatus.PendingReview, Open, 0));
		Assert.AreEqual(KycStatusState.WaitingForPeople, KycStatusRules.StateOf(IdCardApplicationStatus.PreviewPendingReview, Open, 0));
		Assert.AreEqual(KycStatusState.Checking, KycStatusRules.StateOf(IdCardApplicationStatus.PendingReview, NothingOpen, 0));
		Assert.AreEqual(KycStatusState.Checking, KycStatusRules.StateOf(IdCardApplicationStatus.PendingReview, null, 0));
	}

	/// <summary>Never shows an application as needing changes or not approved because a review service could not confirm
	/// the user, or a service failed during the automatic check.</summary>
	[TestMethod]
	public void Test_03b_ServiceFailure_NeverTurnsDown()
	{
		ApplicationReview ServiceFailed = new()
		{
			Code = "ServiceFailed",
			UnvalidatedClaims = ["ADDR"],
			Errors = [new ApplicationReviewError("Service", "Service failed to process request", "ServiceFailed", null, "en")]
		};

		Assert.AreEqual(KycStatusState.WaitingForPeople, KycStatusRules.StateOf(IdCardApplicationStatus.PendingReview, ServiceFailed, 0));
		Assert.AreEqual(KycStatusState.Checking,
			KycStatusRules.StateOf(IdCardApplicationStatus.PendingReview, new ApplicationReview { Code = "UnableReview" }, 0));
		Assert.AreEqual(KycStatusState.Checking,
			KycStatusRules.StateOf(IdCardApplicationStatus.PendingReview, new ApplicationReview { UnvalidatedClaims = ["JID", "DEVICE_ID"] }, 0),
			"The chat address and the device are not details left open.");
	}

	/// <summary>Asks for changes when a review of an application that is still checked names details, also when people have
	/// confirmed it.</summary>
	[TestMethod]
	public void Test_04_NeedsChanges_ReviewWhileChecking()
	{
		ApplicationReview Review = new() { InvalidClaims = ["ADDR"] };

		Assert.AreEqual(KycStatusState.NeedsChanges, KycStatusRules.StateOf(IdCardApplicationStatus.PendingReview, Review, 0));
		Assert.AreEqual(KycStatusState.NeedsChanges, KycStatusRules.StateOf(IdCardApplicationStatus.PendingReview, Review, 1));
	}

	/// <summary>Asks for changes when a turned down application names details or photos, and says it was not approved when
	/// it names none.</summary>
	[TestMethod]
	public void Test_05_Rejected_NeedsChangesOrNotApproved()
	{
		ApplicationReview Photos = new() { InvalidPhotos = ["ProfilePhoto.jpg"] };
		ApplicationReview MessageOnly = new() { Message = "The passport has expired.", Code = "Rejected" };

		Assert.AreEqual(KycStatusState.NeedsChanges, KycStatusRules.StateOf(IdCardApplicationStatus.Rejected, Photos, 0));
		Assert.AreEqual(KycStatusState.NotApproved, KycStatusRules.StateOf(IdCardApplicationStatus.Rejected, MessageOnly, 0));
		Assert.AreEqual(KycStatusState.NotApproved, KycStatusRules.StateOf(IdCardApplicationStatus.Rejected, null, 0));
	}

	/// <summary>Asks for changes when the preview was turned down, as the ID card does.</summary>
	[TestMethod]
	public void Test_06_PreviewRejected_NeedsChanges()
	{
		Assert.AreEqual(KycStatusState.NeedsChanges, KycStatusRules.StateOf(IdCardApplicationStatus.PreviewRejected, null, 0));
	}

	/// <summary>Says the ID is being made while the approved preview becomes the final ID.</summary>
	[TestMethod]
	public void Test_07_Finishing_WhileFinalIdIsMade()
	{
		Assert.AreEqual(KycStatusState.Finishing, KycStatusRules.StateOf(IdCardApplicationStatus.Finalizing, null, 0));
		Assert.AreEqual(KycStatusState.Finishing, KycStatusRules.StateOf(IdCardApplicationStatus.FinalizationInProgress, null, 0));
		Assert.AreEqual(KycStatusState.Finishing, KycStatusRules.StateOf(IdCardApplicationStatus.FinalPendingApproval, null, 0));
	}

	/// <summary>Leaves the application to the ID it made once it was approved, expired, replaced or blocked.</summary>
	[TestMethod]
	public void Test_08_Ended_FollowsTheId()
	{
		Assert.AreEqual(KycStatusState.Approved, KycStatusRules.StateOf(IdCardApplicationStatus.Approved, null, 0));
		Assert.AreEqual(KycStatusState.Expired, KycStatusRules.StateOf(IdCardApplicationStatus.Expired, null, 0));
		Assert.AreEqual(KycStatusState.Replaced, KycStatusRules.StateOf(IdCardApplicationStatus.Obsoleted, null, 0));
		Assert.AreEqual(KycStatusState.Blocked, KycStatusRules.StateOf(IdCardApplicationStatus.Compromised, null, 0));
	}

	/// <summary>Gives every state a status chip tint, the same as the ID card's.</summary>
	[TestMethod]
	public void Test_09_TintOf_FollowsIdCard()
	{
		Assert.AreEqual(Tint.Blue, KycStatusRules.TintOf(KycStatusState.Checking));
		Assert.AreEqual(Tint.Orange, KycStatusRules.TintOf(KycStatusState.WaitingForPeople));
		Assert.AreEqual(Tint.Orange, KycStatusRules.TintOf(KycStatusState.NeedsChanges));
		Assert.AreEqual(Tint.Teal, KycStatusRules.TintOf(KycStatusState.Finishing));
		Assert.AreEqual(Tint.Teal, KycStatusRules.TintOf(KycStatusState.Approved));
		Assert.AreEqual(Tint.Red, KycStatusRules.TintOf(KycStatusState.NotApproved));
		Assert.AreEqual(Tint.Red, KycStatusRules.TintOf(KycStatusState.Expired));
		Assert.AreEqual(Tint.Red, KycStatusRules.TintOf(KycStatusState.Blocked));
		Assert.AreEqual(Tint.Grey, KycStatusRules.TintOf(KycStatusState.NotSent));
		Assert.AreEqual(Tint.Grey, KycStatusRules.TintOf(KycStatusState.Replaced));
		Assert.AreEqual(Tint.Grey, KycStatusRules.TintOf(KycStatusState.LoadFailed));
	}

	/// <summary>Shows sent, checked automatically and ready on the timeline while the application is checked, a step for the
	/// last details while it waits for confirmation, and no timeline when the page says what to do instead.</summary>
	[TestMethod]
	public void Test_10_TimelineOf_SentCheckedReady()
	{
		KycTimelineStepState Done = KycTimelineStepState.Done;
		KycTimelineStepState Current = KycTimelineStepState.Current;
		KycTimelineStepState Upcoming = KycTimelineStepState.Upcoming;

		CollectionAssert.AreEqual(new[] { Done, Current, Upcoming }, KycStatusRules.TimelineOf(KycStatusState.Checking).ToArray());
		CollectionAssert.AreEqual(new[] { Done, Done, Current, Upcoming }, KycStatusRules.TimelineOf(KycStatusState.WaitingForPeople).ToArray());
		CollectionAssert.AreEqual(new[] { Done, Done, Current }, KycStatusRules.TimelineOf(KycStatusState.Finishing).ToArray());
		CollectionAssert.AreEqual(new[] { Done, Done, Done }, KycStatusRules.TimelineOf(KycStatusState.Approved).ToArray());

		foreach (KycStatusState State in new[] { KycStatusState.NotSent, KycStatusState.NeedsChanges, KycStatusState.NotApproved,
			KycStatusState.Expired, KycStatusState.Replaced, KycStatusState.Blocked, KycStatusState.LoadFailed })
		{
			Assert.AreEqual(0, KycStatusRules.TimelineOf(State).Count, State.ToString());
			Assert.AreEqual(0, KycStatusRules.StepsOf(State).Count, State.ToString());
		}

		foreach (KycStatusState State in Enum.GetValues<KycStatusState>())
			Assert.AreEqual(KycStatusRules.TimelineOf(State).Count, KycStatusRules.StepsOf(State).Count, State.ToString());
	}

	/// <summary>Names the steps: checked automatically right after sending, then the last details while details are open,
	/// and checked while the ID is made.</summary>
	[TestMethod]
	public void Test_10a_StepsOf_FollowState()
	{
		CollectionAssert.AreEqual(new[] { KycTimelineStep.Sent, KycTimelineStep.CheckedAutomatically, KycTimelineStep.Ready },
			KycStatusRules.StepsOf(KycStatusState.Checking).ToArray());
		CollectionAssert.AreEqual(
			new[] { KycTimelineStep.Sent, KycTimelineStep.CheckedAutomatically, KycTimelineStep.WaitingForLastDetails, KycTimelineStep.Ready },
			KycStatusRules.StepsOf(KycStatusState.WaitingForPeople).ToArray());
		CollectionAssert.AreEqual(new[] { KycTimelineStep.Sent, KycTimelineStep.Checked, KycTimelineStep.Ready },
			KycStatusRules.StepsOf(KycStatusState.Finishing).ToArray());
	}

	/// <summary>Offers people who know the user only after the automatic check left details open, and only when the provider
	/// has peer review on and asks for reviewers; never right after sending.</summary>
	[TestMethod]
	public void Test_11_ShowsPeerReview_OnlyWhenProviderAsks()
	{
		Assert.IsFalse(KycStatusRules.ShowsPeerReview(KycStatusState.Checking, true, true, 2), "Not before the automatic result.");
		Assert.IsTrue(KycStatusRules.ShowsPeerReview(KycStatusState.WaitingForPeople, true, true, 2));
		Assert.IsFalse(KycStatusRules.ShowsPeerReview(KycStatusState.WaitingForPeople, true, false, 2), "Peer review off.");
		Assert.IsFalse(KycStatusRules.ShowsPeerReview(KycStatusState.WaitingForPeople, true, true, 0), "No reviewers asked for.");
		Assert.IsFalse(KycStatusRules.ShowsPeerReview(KycStatusState.NeedsChanges, true, true, 2));
		Assert.IsFalse(KycStatusRules.ShowsPeerReview(KycStatusState.Finishing, true, true, 2));
		Assert.IsFalse(KycStatusRules.ShowsPeerReview(KycStatusState.NotSent, true, true, 2));
		Assert.IsFalse(KycStatusRules.ShowsPeerReview(KycStatusState.LoadFailed, true, true, 2));
	}

	/// <summary>Offers no way to confirm the user while nothing is left open, also when someone has already confirmed the
	/// user and the application waits for more.</summary>
	[TestMethod]
	public void Test_11a_ShowsWays_OnlyWhenDetailsAreOpen()
	{
		Assert.IsFalse(KycStatusRules.ShowsPeerReview(KycStatusState.WaitingForPeople, false, true, 2));
		Assert.IsFalse(KycStatusRules.ShowsServices(KycStatusState.WaitingForPeople, false, 2));
		Assert.AreEqual(KycStatusState.WaitingForPeople, KycStatusRules.StateOf(IdCardApplicationStatus.PendingReview, null, 1),
			"The page still waits for people; it only doesn't offer ways.");
	}

	/// <summary>Lets the user withdraw only a sent application that the provider still checks, never while the ID is made.</summary>
	[TestMethod]
	public void Test_12_CanWithdraw_OnlyWhileChecked()
	{
		Assert.IsTrue(KycStatusRules.CanWithdraw(IdCardApplicationStatus.PendingReview, true));
		Assert.IsTrue(KycStatusRules.CanWithdraw(IdCardApplicationStatus.PreviewPendingReview, true));
		Assert.IsFalse(KycStatusRules.CanWithdraw(IdCardApplicationStatus.PendingReview, false), "The profile doesn't hold the application shown.");

		foreach (IdCardApplicationStatus Status in new[] { IdCardApplicationStatus.None, IdCardApplicationStatus.ReservedPreview,
			IdCardApplicationStatus.PreviewRejected, IdCardApplicationStatus.Finalizing, IdCardApplicationStatus.FinalizationInProgress,
			IdCardApplicationStatus.FinalPendingApproval, IdCardApplicationStatus.Approved, IdCardApplicationStatus.Rejected,
			IdCardApplicationStatus.Obsoleted, IdCardApplicationStatus.Compromised, IdCardApplicationStatus.Expired })
		{
			Assert.IsFalse(KycStatusRules.CanWithdraw(Status, true), Status.ToString());
		}
	}

	/// <summary>Offers the action that fits each state.</summary>
	[TestMethod]
	public void Test_13_ActionOf_FollowsState()
	{
		Assert.AreEqual(KycStatusAction.Continue, KycStatusRules.ActionOf(KycStatusState.NotSent));
		Assert.AreEqual(KycStatusAction.SeeWhatYouSent, KycStatusRules.ActionOf(KycStatusState.Checking));
		Assert.AreEqual(KycStatusAction.SeeWhatYouSent, KycStatusRules.ActionOf(KycStatusState.WaitingForPeople));
		Assert.AreEqual(KycStatusAction.SeeWhatYouSent, KycStatusRules.ActionOf(KycStatusState.Finishing));
		Assert.AreEqual(KycStatusAction.FixAndSend, KycStatusRules.ActionOf(KycStatusState.NeedsChanges));
		Assert.AreEqual(KycStatusAction.ShowId, KycStatusRules.ActionOf(KycStatusState.Approved));
		Assert.AreEqual(KycStatusAction.ApplyAgain, KycStatusRules.ActionOf(KycStatusState.NotApproved));
		Assert.AreEqual(KycStatusAction.ApplyAgain, KycStatusRules.ActionOf(KycStatusState.Expired));
		Assert.AreEqual(KycStatusAction.ApplyAgain, KycStatusRules.ActionOf(KycStatusState.Replaced));
		Assert.AreEqual(KycStatusAction.ApplyAgain, KycStatusRules.ActionOf(KycStatusState.Blocked));
		Assert.AreEqual(KycStatusAction.TryAgain, KycStatusRules.ActionOf(KycStatusState.LoadFailed));
	}

	/// <summary>Names every state with its own stable key, for the automation id that tells the states apart.</summary>
	[TestMethod]
	public void Test_14_KeyOf_UniquePerState()
	{
		HashSet<string> Keys = new(StringComparer.Ordinal);

		foreach (KycStatusState State in Enum.GetValues<KycStatusState>())
		{
			string Key = KycStatusRules.KeyOf(State);
			Assert.IsTrue(Key.Length > 0 && Key == Key.ToLowerInvariant(), State.ToString());
			Assert.IsTrue(Keys.Add(Key), $"The key {Key} is used twice.");
		}

		Assert.AreEqual("needschanges", KycStatusRules.KeyOf(KycStatusState.NeedsChanges));
		Assert.AreEqual("checking", KycStatusRules.KeyOf(KycStatusState.Checking));
		Assert.AreEqual("error", KycStatusRules.KeyOf(KycStatusState.LoadFailed));
	}

	/// <summary>Offers to turn on notifications only while the application is checked or the ID is made, only when they are
	/// off, and only on phones that can ask.</summary>
	[TestMethod]
	public void Test_15_ShowsNotificationsOffer_WhileWaiting()
	{
		Assert.IsTrue(KycStatusRules.ShowsNotificationsOffer(KycStatusState.Checking, false, true));
		Assert.IsTrue(KycStatusRules.ShowsNotificationsOffer(KycStatusState.WaitingForPeople, false, true));
		Assert.IsTrue(KycStatusRules.ShowsNotificationsOffer(KycStatusState.Finishing, false, true));
		Assert.IsFalse(KycStatusRules.ShowsNotificationsOffer(KycStatusState.Checking, true, true));
		Assert.IsFalse(KycStatusRules.ShowsNotificationsOffer(KycStatusState.Checking, false, false));
		Assert.IsFalse(KycStatusRules.ShowsNotificationsOffer(KycStatusState.NeedsChanges, false, true));
		Assert.IsFalse(KycStatusRules.ShowsNotificationsOffer(KycStatusState.Approved, false, true));
	}

	/// <summary>Offers review services only after the automatic check left details open, and only when the provider lists
	/// some.</summary>
	[TestMethod]
	public void Test_16_ShowsServices_OnlyWhenListed()
	{
		Assert.IsTrue(KycStatusRules.ShowsServices(KycStatusState.WaitingForPeople, true, 1));
		Assert.IsFalse(KycStatusRules.ShowsServices(KycStatusState.WaitingForPeople, true, 0), "None listed, as for a preview.");
		Assert.IsFalse(KycStatusRules.ShowsServices(KycStatusState.Checking, true, 2), "Not before the automatic result.");
		Assert.IsFalse(KycStatusRules.ShowsServices(KycStatusState.NeedsChanges, true, 2));
	}

	/// <summary>Shows "See what you sent" as a quiet link while the application is checked, waits or is made, and keeps the
	/// main button for actions the user must take.</summary>
	[TestMethod]
	public void Test_16a_ShowsActionAsLink_OnlyToSeeWhatWasSent()
	{
		Assert.IsTrue(KycStatusRules.ShowsActionAsLink(KycStatusState.Checking));
		Assert.IsTrue(KycStatusRules.ShowsActionAsLink(KycStatusState.WaitingForPeople));
		Assert.IsTrue(KycStatusRules.ShowsActionAsLink(KycStatusState.Finishing));
		Assert.IsFalse(KycStatusRules.ShowsActionAsLink(KycStatusState.NeedsChanges));
		Assert.IsFalse(KycStatusRules.ShowsActionAsLink(KycStatusState.NotSent));
		Assert.IsFalse(KycStatusRules.ShowsActionAsLink(KycStatusState.Approved));
		Assert.IsFalse(KycStatusRules.ShowsActionAsLink(KycStatusState.LoadFailed));
	}

	/// <summary>Says most details are confirmed when more were confirmed than are open, some when at least one was, and
	/// none otherwise.</summary>
	[TestMethod]
	public void Test_17_ShareOf_MostSomeNone()
	{
		Assert.AreEqual(KycConfirmedShare.Most, KycStatusRules.ShareOf(7, 2));
		Assert.AreEqual(KycConfirmedShare.Some, KycStatusRules.ShareOf(2, 2));
		Assert.AreEqual(KycConfirmedShare.Some, KycStatusRules.ShareOf(1, 5));
		Assert.AreEqual(KycConfirmedShare.None, KycStatusRules.ShareOf(0, 3));
	}

	/// <summary>Counts the confirmations the server counts, never more than the provider asks for, and never below none.</summary>
	[TestMethod]
	public void Test_18_ConfirmationsShown_WithinWhatIsNeeded()
	{
		Assert.AreEqual(1, KycStatusRules.ConfirmationsShown(1, 2));
		Assert.AreEqual(2, KycStatusRules.ConfirmationsShown(3, 2));
		Assert.AreEqual(0, KycStatusRules.ConfirmationsShown(-1, 2));
		Assert.AreEqual(0, KycStatusRules.ConfirmationsShown(2, 0));
	}
}
