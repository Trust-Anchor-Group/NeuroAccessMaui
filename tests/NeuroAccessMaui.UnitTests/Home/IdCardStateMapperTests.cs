using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;

namespace NeuroAccessMaui.UnitTests.Home;

/// <summary>Checks which of the ID card states the identity in use and the latest ID application give.</summary>
[TestClass, TestCategory("Unit")]
public sealed class IdCardStateMapperTests
{
	private static readonly DateTime now = new(2026, 11, 19, 12, 0, 0);

	/// <summary>Shows the basic ID from sign up, with no name and no application, as a basic ID.</summary>
	[TestMethod]
	public void Test_01_BasicId_ApprovedWithoutName()
	{
		Assert.AreEqual(IdCardState.BasicId, IdCardStateMapper.Map(Basic()));
	}

	/// <summary>Never shows a card without an ID: a missing identity is shown as the basic ID from sign up.</summary>
	[TestMethod]
	public void Test_01a_BasicId_NoIdentity()
	{
		Assert.AreEqual(IdCardState.BasicId, IdCardStateMapper.Map(new IdCardFacts { Now = now }));
	}

	/// <summary>Says the ID is being checked while a sent application waits for review.</summary>
	[TestMethod]
	public void Test_02_Checking_SentApplication()
	{
		Assert.AreEqual(IdCardState.Checking, IdCardStateMapper.Map(Basic(IdCardApplicationStage.Checking)));
	}

	/// <summary>Says the ID is being checked while the identity in use itself waits for approval.</summary>
	[TestMethod]
	public void Test_02a_Checking_IdentityWaitsForApproval()
	{
		IdCardFacts Facts = new() { IdentityStatus = IdCardIdentityStatus.Created, Now = now };

		Assert.AreEqual(IdCardState.Checking, IdCardStateMapper.Map(Facts));
	}

	/// <summary>Asks for changes when the reviewer sent the application back.</summary>
	[TestMethod]
	public void Test_03_NeedsChanges_SentBack()
	{
		Assert.AreEqual(IdCardState.NeedsChanges, IdCardStateMapper.Map(Basic(IdCardApplicationStage.NeedsChanges)));
	}

	/// <summary>Asks for changes when a review of an application that is still checked lists things to change, also when
	/// people have confirmed it.</summary>
	[TestMethod]
	public void Test_03a_NeedsChanges_ReviewWhileChecking()
	{
		IdCardFacts Facts = new()
		{
			IdentityStatus = IdCardIdentityStatus.Approved,
			ApplicationStage = IdCardApplicationStage.Checking,
			ReviewAsksForChanges = true,
			ConfirmedPeerReviews = 1,
			Now = now
		};

		Assert.AreEqual(IdCardState.NeedsChanges, IdCardStateMapper.Map(Facts));
	}

	/// <summary>Shows a verified Personal ID that is valid for more than 30 days, or has no known end.</summary>
	[TestMethod]
	public void Test_04_Verified_PersonalId()
	{
		Assert.AreEqual(IdCardState.Verified, IdCardStateMapper.Map(Personal(now.AddDays(31))));
		Assert.AreEqual(IdCardState.Verified, IdCardStateMapper.Map(Personal(null)));
	}

	/// <summary>Keeps showing a Personal ID that can be used while a new application is drafted or checked.</summary>
	[TestMethod]
	public void Test_04a_Verified_WinsOverApplication()
	{
		Assert.AreEqual(IdCardState.Verified, IdCardStateMapper.Map(Personal(now.AddYears(1), IdCardApplicationStage.Checking)));
		Assert.AreEqual(IdCardState.Verified, IdCardStateMapper.Map(Personal(now.AddYears(1), IdCardApplicationStage.Rejected)));
	}

	/// <summary>Says a Personal ID expires soon from 30 days before its last valid day, until that day.</summary>
	[TestMethod]
	public void Test_05_ExpiresSoon_LastThirtyDays()
	{
		Assert.AreEqual(IdCardState.ExpiresSoon, IdCardStateMapper.Map(Personal(now.AddDays(30))));
		Assert.AreEqual(IdCardState.ExpiresSoon, IdCardStateMapper.Map(Personal(now.Date.AddHours(23))));
		Assert.AreEqual(IdCardState.ExpiresSoon, IdCardStateMapper.Map(Personal(now.AddDays(12), IdCardApplicationStage.Checking)));
	}

	/// <summary>Asks to finish an application that is saved but not sent.</summary>
	[TestMethod]
	public void Test_06_NotSent_Draft()
	{
		Assert.AreEqual(IdCardState.NotSent, IdCardStateMapper.Map(Basic(IdCardApplicationStage.Draft)));
	}

	/// <summary>Waits for the people the user asked once at least one has confirmed the details.</summary>
	[TestMethod]
	public void Test_07_WaitingForPeople_ConfirmedReviews()
	{
		IdCardFacts Facts = new()
		{
			IdentityStatus = IdCardIdentityStatus.Approved,
			ApplicationStage = IdCardApplicationStage.Checking,
			ConfirmedPeerReviews = 1,
			Now = now
		};

		Assert.AreEqual(IdCardState.WaitingForPeople, IdCardStateMapper.Map(Facts));
	}

	/// <summary>Waits for confirmation, as the status page does, when the automatic check left details open and nobody has
	/// confirmed them yet; asks for changes instead when the review also names details to fix.</summary>
	[TestMethod]
	public void Test_07a_WaitingForPeople_DetailsLeftOpen()
	{
		IdCardFacts Open = new()
		{
			IdentityStatus = IdCardIdentityStatus.Approved,
			ApplicationStage = IdCardApplicationStage.Checking,
			ReviewLeavesDetailsOpen = IdCardStateMapper.LeavesDetailsOpen(new ApplicationReview { UnvalidatedClaims = ["ADDR"] }),
			Now = now
		};
		IdCardFacts OnlyTechnical = new()
		{
			IdentityStatus = IdCardIdentityStatus.Approved,
			ApplicationStage = IdCardApplicationStage.Checking,
			ReviewLeavesDetailsOpen = IdCardStateMapper.LeavesDetailsOpen(new ApplicationReview { UnvalidatedClaims = ["JID", "DEVICE_ID"] }),
			Now = now
		};
		IdCardFacts OpenAndWrong = new()
		{
			IdentityStatus = IdCardIdentityStatus.Approved,
			ApplicationStage = IdCardApplicationStage.Checking,
			ReviewLeavesDetailsOpen = true,
			ReviewAsksForChanges = true,
			Now = now
		};

		Assert.AreEqual(IdCardState.WaitingForPeople, IdCardStateMapper.Map(Open));
		Assert.AreEqual(IdCardState.Checking, IdCardStateMapper.Map(OnlyTechnical));
		Assert.AreEqual(IdCardState.NeedsChanges, IdCardStateMapper.Map(OpenAndWrong));
	}

	/// <summary>Says the ID is almost ready while the final ID is made or approved.</summary>
	[TestMethod]
	public void Test_08_Finishing_FinalId()
	{
		Assert.AreEqual(IdCardState.Finishing, IdCardStateMapper.Map(Basic(IdCardApplicationStage.Finishing)));
	}

	/// <summary>Says the ID was not approved when the application was turned down.</summary>
	[TestMethod]
	public void Test_09_NotApproved_RejectedApplication()
	{
		Assert.AreEqual(IdCardState.NotApproved, IdCardStateMapper.Map(Basic(IdCardApplicationStage.Rejected)));
	}

	/// <summary>Says the ID was not approved when the identity in use was turned down.</summary>
	[TestMethod]
	public void Test_09a_NotApproved_RejectedIdentity()
	{
		IdCardFacts Facts = new() { IdentityStatus = IdCardIdentityStatus.Rejected, Now = now };

		Assert.AreEqual(IdCardState.NotApproved, IdCardStateMapper.Map(Facts));
	}

	/// <summary>Asks for changes, not a new application, when a turned down application lists things to fix.</summary>
	[TestMethod]
	public void Test_09b_NeedsChanges_RejectedWithFixes()
	{
		IdCardFacts Facts = new()
		{
			IdentityStatus = IdCardIdentityStatus.Approved,
			ApplicationStage = IdCardApplicationStage.Rejected,
			ReviewAsksForChanges = true,
			Now = now
		};

		Assert.AreEqual(IdCardState.NeedsChanges, IdCardStateMapper.Map(Facts));
	}

	/// <summary>Says a Personal ID, or a basic ID, has expired after its last valid day.</summary>
	[TestMethod]
	public void Test_10_Expired_PastLastValidDay()
	{
		Assert.AreEqual(IdCardState.Expired, IdCardStateMapper.Map(Personal(now.AddDays(-1))));
		Assert.AreEqual(IdCardState.Expired, IdCardStateMapper.Map(Personal(now.AddMinutes(-1))));

		IdCardFacts BasicExpired = new()
		{
			IdentityStatus = IdCardIdentityStatus.Approved,
			IdentityValidTo = now.AddDays(-1),
			Now = now
		};

		Assert.AreEqual(IdCardState.Expired, IdCardStateMapper.Map(BasicExpired));
	}

	/// <summary>Shows a renewal in progress rather than the expired ID, since it says what happens next.</summary>
	[TestMethod]
	public void Test_10a_Expired_RenewalInProgressWins()
	{
		Assert.AreEqual(IdCardState.Checking, IdCardStateMapper.Map(Personal(now.AddDays(-3), IdCardApplicationStage.Checking)));
		Assert.AreEqual(IdCardState.NotSent, IdCardStateMapper.Map(Personal(now.AddDays(-3), IdCardApplicationStage.Draft)));
	}

	/// <summary>Says the ID is blocked when it was reported as misused.</summary>
	[TestMethod]
	public void Test_11_Blocked_Compromised()
	{
		IdCardFacts Facts = new()
		{
			IdentityStatus = IdCardIdentityStatus.Compromised,
			IdentityHasName = true,
			IdentityValidTo = now.AddYears(1),
			Now = now
		};

		Assert.AreEqual(IdCardState.Blocked, IdCardStateMapper.Map(Facts));
	}

	/// <summary>Says the ID was replaced when the identity in use was obsoleted and there is no newer one.</summary>
	[TestMethod]
	public void Test_12_Replaced_Obsoleted()
	{
		IdCardFacts Facts = new()
		{
			IdentityStatus = IdCardIdentityStatus.Obsoleted,
			IdentityHasName = true,
			IdentityValidTo = now.AddYears(1),
			Now = now
		};

		Assert.AreEqual(IdCardState.Replaced, IdCardStateMapper.Map(Facts));
	}

	/// <summary>Shows a new application rather than a replaced or blocked ID.</summary>
	[TestMethod]
	public void Test_12a_Replaced_NewApplicationWins()
	{
		IdCardFacts Replaced = new()
		{
			IdentityStatus = IdCardIdentityStatus.Obsoleted,
			ApplicationStage = IdCardApplicationStage.Finishing,
			Now = now
		};
		IdCardFacts Blocked = new()
		{
			IdentityStatus = IdCardIdentityStatus.Compromised,
			ApplicationStage = IdCardApplicationStage.Draft,
			Now = now
		};

		Assert.AreEqual(IdCardState.Finishing, IdCardStateMapper.Map(Replaced));
		Assert.AreEqual(IdCardState.NotSent, IdCardStateMapper.Map(Blocked));
	}

	/// <summary>Says an application ran out of time on the card of a user with the basic ID, but a usable Personal ID still
	/// shows, and the user applies again from there.</summary>
	[TestMethod]
	public void Test_12b_RanOutOfTime_ShownUnderBasicId()
	{
		Assert.AreEqual(IdCardState.RanOutOfTime, IdCardStateMapper.Map(Basic(IdCardApplicationStage.RanOutOfTime)));
		Assert.AreEqual(IdCardState.RanOutOfTime, IdCardStateMapper.Map(new IdCardFacts { ApplicationStage = IdCardApplicationStage.RanOutOfTime, Now = now }));
		Assert.AreEqual(IdCardState.Verified, IdCardStateMapper.Map(Personal(now.AddYears(1), IdCardApplicationStage.RanOutOfTime)));
	}

	/// <summary>Says a final application made from an approved preview waits for review only when the review of that final
	/// application left details open; a review of the preview, or one that asks for changes, does not count.</summary>
	[TestMethod]
	public void Test_12c_FinalWaitsForReview_OnlyOpenDetailsOfTheFinal()
	{
		ApplicationReview Open = new() { ApplicationId = "final@legal.example", UnvalidatedClaims = ["FIRST", "PNR"] };
		ApplicationReview OfPreview = new() { ApplicationId = "preview@legal.example", UnvalidatedClaims = ["FIRST"] };
		ApplicationReview Changes = new() { ApplicationId = "final@legal.example", InvalidClaims = ["FIRST"] };
		ApplicationReview OnlyTechnical = new() { ApplicationId = "final@legal.example", UnvalidatedClaims = ["JID", "DEVICE_ID"] };

		Assert.IsTrue(IdCardStateMapper.FinalWaitsForReview(Open, "final@legal.example"));
		Assert.IsFalse(IdCardStateMapper.FinalWaitsForReview(OfPreview, "final@legal.example"));
		Assert.IsFalse(IdCardStateMapper.FinalWaitsForReview(Changes, "final@legal.example"));
		Assert.IsFalse(IdCardStateMapper.FinalWaitsForReview(OnlyTechnical, "final@legal.example"));
		Assert.IsFalse(IdCardStateMapper.FinalWaitsForReview(Open, null));
		Assert.IsFalse(IdCardStateMapper.FinalWaitsForReview(null, "final@legal.example"));
	}

	/// <summary>Gives each state its own stable key, which automation ids use.</summary>
	[TestMethod]
	public void Test_13_KeyOf_StableAndUnique()
	{
		Dictionary<IdCardState, string> Expected = new()
		{
			[IdCardState.BasicId] = "basic",
			[IdCardState.Checking] = "checking",
			[IdCardState.NeedsChanges] = "needschanges",
			[IdCardState.Verified] = "verified",
			[IdCardState.ExpiresSoon] = "expiressoon",
			[IdCardState.NotSent] = "notsent",
			[IdCardState.WaitingForPeople] = "waitingforpeople",
			[IdCardState.Finishing] = "finishing",
			[IdCardState.NotApproved] = "notapproved",
			[IdCardState.Expired] = "expired",
			[IdCardState.Blocked] = "blocked",
			[IdCardState.Replaced] = "replaced",
			[IdCardState.RanOutOfTime] = "ranoutoftime"
		};

		Assert.AreEqual(13, Enum.GetValues<IdCardState>().Length);
		foreach (IdCardState State in Enum.GetValues<IdCardState>())
			Assert.AreEqual(Expected[State], IdCardStateMapper.KeyOf(State));
	}

	/// <summary>Counts days on the user's calendar to the last valid day, and knows no days without an end.</summary>
	[TestMethod]
	public void Test_14_DaysLeft_CalendarDays()
	{
		IdCardFacts Tomorrow = new() { IdentityValidTo = new DateTime(2026, 11, 20, 0, 0, 0), Now = new DateTime(2026, 11, 19, 23, 0, 0) };
		IdCardFacts Today = new() { IdentityValidTo = new DateTime(2026, 11, 19, 23, 59, 0), Now = new DateTime(2026, 11, 19, 8, 0, 0) };

		Assert.AreEqual(1, IdCardStateMapper.DaysLeft(Tomorrow));
		Assert.AreEqual(0, IdCardStateMapper.DaysLeft(Today));
		Assert.IsNull(IdCardStateMapper.DaysLeft(new IdCardFacts { Now = now }));
	}

	/// <summary>Counts the days in the phone's time zone, where the last valid moment can fall on the next day.</summary>
	[TestMethod]
	public void Test_14a_DaysLeft_LocalCalendar()
	{
		DateTime ValidTo = new(2026, 11, 20, 23, 30, 0, DateTimeKind.Utc);
		DateTime Now = new(2026, 11, 19, 12, 0, 0, DateTimeKind.Utc);

		Assert.AreEqual(1, IdCardStateMapper.DaysLeft(new IdCardFacts { IdentityValidTo = ValidTo, Now = Now }));
		Assert.AreEqual(2, IdCardStateMapper.DaysLeft(new IdCardFacts { IdentityValidTo = ValidTo, Now = Now, LocalOffset = TimeSpan.FromHours(2) }));
	}

	/// <summary>Lets only an approved ID that has not expired be shown.</summary>
	[TestMethod]
	public void Test_15_IsUsable_ApprovedAndValid()
	{
		Assert.IsTrue(IdCardStateMapper.IsUsable(Basic()));
		Assert.IsTrue(IdCardStateMapper.IsUsable(Personal(now.AddDays(1))));
		Assert.IsFalse(IdCardStateMapper.IsUsable(Personal(now.AddDays(-1))));
		Assert.IsFalse(IdCardStateMapper.IsUsable(new IdCardFacts { IdentityStatus = IdCardIdentityStatus.Compromised, Now = now }));
		Assert.IsFalse(IdCardStateMapper.IsUsable(new IdCardFacts { IdentityStatus = IdCardIdentityStatus.Created, Now = now }));
	}

	/// <summary>Reads every application status the KYC service names, and nothing else.</summary>
	[TestMethod]
	public void Test_16_StatusFromName_EveryKind()
	{
		string[] Names =
		[
			"None", "ReservedPreview", "PendingReview", "PreviewPendingReview", "PreviewRejected", "Finalizing",
			"FinalizationInProgress", "FinalPendingApproval", "Approved", "Rejected", "Obsoleted", "Compromised", "Expired",
			"RanOutOfTime"
		];

		CollectionAssert.AreEqual(Names, Enum.GetNames<IdCardApplicationStatus>());
		foreach (string Name in Names)
			Assert.AreEqual(Name, IdCardStateMapper.StatusFromName(Name).ToString());

		Assert.AreEqual(IdCardApplicationStatus.None, IdCardStateMapper.StatusFromName(null));
		Assert.AreEqual(IdCardApplicationStatus.None, IdCardStateMapper.StatusFromName("NoSuchStatus"));
		Assert.AreEqual(IdCardApplicationStatus.None, IdCardStateMapper.StatusFromName("99"));
	}

	/// <summary>Gives every application status its stage, and treats a stored application that was never sent as a draft.</summary>
	[TestMethod]
	public void Test_17_StageOf_EveryStatus()
	{
		Dictionary<IdCardApplicationStatus, IdCardApplicationStage> Expected = new()
		{
			[IdCardApplicationStatus.None] = IdCardApplicationStage.None,
			[IdCardApplicationStatus.ReservedPreview] = IdCardApplicationStage.Draft,
			[IdCardApplicationStatus.PendingReview] = IdCardApplicationStage.Checking,
			[IdCardApplicationStatus.PreviewPendingReview] = IdCardApplicationStage.Checking,
			[IdCardApplicationStatus.PreviewRejected] = IdCardApplicationStage.NeedsChanges,
			[IdCardApplicationStatus.Finalizing] = IdCardApplicationStage.Finishing,
			[IdCardApplicationStatus.FinalizationInProgress] = IdCardApplicationStage.Finishing,
			[IdCardApplicationStatus.FinalPendingApproval] = IdCardApplicationStage.Finishing,
			[IdCardApplicationStatus.Approved] = IdCardApplicationStage.None,
			[IdCardApplicationStatus.Rejected] = IdCardApplicationStage.Rejected,
			[IdCardApplicationStatus.Obsoleted] = IdCardApplicationStage.None,
			[IdCardApplicationStatus.Compromised] = IdCardApplicationStage.None,
			[IdCardApplicationStatus.Expired] = IdCardApplicationStage.None,
			[IdCardApplicationStatus.RanOutOfTime] = IdCardApplicationStage.RanOutOfTime
		};

		foreach (IdCardApplicationStatus Status in Enum.GetValues<IdCardApplicationStatus>())
			Assert.AreEqual(Expected[Status], IdCardStateMapper.StageOf(Status, false), Status.ToString());

		Assert.AreEqual(IdCardApplicationStage.Draft, IdCardStateMapper.StageOf(IdCardApplicationStatus.None, true));
		Assert.AreEqual(IdCardApplicationStage.Checking, IdCardStateMapper.StageOf(IdCardApplicationStatus.PendingReview, true));
	}

	/// <summary>Counts a stored application as never sent only without a stage and without any identity made from it.</summary>
	[TestMethod]
	public void Test_18_IsUnsent_NoStageNoIdentity()
	{
		Assert.IsTrue(IdCardStateMapper.IsUnsent(false, null, null, null));
		Assert.IsTrue(IdCardStateMapper.IsUnsent(false, " ", string.Empty, null));
		Assert.IsFalse(IdCardStateMapper.IsUnsent(true, null, null, null));
		Assert.IsFalse(IdCardStateMapper.IsUnsent(false, "id1", null, null));
		Assert.IsFalse(IdCardStateMapper.IsUnsent(false, null, "id2", null));
		Assert.IsFalse(IdCardStateMapper.IsUnsent(false, null, null, "id3"));
	}

	/// <summary>Asks for changes when a review lists details or photos to fix, and reads the reviewer's message.</summary>
	[TestMethod]
	public void Test_19_Review_ChangesAndMessage()
	{
		Assert.IsFalse(IdCardStateMapper.AsksForChanges(null));
		Assert.IsFalse(IdCardStateMapper.AsksForChanges(new ApplicationReview { Code = "ManualReview" }));
		Assert.IsTrue(IdCardStateMapper.AsksForChanges(new ApplicationReview { InvalidClaims = ["FIRST"] }));
		Assert.IsTrue(IdCardStateMapper.AsksForChanges(new ApplicationReview { InvalidPhotos = ["Passport"] }));
		Assert.IsTrue(IdCardStateMapper.AsksForChanges(new ApplicationReview
		{
			InvalidClaimDetails = [new ApplicationReviewClaimDetail("LAST", "Unreadable", null, null, null)]
		}));
		Assert.IsTrue(IdCardStateMapper.AsksForChanges(new ApplicationReview
		{
			InvalidPhotoDetails = [new ApplicationReviewPhotoDetail("face.jpg", "Photo", "Blurred", null, null, null)]
		}));

		Assert.IsNull(IdCardStateMapper.MessageOf(null));
		Assert.IsNull(IdCardStateMapper.MessageOf(new ApplicationReview { Message = "  " }));
		Assert.AreEqual("The passport has expired.", IdCardStateMapper.MessageOf(new ApplicationReview { Message = " The passport has expired. " }));
	}

	/// <summary>Reads a moment without a time zone as UTC, and moves a local moment to UTC.</summary>
	[TestMethod]
	public void Test_20_ToUtc_Kinds()
	{
		DateTime Unspecified = new(2028, 3, 14, 0, 0, 0, DateTimeKind.Unspecified);
		DateTime Utc = new(2028, 3, 14, 0, 0, 0, DateTimeKind.Utc);
		DateTime Local = new(2028, 3, 14, 0, 0, 0, DateTimeKind.Local);

		Assert.AreEqual(Utc, IdCardStateMapper.ToUtc(Unspecified));
		Assert.AreEqual(DateTimeKind.Utc, IdCardStateMapper.ToUtc(Unspecified).Kind);
		Assert.AreEqual(Utc, IdCardStateMapper.ToUtc(Utc));
		Assert.AreEqual(Local.ToUniversalTime(), IdCardStateMapper.ToUtc(Local));
	}

	/// <summary>Makes the facts of a user with the approved basic ID from sign up.</summary>
	private static IdCardFacts Basic(IdCardApplicationStage Stage = IdCardApplicationStage.None) => new()
	{
		IdentityStatus = IdCardIdentityStatus.Approved,
		ApplicationStage = Stage,
		Now = now
	};

	/// <summary>Makes the facts of a user with an approved Personal ID that is valid until a moment.</summary>
	private static IdCardFacts Personal(DateTime? ValidTo, IdCardApplicationStage Stage = IdCardApplicationStage.None) => new()
	{
		IdentityStatus = IdCardIdentityStatus.Approved,
		IdentityHasName = true,
		IdentityValidTo = ValidTo,
		ApplicationStage = Stage,
		Now = now
	};
}
