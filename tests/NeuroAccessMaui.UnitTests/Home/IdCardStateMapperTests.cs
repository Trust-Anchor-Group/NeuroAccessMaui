using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;

namespace NeuroAccessMaui.UnitTests.Home;

/// <summary>Checks which of the ID card states the identity in use gives, and which buttons the card has.</summary>
[TestClass, TestCategory("Unit")]
public sealed class IdCardStateMapperTests
{
	private static readonly DateTime now = new(2026, 11, 19, 12, 0, 0);

	/// <summary>Shows the basic ID from sign up, with no name, as a basic ID while it is valid for more than 30 days, or has no known end.</summary>
	[TestMethod]
	public void Test_01_BasicId_ApprovedWithoutName()
	{
		Assert.AreEqual(IdCardState.BasicId, IdCardStateMapper.Map(Basic()));
		Assert.AreEqual(IdCardState.BasicId, IdCardStateMapper.Map(Basic(now.AddDays(31))));
	}

	/// <summary>Says there is no ID on this phone when the app has no identity, instead of showing a basic ID.</summary>
	[TestMethod]
	public void Test_01a_NoId_NoIdentity()
	{
		Assert.AreEqual(IdCardState.NoId, IdCardStateMapper.Map(new IdCardFacts { Now = now }));
		Assert.AreEqual(IdCardState.NoId, IdCardStateMapper.Map(new IdCardFacts { IdentityHasName = true, IdentityValidTo = now.AddYears(1), Now = now }));
	}

	/// <summary>Says a basic ID expires soon from 30 days before its last valid day, until that day.</summary>
	[TestMethod]
	public void Test_01b_BasicExpiresSoon_LastThirtyDays()
	{
		Assert.AreEqual(IdCardState.BasicExpiresSoon, IdCardStateMapper.Map(Basic(now.AddDays(30))));
		Assert.AreEqual(IdCardState.BasicExpiresSoon, IdCardStateMapper.Map(Basic(now.AddDays(1))));
		Assert.AreEqual(IdCardState.BasicExpiresSoon, IdCardStateMapper.Map(Basic(now.Date.AddHours(23))));
	}

	/// <summary>Says a basic ID has expired after its last valid moment, apart from a Personal ID that has.</summary>
	[TestMethod]
	public void Test_01c_BasicExpired_PastLastValidMoment()
	{
		Assert.AreEqual(IdCardState.BasicExpired, IdCardStateMapper.Map(Basic(now.AddDays(-1))));
		Assert.AreEqual(IdCardState.BasicExpired, IdCardStateMapper.Map(Basic(now.AddMinutes(-1))));
	}

	/// <summary>Says the ID is being checked while the identity in use itself waits for approval.</summary>
	[TestMethod]
	public void Test_02_Checking_IdentityWaitsForApproval()
	{
		IdCardFacts Facts = new() { IdentityStatus = IdCardIdentityStatus.Created, Now = now };

		Assert.AreEqual(IdCardState.Checking, IdCardStateMapper.Map(Facts));
	}

	/// <summary>Shows a verified Personal ID that is valid for more than 30 days, or has no known end.</summary>
	[TestMethod]
	public void Test_04_Verified_PersonalId()
	{
		Assert.AreEqual(IdCardState.Verified, IdCardStateMapper.Map(Personal(now.AddDays(31))));
		Assert.AreEqual(IdCardState.Verified, IdCardStateMapper.Map(Personal(null)));
	}

	/// <summary>Says a Personal ID expires soon from 30 days before its last valid day, until that day.</summary>
	[TestMethod]
	public void Test_05_ExpiresSoon_LastThirtyDays()
	{
		Assert.AreEqual(IdCardState.ExpiresSoon, IdCardStateMapper.Map(Personal(now.AddDays(30))));
		Assert.AreEqual(IdCardState.ExpiresSoon, IdCardStateMapper.Map(Personal(now.AddDays(12))));
		Assert.AreEqual(IdCardState.ExpiresSoon, IdCardStateMapper.Map(Personal(now.Date.AddHours(23))));
	}

	/// <summary>Says the ID was not approved when the identity in use was turned down.</summary>
	[TestMethod]
	public void Test_09_NotApproved_RejectedIdentity()
	{
		IdCardFacts Facts = new() { IdentityStatus = IdCardIdentityStatus.Rejected, Now = now };

		Assert.AreEqual(IdCardState.NotApproved, IdCardStateMapper.Map(Facts));
	}

	/// <summary>Says a Personal ID has expired after its last valid day.</summary>
	[TestMethod]
	public void Test_10_Expired_PastLastValidDay()
	{
		Assert.AreEqual(IdCardState.Expired, IdCardStateMapper.Map(Personal(now.AddDays(-1))));
		Assert.AreEqual(IdCardState.Expired, IdCardStateMapper.Map(Personal(now.AddMinutes(-1))));
	}

	/// <summary>Says the ID is blocked when it was reported as misused, also a basic ID.</summary>
	[TestMethod]
	public void Test_11_Blocked_Compromised()
	{
		IdCardFacts Named = new()
		{
			IdentityStatus = IdCardIdentityStatus.Compromised,
			IdentityHasName = true,
			IdentityValidTo = now.AddYears(1),
			Now = now
		};
		IdCardFacts Unnamed = new() { IdentityStatus = IdCardIdentityStatus.Compromised, Now = now };

		Assert.AreEqual(IdCardState.Blocked, IdCardStateMapper.Map(Named));
		Assert.AreEqual(IdCardState.Blocked, IdCardStateMapper.Map(Unnamed));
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

	/// <summary>Never gives the user's own card a state of an application, whatever the identity in use: an application is a row under the card.</summary>
	[TestMethod]
	public void Test_12a_Map_NeverAnApplicationState()
	{
		IdCardState[] ApplicationStates =
		[
			IdCardState.NotSent, IdCardState.NeedsChanges, IdCardState.WaitingForPeople, IdCardState.Finishing, IdCardState.RanOutOfTime
		];
		DateTime?[] Ends = [null, now.AddYears(1), now.AddDays(10), now.AddDays(-10)];

		foreach (IdCardIdentityStatus Status in Enum.GetValues<IdCardIdentityStatus>())
		{
			foreach (bool HasName in new[] { false, true })
			{
				foreach (DateTime? End in Ends)
				{
					IdCardFacts Facts = new() { IdentityStatus = Status, IdentityHasName = HasName, IdentityValidTo = End, Now = now };
					CollectionAssert.DoesNotContain(ApplicationStates, IdCardStateMapper.Map(Facts), $"{Status}, name {HasName}, end {End}");
				}
			}
		}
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
			[IdCardState.RanOutOfTime] = "ranoutoftime",
			[IdCardState.BasicExpiresSoon] = "basicexpiressoon",
			[IdCardState.BasicExpired] = "basicexpired",
			[IdCardState.NoId] = "noid"
		};

		Assert.AreEqual(16, Enum.GetValues<IdCardState>().Length);
		foreach (IdCardState State in Enum.GetValues<IdCardState>())
			Assert.AreEqual(Expected[State], IdCardStateMapper.KeyOf(State));

		Assert.AreEqual(Expected.Count, Expected.Values.Distinct(StringComparer.Ordinal).Count());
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

	/// <summary>Lets only an approved ID that has not expired be shown, also a basic ID that expires soon.</summary>
	[TestMethod]
	public void Test_15_IsUsable_ApprovedAndValid()
	{
		Assert.IsTrue(IdCardStateMapper.IsUsable(Basic()));
		Assert.IsTrue(IdCardStateMapper.IsUsable(Basic(now.AddDays(10))));
		Assert.IsFalse(IdCardStateMapper.IsUsable(Basic(now.AddDays(-1))));
		Assert.IsTrue(IdCardStateMapper.IsUsable(Personal(now.AddDays(1))));
		Assert.IsFalse(IdCardStateMapper.IsUsable(Personal(now.AddDays(-1))));
		Assert.IsFalse(IdCardStateMapper.IsUsable(new IdCardFacts { IdentityStatus = IdCardIdentityStatus.Compromised, Now = now }));
		Assert.IsFalse(IdCardStateMapper.IsUsable(new IdCardFacts { IdentityStatus = IdCardIdentityStatus.Created, Now = now }));
		Assert.IsFalse(IdCardStateMapper.IsUsable(new IdCardFacts { Now = now }));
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

	/// <summary>Counts only verified, expiring and expired IDs with the user's name as a Personal ID.</summary>
	[TestMethod]
	public void Test_21_IsPersonalId_NamedStatesOnly()
	{
		foreach (IdCardState State in Enum.GetValues<IdCardState>())
		{
			bool Expected = State is IdCardState.Verified or IdCardState.ExpiresSoon or IdCardState.Expired;
			Assert.AreEqual(Expected, IdCardStateMapper.IsPersonalId(State), State.ToString());
		}
	}

	/// <summary>Gives the basic ID Get your Personal ID, which gives way to an application under way, and shows the ID on a tap.</summary>
	[TestMethod]
	public void Test_22_Buttons_BasicId()
	{
		Assert.AreEqual(new IdCardButtons(IdCardAction.GetPersonalId, true), IdCardStateMapper.ButtonsOf(IdCardState.BasicId, true, false));
		Assert.AreEqual(new IdCardButtons(IdCardAction.None, true), IdCardStateMapper.ButtonsOf(IdCardState.BasicId, true, true));
	}

	/// <summary>Gives a verified Personal ID no button, with or without an application under way, and shows the ID on a tap.</summary>
	[TestMethod]
	public void Test_23_Buttons_Verified()
	{
		Assert.AreEqual(new IdCardButtons(IdCardAction.None, true), IdCardStateMapper.ButtonsOf(IdCardState.Verified, true, false));
		Assert.AreEqual(new IdCardButtons(IdCardAction.None, true), IdCardStateMapper.ButtonsOf(IdCardState.Verified, true, true));
	}

	/// <summary>Gives a Personal ID that expires soon Renew, and no button while a renewal is under way.</summary>
	[TestMethod]
	public void Test_24_Buttons_ExpiresSoon()
	{
		Assert.AreEqual(new IdCardButtons(IdCardAction.Renew, true), IdCardStateMapper.ButtonsOf(IdCardState.ExpiresSoon, true, false));
		Assert.AreEqual(new IdCardButtons(IdCardAction.None, true), IdCardStateMapper.ButtonsOf(IdCardState.ExpiresSoon, true, true));
	}

	/// <summary>Gives an expired Personal ID Renew, and no button while a renewal is under way. The ID can't be shown.</summary>
	[TestMethod]
	public void Test_25_Buttons_Expired()
	{
		Assert.AreEqual(new IdCardButtons(IdCardAction.Renew, false), IdCardStateMapper.ButtonsOf(IdCardState.Expired, false, false));
		Assert.AreEqual(new IdCardButtons(IdCardAction.None, false), IdCardStateMapper.ButtonsOf(IdCardState.Expired, false, true));
	}

	/// <summary>Gives a basic ID that expires soon Confirm phone and email, also with an application under way.</summary>
	[TestMethod]
	public void Test_26_Buttons_BasicExpiresSoon()
	{
		IdCardButtons Expected = new(IdCardAction.ConfirmPhoneAndEmail, true);

		Assert.AreEqual(Expected, IdCardStateMapper.ButtonsOf(IdCardState.BasicExpiresSoon, true, false));
		Assert.AreEqual(Expected, IdCardStateMapper.ButtonsOf(IdCardState.BasicExpiresSoon, true, true));
	}

	/// <summary>Gives an expired basic ID, a blocked ID, a replaced ID and no ID Confirm phone and email, also with an application under way.</summary>
	[TestMethod]
	public void Test_27_Buttons_ConfirmPhoneAndEmail()
	{
		IdCardButtons Expected = new(IdCardAction.ConfirmPhoneAndEmail, false);

		foreach (IdCardState State in new[] { IdCardState.BasicExpired, IdCardState.Blocked, IdCardState.Replaced, IdCardState.NoId })
		{
			Assert.AreEqual(Expected, IdCardStateMapper.ButtonsOf(State, false, false), State.ToString());
			Assert.AreEqual(Expected, IdCardStateMapper.ButtonsOf(State, false, true), State.ToString());
		}
	}

	/// <summary>Gives no See status button while the ID in use waits for approval, as the row for applications leads there, and Apply again when it was not approved, unless another application is under way.</summary>
	[TestMethod]
	public void Test_28_Buttons_IdInUseNotApprovedYet()
	{
		Assert.AreEqual(new IdCardButtons(IdCardAction.None, false), IdCardStateMapper.ButtonsOf(IdCardState.Checking, false, false));
		Assert.AreEqual(new IdCardButtons(IdCardAction.ApplyAgain, false), IdCardStateMapper.ButtonsOf(IdCardState.NotApproved, false, false));
		Assert.AreEqual(new IdCardButtons(IdCardAction.None, false), IdCardStateMapper.ButtonsOf(IdCardState.Checking, false, true));
		Assert.AreEqual(new IdCardButtons(IdCardAction.None, false), IdCardStateMapper.ButtonsOf(IdCardState.NotApproved, false, true));
	}

	/// <summary>Shows the ID on a tap exactly when it can be shown, never gives See status a button, and gives a button only for an action of the state.</summary>
	[TestMethod]
	public void Test_29_Buttons_TapAndOneButton()
	{
		foreach (IdCardState State in Enum.GetValues<IdCardState>())
		{
			foreach (bool CanShowId in new[] { false, true })
			{
				foreach (bool HasRow in new[] { false, true })
				{
					IdCardButtons Buttons = IdCardStateMapper.ButtonsOf(State, CanShowId, HasRow);
					string Case = $"{State}, show {CanShowId}, row {HasRow}";

					Assert.AreEqual(CanShowId, Buttons.TapShowsId, Case);
					Assert.AreNotEqual(IdCardAction.SeeStatus, Buttons.Action, Case);
					Assert.IsTrue(Buttons.Action == IdCardAction.None || Buttons.Action == IdCardStateMapper.ActionOf(State), Case);
				}
			}
		}
	}

	/// <summary>Makes the facts of a user with the approved basic ID from sign up, valid until a moment.</summary>
	private static IdCardFacts Basic(DateTime? ValidTo = null) => new()
	{
		IdentityStatus = IdCardIdentityStatus.Approved,
		IdentityValidTo = ValidTo,
		Now = now
	};

	/// <summary>Makes the facts of a user with an approved Personal ID that is valid until a moment.</summary>
	private static IdCardFacts Personal(DateTime? ValidTo) => new()
	{
		IdentityStatus = IdCardIdentityStatus.Approved,
		IdentityHasName = true,
		IdentityValidTo = ValidTo,
		Now = now
	};
}
