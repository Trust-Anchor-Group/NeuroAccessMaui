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

	/// <summary>Waits for the people the user asked once at least one of them has confirmed, as the ID card does.</summary>
	[TestMethod]
	public void Test_03_WaitingForPeople_AfterFirstConfirmation()
	{
		Assert.AreEqual(KycStatusState.WaitingForPeople, KycStatusRules.StateOf(IdCardApplicationStatus.PendingReview, null, 1));
		Assert.AreEqual(KycStatusState.WaitingForPeople, KycStatusRules.StateOf(IdCardApplicationStatus.PreviewPendingReview, null, 2));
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
		Assert.AreEqual(Tint.Blue, KycStatusRules.TintOf(KycStatusState.WaitingForPeople));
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

	/// <summary>Shows sent, being checked and ready on the timeline while the application moves on, and no timeline when the
	/// page says what to do instead.</summary>
	[TestMethod]
	public void Test_10_TimelineOf_SentCheckedReady()
	{
		KycTimelineStepState Done = KycTimelineStepState.Done;
		KycTimelineStepState Current = KycTimelineStepState.Current;
		KycTimelineStepState Upcoming = KycTimelineStepState.Upcoming;

		CollectionAssert.AreEqual(new[] { Done, Current, Upcoming }, KycStatusRules.TimelineOf(KycStatusState.Checking).ToArray());
		CollectionAssert.AreEqual(new[] { Done, Current, Upcoming }, KycStatusRules.TimelineOf(KycStatusState.WaitingForPeople).ToArray());
		CollectionAssert.AreEqual(new[] { Done, Done, Current }, KycStatusRules.TimelineOf(KycStatusState.Finishing).ToArray());
		CollectionAssert.AreEqual(new[] { Done, Done, Done }, KycStatusRules.TimelineOf(KycStatusState.Approved).ToArray());

		foreach (KycStatusState State in new[] { KycStatusState.NotSent, KycStatusState.NeedsChanges, KycStatusState.NotApproved,
			KycStatusState.Expired, KycStatusState.Replaced, KycStatusState.Blocked, KycStatusState.LoadFailed })
		{
			Assert.AreEqual(0, KycStatusRules.TimelineOf(State).Count, State.ToString());
		}
	}

	/// <summary>Shows the people who confirm the user only while the application is checked, and only when the provider has
	/// peer review on and asks for reviewers.</summary>
	[TestMethod]
	public void Test_11_ShowsPeerReview_OnlyWhenProviderAsks()
	{
		Assert.IsTrue(KycStatusRules.ShowsPeerReview(KycStatusState.Checking, true, 2));
		Assert.IsTrue(KycStatusRules.ShowsPeerReview(KycStatusState.WaitingForPeople, true, 2));
		Assert.IsFalse(KycStatusRules.ShowsPeerReview(KycStatusState.Checking, false, 2), "Peer review off.");
		Assert.IsFalse(KycStatusRules.ShowsPeerReview(KycStatusState.Checking, true, 0), "No reviewers asked for.");
		Assert.IsFalse(KycStatusRules.ShowsPeerReview(KycStatusState.NeedsChanges, true, 2));
		Assert.IsFalse(KycStatusRules.ShowsPeerReview(KycStatusState.Finishing, true, 2));
		Assert.IsFalse(KycStatusRules.ShowsPeerReview(KycStatusState.NotSent, true, 2));
		Assert.IsFalse(KycStatusRules.ShowsPeerReview(KycStatusState.LoadFailed, true, 2));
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
}
