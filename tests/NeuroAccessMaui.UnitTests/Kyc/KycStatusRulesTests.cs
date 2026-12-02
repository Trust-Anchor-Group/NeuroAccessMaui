using System.Globalization;
using System.Xml.Linq;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks what the application status page shows for each state of an application for a Personal ID.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycStatusRulesTests
{
	private static readonly CultureInfo english = CultureInfo.GetCultureInfo("en");
	private static readonly string[] handKeptLanguages = ["en", "sv", "es", "pt"];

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

	/// <summary>Says an application whose preview the server removed ran out of time: red, no step bar or timeline, and the
	/// user applies again.</summary>
	[TestMethod]
	public void Test_08a_RanOutOfTime_ApplyAgain()
	{
		KycStatusState State = KycStatusRules.StateOf(IdCardApplicationStatus.RanOutOfTime, null, 0);

		Assert.AreEqual(KycStatusState.RanOutOfTime, State);
		Assert.AreEqual(Tint.Red, KycStatusRules.TintOf(State));
		Assert.AreEqual(KycStatusAction.ApplyAgain, KycStatusRules.ActionOf(State));
		Assert.AreEqual("ranoutoftime", KycStatusRules.KeyOf(State));
		Assert.IsFalse(KycStatusRules.ShowsStepBar(State));
		Assert.AreEqual(0, KycStatusRules.TimelineOf(State).Count);
		Assert.IsFalse(KycStatusRules.CanWithdraw(IdCardApplicationStatus.RanOutOfTime, true));
	}

	/// <summary>Gives every state a status chip tint, the same as Home's application card: needs changes in red, like the other states that stop the application.</summary>
	[TestMethod]
	public void Test_09_TintOf_FollowsApplicationCard()
	{
		Assert.AreEqual(Tint.Blue, KycStatusRules.TintOf(KycStatusState.Checking));
		Assert.AreEqual(Tint.Orange, KycStatusRules.TintOf(KycStatusState.WaitingForPeople));
		Assert.AreEqual(Tint.Red, KycStatusRules.TintOf(KycStatusState.NeedsChanges));
		Assert.AreEqual(Tint.Teal, KycStatusRules.TintOf(KycStatusState.Finishing));
		Assert.AreEqual(Tint.Teal, KycStatusRules.TintOf(KycStatusState.Approved));
		Assert.AreEqual(Tint.Red, KycStatusRules.TintOf(KycStatusState.NotApproved));
		Assert.AreEqual(Tint.Red, KycStatusRules.TintOf(KycStatusState.Expired));
		Assert.AreEqual(Tint.Red, KycStatusRules.TintOf(KycStatusState.Blocked));
		Assert.AreEqual(Tint.Grey, KycStatusRules.TintOf(KycStatusState.NotSent));
		Assert.AreEqual(Tint.Grey, KycStatusRules.TintOf(KycStatusState.Replaced));
		Assert.AreEqual(Tint.Grey, KycStatusRules.TintOf(KycStatusState.LoadFailed));

		foreach (KycStatusState State in Enum.GetValues<KycStatusState>())
		{
			KycApplicationPhase Phase = KycStatusRules.PhaseOf(State);
			if (Phase != KycApplicationPhase.None)
				Assert.AreEqual(KycApplicationProgress.TintOf(Phase), KycStatusRules.TintOf(State), State.ToString());
		}
	}

	/// <summary>Shows sent, checked automatically and ready on the timeline while the application is checked, and no timeline
	/// while it waits for confirmation, where the step bar and the details still open say where it is, or when the page says
	/// what to do instead.</summary>
	[TestMethod]
	public void Test_10_TimelineOf_SentCheckedReady()
	{
		KycTimelineStepState Done = KycTimelineStepState.Done;
		KycTimelineStepState Current = KycTimelineStepState.Current;
		KycTimelineStepState Upcoming = KycTimelineStepState.Upcoming;

		CollectionAssert.AreEqual(new[] { Done, Current, Upcoming }, KycStatusRules.TimelineOf(KycStatusState.Checking).ToArray());
		CollectionAssert.AreEqual(new[] { Done, Done, Current }, KycStatusRules.TimelineOf(KycStatusState.Finishing).ToArray());
		CollectionAssert.AreEqual(new[] { Done, Done, Done }, KycStatusRules.TimelineOf(KycStatusState.Approved).ToArray());

		foreach (KycStatusState State in new[] { KycStatusState.NotSent, KycStatusState.WaitingForPeople, KycStatusState.NeedsChanges,
			KycStatusState.NotApproved, KycStatusState.Expired, KycStatusState.Replaced, KycStatusState.Blocked, KycStatusState.LoadFailed })
		{
			Assert.AreEqual(0, KycStatusRules.TimelineOf(State).Count, State.ToString());
			Assert.AreEqual(0, KycStatusRules.StepsOf(State).Count, State.ToString());
		}

		foreach (KycStatusState State in Enum.GetValues<KycStatusState>())
			Assert.AreEqual(KycStatusRules.TimelineOf(State).Count, KycStatusRules.StepsOf(State).Count, State.ToString());
	}

	/// <summary>Names the steps: checked automatically right after sending, and checked while the ID is made.</summary>
	[TestMethod]
	public void Test_10a_StepsOf_FollowState()
	{
		CollectionAssert.AreEqual(new[] { KycTimelineStep.Sent, KycTimelineStep.CheckedAutomatically, KycTimelineStep.Ready },
			KycStatusRules.StepsOf(KycStatusState.Checking).ToArray());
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

	/// <summary>Names no confirmed detail when none was confirmed, and one detail by its name alone.</summary>
	[TestMethod]
	public void Test_17_ConfirmedSummary_NoneOrOne()
	{
		Assert.AreEqual(string.Empty, KycStatusRules.DetailsSummary(Array.Empty<string>(), english, Localize));
		Assert.AreEqual(string.Empty, KycStatusRules.DetailsSummary(new[] { " ", string.Empty }, english, Localize));
		Assert.AreEqual("Name", KycStatusRules.DetailsSummary(new[] { "Name" }, english, Localize));
	}

	/// <summary>Names up to three confirmed details, joined with commas and "and", the first as it is and the others as part
	/// of the sentence; an abbreviation keeps its capitals.</summary>
	[TestMethod]
	public void Test_17a_ConfirmedSummary_UpToThree()
	{
		Assert.AreEqual("Name and birth date", KycStatusRules.DetailsSummary(new[] { "Name", "Birth date" }, english, Localize));
		Assert.AreEqual("Name, birth date and passport",
			KycStatusRules.DetailsSummary(new[] { "Name", "Birth date", "Passport" }, english, Localize));
		Assert.AreEqual("Name, ID card and passport",
			KycStatusRules.DetailsSummary(new[] { "Name", "ID card", "Passport" }, english, Localize));
	}

	/// <summary>Names the first three of more confirmed details and ends in "and more", without a count.</summary>
	[TestMethod]
	public void Test_17b_ConfirmedSummary_MoreThanThree()
	{
		string Summary = KycStatusRules.DetailsSummary(new[] { "Name", "Birth date", "Passport", "Nationality", "Photo of you" }, english, Localize);

		Assert.AreEqual("Name, birth date, passport and more", Summary);
		Assert.IsFalse(Summary.Any(char.IsDigit), "The row gives no count.");
		Assert.AreEqual(3, KycStatusRules.MaxSummaryNames);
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

	/// <summary>Puts a running application on the step bar as Home does: checking on the automatic check, waiting for
	/// confirmation and needs changes on the third step, finishing on the last; the other states show no bar.</summary>
	[TestMethod]
	public void Test_19_PhaseOf_StepBarWhileRunning()
	{
		Assert.AreEqual(KycApplicationPhase.Checking, KycStatusRules.PhaseOf(KycStatusState.Checking));
		Assert.AreEqual(KycApplicationPhase.InReview, KycStatusRules.PhaseOf(KycStatusState.WaitingForPeople));
		Assert.AreEqual(KycApplicationPhase.NeedsChanges, KycStatusRules.PhaseOf(KycStatusState.NeedsChanges));
		Assert.AreEqual(KycApplicationPhase.Finishing, KycStatusRules.PhaseOf(KycStatusState.Finishing));

		Assert.AreEqual(KycApplicationProgress.InReviewStep, KycApplicationProgress.StepOf(KycStatusRules.PhaseOf(KycStatusState.WaitingForPeople)));
		Assert.AreEqual(KycApplicationProgress.InReviewStep, KycApplicationProgress.StepOf(KycStatusRules.PhaseOf(KycStatusState.NeedsChanges)));

		foreach (KycStatusState State in Enum.GetValues<KycStatusState>())
		{
			bool Running = State is KycStatusState.Checking or KycStatusState.WaitingForPeople or KycStatusState.NeedsChanges or KycStatusState.Finishing;
			Assert.AreEqual(Running, KycStatusRules.ShowsStepBar(State), State.ToString());

			if (!Running)
				Assert.AreEqual(KycApplicationPhase.None, KycStatusRules.PhaseOf(State), State.ToString());
		}
	}

	/// <summary>Lists the details an operator checks in the order of the review, details before photos and a birth date once;
	/// the unfolded confirmed details sit under the Already confirmed row, so each has a line above it.</summary>
	[TestMethod]
	public void Test_20_RowsOf_OpenInReviewOrder()
	{
		ApplicationReview Review = new()
		{
			UnvalidatedPhotos = ["ProfilePhoto.jpg"],
			UnvalidatedClaims = ["CITY", "ADDR", "BYEAR", "JID"],
			ValidatedClaims = ["FIRST", "BDAY", "LAST"]
		};

		KycReviewDetailList Details = KycReviewDetails.Build(Review, (Mapping, IsPhoto) => null);
		IReadOnlyList<KycStatusDetailRow> Open = KycStatusRules.RowsOf(Details.Open, false);
		IReadOnlyList<KycStatusDetailRow> Confirmed = KycStatusRules.RowsOf(Details.Confirmed, true);

		CollectionAssert.AreEqual(new[] { "CITY", "ADDR", KycNeedsChanges.BirthDateMapping, "ProfilePhoto" },
			Open.Select(Row => Row.Mapping).ToArray());
		CollectionAssert.AreEqual(new[] { false, true, true, true }, Open.Select(Row => Row.ShowsDivider).ToArray());
		CollectionAssert.AreEqual(new[] { "FIRST", "LAST" }, Confirmed.Select(Row => Row.Mapping).ToArray());
		Assert.IsTrue(Confirmed.All(Row => Row.ShowsDivider));
		Assert.AreEqual(0, KycStatusRules.RowsOf(Array.Empty<KycReviewDetailItem>(), false).Count);
	}

	/// <summary>Finds the text that ends a list of confirmed details in each language kept by hand, with its value.</summary>
	[TestMethod]
	public void Test_21_ConfirmedSummaryText_ExistsInHandKeptLanguages()
	{
		foreach (string Code in handKeptLanguages)
		{
			Dictionary<string, string> Values = ReadResources(Code);

			Assert.IsTrue(Values.TryGetValue("KycConfirmedAndMore", out string? Value), $"{Code}: missing KycConfirmedAndMore.");
			Assert.IsTrue(Value.Contains("{0}", StringComparison.Ordinal), $"{Code}: KycConfirmedAndMore lacks {{0}}.");
		}
	}

	/// <summary>Shows an application whose automatic check left details open in review: the card of open details, the Already
	/// confirmed row when anything the user gave was confirmed, and the card of the application with its rows instead of the
	/// quiet links.</summary>
	[TestMethod]
	public void Test_22_SectionsOf_InReview()
	{
		KycStatusSections Sections = KycStatusRules.SectionsOf(KycStatusState.WaitingForPeople, 3, 2, false, true, false);

		Assert.IsTrue(Sections.IsInReview);
		Assert.IsTrue(Sections.ShowsOpenDetails);
		Assert.IsTrue(Sections.ShowsAlreadyConfirmed);
		Assert.IsTrue(Sections.ShowsApplicationCard);
		Assert.IsTrue(Sections.ShowsSendAgainRow);
		Assert.IsTrue(Sections.ShowsWithdrawRow);
		Assert.IsFalse(Sections.ShowsSentLink, "The card has a row for it instead.");
		Assert.IsFalse(Sections.ShowsWithdrawLink, "The card has a row for it instead.");

		KycStatusSections NothingConfirmed = KycStatusRules.SectionsOf(KycStatusState.WaitingForPeople, 1, 0, false, true, false);
		Assert.IsTrue(NothingConfirmed.ShowsOpenDetails);
		Assert.IsFalse(NothingConfirmed.ShowsAlreadyConfirmed, "No row only to say nothing was confirmed.");
	}

	/// <summary>Offers neither to send again nor to withdraw in review when the application can't be withdrawn, and still
	/// shows what was sent.</summary>
	[TestMethod]
	public void Test_22a_SectionsOf_InReview_CannotWithdraw()
	{
		KycStatusSections Sections = KycStatusRules.SectionsOf(KycStatusState.WaitingForPeople, 2, 1, false, false, false);

		Assert.IsTrue(Sections.IsInReview);
		Assert.IsTrue(Sections.ShowsApplicationCard);
		Assert.IsFalse(Sections.ShowsSendAgainRow);
		Assert.IsFalse(Sections.ShowsWithdrawRow);
		Assert.IsFalse(Sections.ShowsWithdrawLink);
		Assert.IsFalse(Sections.ShowsSentLink);
	}

	/// <summary>Shows the review service instead of the open details while it works on the application, and then can't send
	/// the application again; it can still be withdrawn.</summary>
	[TestMethod]
	public void Test_22b_SectionsOf_InReview_ServiceWorks()
	{
		KycStatusSections Sections = KycStatusRules.SectionsOf(KycStatusState.WaitingForPeople, 2, 1, true, true, false);

		Assert.IsTrue(Sections.IsInReview);
		Assert.IsFalse(Sections.ShowsOpenDetails);
		Assert.IsFalse(Sections.ShowsAlreadyConfirmed);
		Assert.IsFalse(Sections.ShowsSendAgainRow);
		Assert.IsTrue(Sections.ShowsWithdrawRow);
		Assert.IsTrue(Sections.ShowsApplicationCard);
	}

	/// <summary>Keeps every other state as it was: no card of open details or of the application, and the quiet links to see
	/// what was sent while the application runs and to withdraw it while it can be.</summary>
	[TestMethod]
	public void Test_22c_SectionsOf_OtherStates_KeepTheLinks()
	{
		foreach (KycStatusState State in Enum.GetValues<KycStatusState>())
		{
			foreach (bool MayWithdraw in new[] { false, true })
			{
				int Open = State == KycStatusState.WaitingForPeople ? 0 : 2;
				KycStatusSections Sections = KycStatusRules.SectionsOf(State, Open, 1, false, MayWithdraw, false);

				Assert.IsFalse(Sections.IsInReview, State.ToString());
				Assert.IsFalse(Sections.ShowsOpenDetails, State.ToString());
				Assert.IsFalse(Sections.ShowsAlreadyConfirmed, State.ToString());
				Assert.IsFalse(Sections.ShowsApplicationCard, State.ToString());
				Assert.IsFalse(Sections.ShowsSendAgainRow, State.ToString());
				Assert.IsFalse(Sections.ShowsWithdrawRow, State.ToString());
				Assert.AreEqual(KycStatusRules.ShowsActionAsLink(State), Sections.ShowsSentLink, State.ToString());
				Assert.AreEqual(MayWithdraw, Sections.ShowsWithdrawLink, State.ToString());
			}
		}

		Assert.IsTrue(KycStatusRules.SectionsOf(KycStatusState.Checking, 0, 0, false, true, false).ShowsSentLink);
		Assert.IsTrue(KycStatusRules.SectionsOf(KycStatusState.Finishing, 0, 0, false, false, false).ShowsSentLink);
		Assert.IsFalse(KycStatusRules.SectionsOf(KycStatusState.NeedsChanges, 2, 0, false, false, false).ShowsSentLink);
	}

	/// <summary>Shows nothing that depends on the status when it could not be read.</summary>
	[TestMethod]
	public void Test_22d_SectionsOf_None()
	{
		KycStatusSections None = KycStatusSections.None;

		Assert.IsFalse(None.IsInReview || None.ShowsOpenDetails || None.ShowsAlreadyConfirmed || None.ShowsApplicationCard ||
			None.ShowsSendAgainRow || None.ShowsWithdrawRow || None.ShowsSentLink || None.ShowsWithdrawLink);
	}

	/// <summary>Never offers to send an application sent with the document's chip read again without the unconfirmed
	/// details, and keeps everything else in review as it is.</summary>
	[TestMethod]
	public void Test_22e_SectionsOf_InReview_ChipCheck_NoSendAgain()
	{
		KycStatusSections Sections = KycStatusRules.SectionsOf(KycStatusState.WaitingForPeople, 2, 1, false, true, true);

		Assert.IsTrue(Sections.IsInReview);
		Assert.IsTrue(Sections.ShowsOpenDetails);
		Assert.IsFalse(Sections.ShowsSendAgainRow);
		Assert.IsTrue(Sections.ShowsWithdrawRow);
		Assert.IsTrue(Sections.ShowsApplicationCard);
	}

	/// <summary>Lists under Already confirmed only details and photos the user gave, never the chat address or the device,
	/// also when the list it is given has them; with nothing else confirmed, the row doesn't show.</summary>
	[TestMethod]
	public void Test_23_AlreadyConfirmedOf_LeavesOutTechnicalClaims()
	{
		ApplicationReview Review = new()
		{
			UnvalidatedClaims = ["ADDR"],
			ValidatedClaims = ["JID", "PHONE", "DEVICE_ID", "EMAIL"],
			ValidatedPhotos = ["ProfilePhoto.jpg"]
		};

		KycReviewDetailList Details = KycReviewDetails.Build(Review, (Mapping, IsPhoto) => null);
		IReadOnlyList<KycReviewDetailItem> Confirmed = KycStatusRules.AlreadyConfirmedOf(Details.Confirmed);
		CollectionAssert.AreEqual(new[] { "PHONE", "EMAIL", "ProfilePhoto" }, Confirmed.Select(Item => Item.Mapping).ToArray());

		KycReviewDetailItem[] Given =
		[
			new KycReviewDetailItem("JID", "JID", false),
			new KycReviewDetailItem("Phone number", "PHONE", false),
			new KycReviewDetailItem("Device", " device_id ", false)
		];
		CollectionAssert.AreEqual(new[] { "PHONE" }, KycStatusRules.AlreadyConfirmedOf(Given).Select(Item => Item.Mapping).ToArray());

		KycReviewDetailItem[] OnlyTechnical = [new KycReviewDetailItem("JID", "JID", false), new KycReviewDetailItem("DEVICE_ID", "DEVICE_ID", false)];
		int Shown = KycStatusRules.AlreadyConfirmedOf(OnlyTechnical).Count;
		Assert.AreEqual(0, Shown);
		Assert.IsFalse(KycStatusRules.SectionsOf(KycStatusState.WaitingForPeople, 1, Shown, false, true, false).ShowsAlreadyConfirmed);
	}

	private static string Localize(string Key, object[] Arguments)
	{
		return Key switch
		{
			"HomeApplicationAnd" => string.Format(CultureInfo.InvariantCulture, "{0} and {1}", Arguments),
			"KycConfirmedAndMore" => string.Format(CultureInfo.InvariantCulture, "{0} and more", Arguments),
			_ => Key
		};
	}

	private static Dictionary<string, string> ReadResources(string Code)
	{
		string Name = Code == "en" ? "AppResources.resx" : $"AppResources.{Code}.resx";
		XDocument Document = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "LocalizationSources", Name));
		Dictionary<string, string> Values = new(StringComparer.Ordinal);

		foreach (XElement Entry in Document.Root!.Elements("data"))
		{
			string? Key = (string?)Entry.Attribute("name");
			string? Value = Entry.Element("value")?.Value;

			if (Key is not null && Value is not null)
				Values[Key] = Value;
		}

		return Values;
	}
}
