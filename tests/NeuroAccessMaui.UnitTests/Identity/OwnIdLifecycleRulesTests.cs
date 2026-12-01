using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.UI.Pages.Identity;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;

namespace NeuroAccessMaui.UnitTests.Identity;

/// <summary>Checks what happens to the user's own IDs when a Personal ID is approved or stopped, and how the server's answer
/// to a change is accepted.</summary>
[TestClass, TestCategory("Unit")]
public sealed class OwnIdLifecycleRulesTests
{
	private const string basicId = "basic-1111@legal.example.org";
	private const string personalId = "personal-2222@legal.example.org";
	private const string newerPersonalId = "personal-3333@legal.example.org";
	private const string key = "AQIDBA==";

	private static readonly DateTime now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

	/// <summary>Takes a full name, or a first and a last name, as a person's name, the way the ID card does.</summary>
	[TestMethod]
	public void Test_01_HasPersonName()
	{
		Assert.IsTrue(OwnIdRules.HasPersonName("Elin Berg", null, null));
		Assert.IsTrue(OwnIdRules.HasPersonName(null, "Elin", "Berg"));
		Assert.IsFalse(OwnIdRules.HasPersonName(null, "Elin", null));
		Assert.IsFalse(OwnIdRules.HasPersonName(null, null, "Berg"));
		Assert.IsFalse(OwnIdRules.HasPersonName(" ", " ", " "));
		Assert.IsFalse(OwnIdRules.HasPersonName(null, null, null));
	}

	/// <summary>Keeps an organization's ID without a person's name, as the ID card shows it as a basic ID too.</summary>
	[TestMethod]
	public void Test_02_ObsoletesOnApproval_OrganizationIdWithoutPersonName_Kept()
	{
		// An organization's ID holds ORGNAME and the like, but no FULLNAME, FIRST or LAST.
		bool HasPersonName = OwnIdRules.HasPersonName(null, null, null);

		Assert.IsFalse(OwnIdRules.ObsoletesOnApproval(false, HasPersonName));
	}

	/// <summary>Replaces a Personal ID when a new Personal ID is approved.</summary>
	[TestMethod]
	public void Test_03_ObsoletesOnApproval_PersonalId_Replaced()
	{
		Assert.IsTrue(OwnIdRules.ObsoletesOnApproval(false, OwnIdRules.HasPersonName(null, "Elin", "Berg")));
		Assert.IsTrue(OwnIdRules.ObsoletesOnApproval(false, OwnIdRules.HasPersonName("Elin Berg", null, null)));
	}

	/// <summary>Keeps the basic ID approved when a Personal ID is approved, so the user can go back to it.</summary>
	[TestMethod]
	public void Test_04_ObsoletesOnApproval_BasicId_Kept()
	{
		Assert.IsFalse(OwnIdRules.ObsoletesOnApproval(false, false));
	}

	/// <summary>Leaves an ID that has ended already as it is.</summary>
	[TestMethod]
	public void Test_05_ObsoletesOnApproval_Ended_LeftAlone()
	{
		Assert.IsFalse(OwnIdRules.ObsoletesOnApproval(true, true));
		Assert.IsFalse(OwnIdRules.ObsoletesOnApproval(true, false));
	}

	/// <summary>Lists the IDs that are approved and valid now to go back to, newest first.</summary>
	[TestMethod]
	public void Test_06_FallbackCandidates_NewestFirst()
	{
		OwnIdFacts Older = Approved("older-0000@legal.example.org", now.AddYears(-2).AddDays(1));
		OwnIdFacts Basic = Approved(basicId, now.AddMonths(-6));
		OwnIdFacts Stopped = Approved(personalId, now.AddMonths(-1));

		IReadOnlyList<OwnIdFacts> Found = Candidates([Older, Stopped, Basic], personalId);

		CollectionAssert.AreEqual(new[] { basicId, "older-0000@legal.example.org" }, Found.Select(Item => Item.Id).ToArray());
	}

	/// <summary>Never lists the ID that is stopped, also when it is the newest one, whatever the case of its number.</summary>
	[TestMethod]
	public void Test_07_FallbackCandidates_NeverTheStoppedId()
	{
		OwnIdFacts Stopped = Approved(personalId, now.AddDays(-1));

		Assert.AreEqual(0, Candidates([Stopped], personalId).Count);
		Assert.AreEqual(0, Candidates([Stopped], personalId.ToUpperInvariant()).Count);
	}

	/// <summary>Never lists an ID that is not approved: one waiting for approval, replaced, blocked or turned down.</summary>
	[TestMethod]
	public void Test_08_FallbackCandidates_NeverNotApproved()
	{
		foreach (IdCardIdentityStatus Status in new[] { IdCardIdentityStatus.Created, IdCardIdentityStatus.Obsoleted,
			IdCardIdentityStatus.Compromised, IdCardIdentityStatus.Rejected, IdCardIdentityStatus.None })
		{
			OwnIdFacts Item = Approved(basicId, now.AddMonths(-6)) with { Status = Status };

			Assert.AreEqual(0, Candidates([Item], personalId).Count, Status.ToString());
		}
	}

	/// <summary>Leaves out an approved ID that has expired or is not valid yet, and keeps an older one valid now.</summary>
	[TestMethod]
	public void Test_09_FallbackCandidates_SkipsExpiredAndNotYetValid()
	{
		OwnIdFacts Valid = Approved(basicId, now.AddMonths(-6));
		OwnIdFacts Expired = new("expired-4444@legal.example.org", IdCardIdentityStatus.Approved, now.AddMonths(-1),
			now.AddYears(-2), now.AddDays(-1), key);
		OwnIdFacts NotYetValid = new("future-5555@legal.example.org", IdCardIdentityStatus.Approved, now.AddDays(-1),
			now.AddDays(1), now.AddYears(2), key);

		IReadOnlyList<OwnIdFacts> Found = Candidates([Expired, NotYetValid, Valid], personalId);

		Assert.AreEqual(1, Found.Count);
		Assert.AreSame(Valid, Found[0]);
	}

	/// <summary>Lists nothing when the basic ID has expired, so the user gets a new basic ID, and skips IDs without a
	/// number.</summary>
	[TestMethod]
	public void Test_10_FallbackCandidates_None()
	{
		OwnIdFacts Basic = new(basicId, IdCardIdentityStatus.Approved, now.AddYears(-2).AddDays(-1),
			now.AddYears(-2).AddDays(-1), now.AddDays(-1), key);
		OwnIdFacts Stopped = Approved(personalId, now.AddMonths(-1));
		OwnIdFacts NoNumber = Approved(" ", now.AddDays(-1));

		Assert.AreEqual(0, Candidates([Basic, Stopped, NoNumber, null], personalId).Count);
		Assert.AreEqual(0, Candidates([], personalId).Count);
	}

	/// <summary>Refuses both copies of a number that comes twice in the list, such as an old approved copy next to an ended
	/// one, so the state of one copy is never taken for the other, and goes on to the next older ID.</summary>
	[TestMethod]
	public void Test_10a_FallbackCandidates_DuplicateNumbers_Refused()
	{
		OwnIdFacts Basic = Approved(basicId, now.AddMonths(-6));
		OwnIdFacts StaleCopy = Approved(newerPersonalId, now.AddMonths(-2));
		OwnIdFacts EndedCopy = StaleCopy with { Status = IdCardIdentityStatus.Obsoleted };

		IReadOnlyList<OwnIdFacts> Found = Candidates([StaleCopy, EndedCopy, Basic], personalId);

		Assert.AreEqual(1, Found.Count);
		Assert.AreSame(Basic, Found[0]);
		Assert.AreEqual(0, Candidates([Approved(basicId, now.AddMonths(-6)), Approved(basicId.ToUpperInvariant(), now)], personalId).Count);
	}

	/// <summary>Keeps each listed copy paired with its own facts: the object returned is the very one the facts were read
	/// from.</summary>
	[TestMethod]
	public void Test_10b_FallbackCandidates_KeepsTheListedObject()
	{
		Tuple<OwnIdFacts> First = Tuple.Create(Approved(basicId, now.AddMonths(-6)));
		Tuple<OwnIdFacts> Second = Tuple.Create(Approved("older-0000@legal.example.org", now.AddYears(-1)));

		IReadOnlyList<Tuple<OwnIdFacts>> Found = OwnIdLifecycleRules.FallbackCandidates<Tuple<OwnIdFacts>>([Second, First],
			Item => Item.Item1, personalId, now);

		Assert.AreEqual(2, Found.Count);
		Assert.AreSame(First, Found[0]);
		Assert.AreSame(Second, Found[1]);
	}

	/// <summary>Takes an ID as usable only when it holds the user's address, checks out now, the copy is current, and the
	/// phone can sign with it.</summary>
	[TestMethod]
	public void Test_11_CheckOf()
	{
		Assert.AreEqual(FallbackCheck.Usable, OwnIdLifecycleRules.CheckOf(true, IdCheck.Checked, true, true));
		Assert.AreEqual(FallbackCheck.Refused, OwnIdLifecycleRules.CheckOf(false, IdCheck.Checked, true, true), "Not the user's address");
		Assert.AreEqual(FallbackCheck.Refused, OwnIdLifecycleRules.CheckOf(true, IdCheck.NotAuthentic, true, true), "Forged");
		Assert.AreEqual(FallbackCheck.Refused, OwnIdLifecycleRules.CheckOf(true, IdCheck.Checked, false, true), "Copy not current");
		Assert.AreEqual(FallbackCheck.Unknown, OwnIdLifecycleRules.CheckOf(true, IdCheck.CouldNotCheck, true, true), "Provider silent");
		Assert.AreEqual(FallbackCheck.Unknown, OwnIdLifecycleRules.CheckOf(true, IdCheck.CheckedEarlier, true, false), "Checked before");
		Assert.AreEqual(FallbackCheck.Refused, OwnIdLifecycleRules.CheckOf(false, IdCheck.CouldNotCheck, true, true), "Address first");
	}

	/// <summary>Goes through the IDs newest first: takes the first usable one, passes over refused ones, and stops at one
	/// not known to be usable, never passing it over for an older one.</summary>
	[TestMethod]
	public void Test_11a_FallbackFrom_InAgeOrder()
	{
		Assert.AreEqual((FallbackOutcome.Usable, 0), OwnIdLifecycleRules.FallbackFrom([FallbackCheck.Usable, FallbackCheck.Usable]));
		Assert.AreEqual((FallbackOutcome.Usable, 1), OwnIdLifecycleRules.FallbackFrom([FallbackCheck.Refused, FallbackCheck.Usable]));
		Assert.AreEqual((FallbackOutcome.Usable, 2),
			OwnIdLifecycleRules.FallbackFrom([FallbackCheck.Refused, FallbackCheck.Refused, FallbackCheck.Usable]));
		Assert.AreEqual((FallbackOutcome.Unknown, 0), OwnIdLifecycleRules.FallbackFrom([FallbackCheck.Unknown, FallbackCheck.Usable]));
		Assert.AreEqual((FallbackOutcome.Unknown, 1),
			OwnIdLifecycleRules.FallbackFrom([FallbackCheck.Refused, FallbackCheck.Unknown, FallbackCheck.Usable]));
		Assert.AreEqual((FallbackOutcome.None, -1), OwnIdLifecycleRules.FallbackFrom([FallbackCheck.Refused, FallbackCheck.Refused]));
		Assert.AreEqual((FallbackOutcome.None, -1), OwnIdLifecycleRules.FallbackFrom([]));
	}

	/// <summary>Stops the search at a usable ID and at one not known to be usable, never at a refused one.</summary>
	[TestMethod]
	public void Test_11b_StopsAt()
	{
		Assert.IsTrue(OwnIdLifecycleRules.StopsAt(FallbackCheck.Usable));
		Assert.IsTrue(OwnIdLifecycleRules.StopsAt(FallbackCheck.Unknown));
		Assert.IsFalse(OwnIdLifecycleRules.StopsAt(FallbackCheck.Refused));
	}

	/// <summary>Does not pass over a real, current ID of the user's that the phone can't sign with: it is still the server's
	/// ID, so the stop changes nothing.</summary>
	[TestMethod]
	public void Test_11c_CheckOf_NoUsableKey_Unknown()
	{
		Assert.AreEqual(FallbackCheck.Unknown, OwnIdLifecycleRules.CheckOf(true, IdCheck.Checked, true, false));
		Assert.AreEqual((FallbackOutcome.Unknown, 0), OwnIdLifecycleRules.FallbackFrom([OwnIdLifecycleRules.CheckOf(true, IdCheck.Checked,
			true, false), FallbackCheck.Usable]));
	}

	/// <summary>Takes the copy of the ID to go back to, read again from its provider, only when it is the provider's own, the
	/// user's, approved and valid now.</summary>
	[TestMethod]
	public void Test_12_AcceptsFreshFallback()
	{
		DateTime From = now.AddMonths(-6);
		DateTime To = now.AddMonths(18);

		Assert.IsTrue(OwnIdLifecycleRules.AcceptsFreshFallback(true, true, true, From, To, now));
		Assert.IsFalse(OwnIdLifecycleRules.AcceptsFreshFallback(false, true, true, From, To, now), "No provider copy");
		Assert.IsFalse(OwnIdLifecycleRules.AcceptsFreshFallback(true, false, true, From, To, now), "Another address");
		Assert.IsFalse(OwnIdLifecycleRules.AcceptsFreshFallback(true, true, false, From, To, now), "Ended meanwhile");
		Assert.IsFalse(OwnIdLifecycleRules.AcceptsFreshFallback(true, true, true, From, now.AddSeconds(-1), now), "Expired");
	}

	/// <summary>Takes the copy read again from the provider when it is the provider's own, authentic, the user's and current;
	/// refuses it when the provider says the ID is gone or ended; and treats any other answer as not read.</summary>
	[TestMethod]
	public void Test_12a_FreshReadOf()
	{
		DateTime From = now.AddMonths(-6);
		DateTime To = now.AddMonths(18);

		Assert.AreEqual(FreshFallbackRead.Usable,
			OwnIdLifecycleRules.FreshReadOf(true, false, true, IdCheck.Checked, true, true, From, To, now));
		Assert.AreEqual(FreshFallbackRead.Refused,
			OwnIdLifecycleRules.FreshReadOf(true, true, false, IdCheck.CouldNotCheck, false, false, From, To, now), "Gone");
		Assert.AreEqual(FreshFallbackRead.Refused,
			OwnIdLifecycleRules.FreshReadOf(true, false, true, IdCheck.Checked, true, false, From, To, now), "Ended meanwhile");
		Assert.AreEqual(FreshFallbackRead.Refused,
			OwnIdLifecycleRules.FreshReadOf(true, false, true, IdCheck.Checked, true, true, From, now.AddSeconds(-1), now), "Expired");
		Assert.AreEqual(FreshFallbackRead.NotRead,
			OwnIdLifecycleRules.FreshReadOf(false, false, false, IdCheck.CouldNotCheck, false, false, From, To, now), "No answer");
		Assert.AreEqual(FreshFallbackRead.NotRead,
			OwnIdLifecycleRules.FreshReadOf(true, false, true, IdCheck.CouldNotCheck, true, true, From, To, now), "Not checked");
		Assert.AreEqual(FreshFallbackRead.NotRead,
			OwnIdLifecycleRules.FreshReadOf(true, false, false, IdCheck.Checked, true, true, From, To, now), "Another ID");
		Assert.AreEqual(FreshFallbackRead.NotRead,
			OwnIdLifecycleRules.FreshReadOf(true, false, true, IdCheck.NotAuthentic, true, true, From, To, now), "Forged");
		Assert.AreEqual(FreshFallbackRead.Refused,
			OwnIdLifecycleRules.FreshReadOf(true, false, true, IdCheck.CouldNotCheck, true, false, From, To, now), "Says ended, unchecked");
		Assert.AreEqual(FreshFallbackRead.Refused,
			OwnIdLifecycleRules.FreshReadOf(true, false, true, IdCheck.NotAuthentic, true, true, From, now.AddDays(-1), now),
			"Says expired, not authentic");
	}

	/// <summary>Accepts the server's answer that the Personal ID is stopped only when it is that very ID, obsoleted, with
	/// signatures that check out now.</summary>
	[TestMethod]
	public void Test_13_AcceptsAnswer_Stop()
	{
		IdCardIdentityStatus Obsoleted = IdCardIdentityStatus.Obsoleted;

		Assert.IsTrue(OwnIdRules.AcceptsAnswer(personalId, personalId.ToUpperInvariant(), Obsoleted, Obsoleted, true));
		Assert.IsFalse(OwnIdRules.AcceptsAnswer(personalId, personalId, Obsoleted, Obsoleted, false), "Signatures not checked");
		Assert.IsFalse(OwnIdRules.AcceptsAnswer(personalId, basicId, Obsoleted, Obsoleted, true), "Another ID");
		Assert.IsFalse(OwnIdRules.AcceptsAnswer(personalId, null, Obsoleted, Obsoleted, true), "No ID");
		Assert.IsFalse(OwnIdRules.AcceptsAnswer(personalId, personalId, IdCardIdentityStatus.Approved, Obsoleted, true), "Not stopped");
	}

	/// <summary>Accepts the server's answer to a report only when it is that very ID, with signatures that check out now, and
	/// blocked, or turned down when the ID was still waiting for approval when the user confirmed.</summary>
	[TestMethod]
	public void Test_13a_AcceptsReportAnswer()
	{
		IdCardIdentityStatus Approved = IdCardIdentityStatus.Approved;
		IdCardIdentityStatus Created = IdCardIdentityStatus.Created;
		IdCardIdentityStatus Compromised = IdCardIdentityStatus.Compromised;
		IdCardIdentityStatus Rejected = IdCardIdentityStatus.Rejected;

		Assert.IsTrue(OwnIdRules.AcceptsReportAnswer(Approved, personalId, personalId, Compromised, true));
		Assert.IsFalse(OwnIdRules.AcceptsReportAnswer(Approved, personalId, personalId, Rejected, true), "An approved ID is never turned down");
		Assert.IsTrue(OwnIdRules.AcceptsReportAnswer(Created, basicId, basicId, Rejected, true), "A waiting ID is turned down");
		Assert.IsTrue(OwnIdRules.AcceptsReportAnswer(Created, basicId, basicId, Compromised, true), "Approved while confirming");
		Assert.IsFalse(OwnIdRules.AcceptsReportAnswer(Created, basicId, basicId, Rejected, false), "Signatures not checked");
		Assert.IsFalse(OwnIdRules.AcceptsReportAnswer(Created, basicId, personalId, Rejected, true), "Another ID");
		Assert.IsFalse(OwnIdRules.AcceptsReportAnswer(Approved, personalId, personalId, Approved, true), "Not blocked");
		Assert.IsFalse(OwnIdRules.AcceptsReportAnswer(Created, basicId, basicId, Created, true), "Still waiting");
	}

	/// <summary>Ties the states Report is offered in to the answers it accepts: for each such state, the server's answer for it
	/// (blocked for an approved ID, turned down for one waiting for approval) is accepted, and shows the ID reported.</summary>
	[TestMethod]
	public void Test_13b_Report_OfferedStates_AcceptServerAnswer()
	{
		foreach (IdCardIdentityStatus Status in Enum.GetValues<IdCardIdentityStatus>())
		{
			bool Offered = IdentityViewRules.ActionsFor(IdentityViewer.Own, Status, true, true, false).ShowsReportMisused;
			if (!Offered)
				continue;

			// What the server makes of a report: a waiting ID is turned down, any other is blocked.
			IdCardIdentityStatus ServerAnswer = Status == IdCardIdentityStatus.Created ? IdCardIdentityStatus.Rejected :
				IdCardIdentityStatus.Compromised;

			Assert.IsTrue(OwnIdRules.AcceptsReportAnswer(Status, personalId, personalId, ServerAnswer, true), Status.ToString());
			Assert.IsTrue(OwnIdRules.IsReportedState(ServerAnswer), Status.ToString());
		}

		Assert.IsTrue(IdentityViewRules.ActionsFor(IdentityViewer.Own, IdCardIdentityStatus.Created, false, true, false).ShowsReportMisused);
		Assert.IsTrue(IdentityViewRules.ActionsFor(IdentityViewer.Own, IdCardIdentityStatus.Approved, true, true, false).ShowsReportMisused);
	}

	/// <summary>Decides the check of the server's answer: accepted with valid signatures, not verified when they could not
	/// be checked, refused when they are forged or the answer is not the ID and state asked for. A report goes on when the
	/// answer is accepted or not verified; a stop only when it is accepted.</summary>
	[TestMethod]
	public void Test_13c_AnswerCheckOf()
	{
		Assert.AreEqual(AnswerCheck.Accepted, OwnIdRules.AnswerCheckOf(true, true));
		Assert.AreEqual(AnswerCheck.Unverified, OwnIdRules.AnswerCheckOf(true, null));
		Assert.AreEqual(AnswerCheck.Refused, OwnIdRules.AnswerCheckOf(true, false));
		Assert.AreEqual(AnswerCheck.Refused, OwnIdRules.AnswerCheckOf(false, true));
		Assert.AreEqual(AnswerCheck.Refused, OwnIdRules.AnswerCheckOf(false, null));

		Assert.IsTrue(OwnIdRules.ReportProceeds(AnswerCheck.Accepted));
		Assert.IsTrue(OwnIdRules.ReportProceeds(AnswerCheck.Unverified));
		Assert.IsFalse(OwnIdRules.ReportProceeds(AnswerCheck.Refused));
		Assert.IsTrue(OwnIdRules.StopProceeds(AnswerCheck.Accepted));
		Assert.IsFalse(OwnIdRules.StopProceeds(AnswerCheck.Unverified));
		Assert.IsFalse(OwnIdRules.StopProceeds(AnswerCheck.Refused));
	}

	/// <summary>Finds the numbers that come more than once in a list, without regard to case.</summary>
	[TestMethod]
	public void Test_14_DuplicateIds()
	{
		IReadOnlySet<string> Duplicates = OwnIdRules.DuplicateIds([basicId, personalId, basicId.ToUpperInvariant(), null, " "]);

		Assert.AreEqual(1, Duplicates.Count);
		Assert.IsTrue(Duplicates.Contains(basicId));
	}

	/// <summary>Withdraws a sent application that waits for a decision.</summary>
	[TestMethod]
	public void Test_15_RunningApplicationOf_Sent()
	{
		RunningApplication Running = OwnIdLifecycleRules.RunningApplicationOf(personalId, newerPersonalId, true, null, false);

		Assert.AreEqual(newerPersonalId, Running.SentId);
		Assert.IsNull(Running.ReservedId);
		Assert.IsTrue(Running.IsRunning);
	}

	/// <summary>Withdraws the preview ID reserved for an application that is not sent yet.</summary>
	[TestMethod]
	public void Test_16_RunningApplicationOf_Reserved()
	{
		RunningApplication Running = OwnIdLifecycleRules.RunningApplicationOf(personalId, null, false, " reserved-8888@legal.example.org ", true);

		Assert.IsNull(Running.SentId);
		Assert.AreEqual("reserved-8888@legal.example.org", Running.ReservedId);
		Assert.IsTrue(Running.IsRunning);
	}

	/// <summary>Withdraws a reservation the profile holds as its application once, as a reservation.</summary>
	[TestMethod]
	public void Test_17_RunningApplicationOf_ReservationInProfile_OnlyReserved()
	{
		const string Reserved = "reserved-8888@legal.example.org";

		RunningApplication Running = OwnIdLifecycleRules.RunningApplicationOf(personalId, Reserved, true, Reserved, true);

		Assert.IsNull(Running.SentId);
		Assert.AreEqual(Reserved, Running.ReservedId);
	}

	/// <summary>Withdraws nothing when no application waits, when the reservation was sent, or when it is the ID in use.</summary>
	[TestMethod]
	public void Test_18_RunningApplicationOf_Nothing()
	{
		Assert.AreSame(RunningApplication.None, OwnIdLifecycleRules.RunningApplicationOf(personalId, null, false, null, false));
		Assert.IsFalse(OwnIdLifecycleRules.RunningApplicationOf(personalId, newerPersonalId, false, null, false).IsRunning);
		Assert.IsFalse(OwnIdLifecycleRules.RunningApplicationOf(personalId, null, false, "reserved-8888@legal.example.org", false).IsRunning);
		Assert.IsFalse(OwnIdLifecycleRules.RunningApplicationOf(personalId, personalId.ToUpperInvariant(), true, personalId, true).IsRunning);
	}

	/// <summary>Says nothing about an application on the sheet when none waits for a decision.</summary>
	[TestMethod]
	public void Test_19_NoteFor_NoApplication_None()
	{
		Assert.AreEqual(StopApplicationNote.None, OwnIdLifecycleRules.NoteFor(RunningApplication.None, IdApplicationRowState.None));
		Assert.AreEqual(StopApplicationNote.None, OwnIdLifecycleRules.NoteFor(RunningApplication.None, IdApplicationRowState.InReview));
	}

	/// <summary>Names the sent application on the sheet in the words of its row on Home.</summary>
	[TestMethod]
	public void Test_20_NoteFor_SentApplication()
	{
		RunningApplication Sent = new(newerPersonalId, null);

		Assert.AreEqual(StopApplicationNote.InReview, OwnIdLifecycleRules.NoteFor(Sent, IdApplicationRowState.InReview));
		Assert.AreEqual(StopApplicationNote.Checking, OwnIdLifecycleRules.NoteFor(Sent, IdApplicationRowState.Checking));
		Assert.AreEqual(StopApplicationNote.Other, OwnIdLifecycleRules.NoteFor(Sent, IdApplicationRowState.NeedsChanges));
		Assert.AreEqual(StopApplicationNote.Other, OwnIdLifecycleRules.NoteFor(Sent, IdApplicationRowState.Finishing));
	}

	/// <summary>Says nothing about an application that is not sent yet, which stays on the phone.</summary>
	[TestMethod]
	public void Test_21_NoteFor_NotSent_None()
	{
		RunningApplication Reserved = new(null, "reserved-8888@legal.example.org");

		Assert.AreEqual(StopApplicationNote.None, OwnIdLifecycleRules.NoteFor(Reserved, IdApplicationRowState.NotSent));
	}

	/// <summary>Compares ID numbers without regard to case or spaces around them, and never matches a missing number.</summary>
	[TestMethod]
	public void Test_22_SameId()
	{
		Assert.IsTrue(OwnIdRules.SameId(personalId, " " + personalId.ToUpperInvariant() + " "));
		Assert.IsFalse(OwnIdRules.SameId(personalId, basicId));
		Assert.IsFalse(OwnIdRules.SameId(null, null));
		Assert.IsFalse(OwnIdRules.SameId(personalId, null));
	}

	/// <summary>
	/// Gets the IDs to go back to from a list of facts, the facts standing for the listed copies.
	/// </summary>
	/// <param name="Identities">The listed IDs.</param>
	/// <param name="StoppedId">The number of the stopped Personal ID.</param>
	/// <returns>The IDs, newest first.</returns>
	private static IReadOnlyList<OwnIdFacts> Candidates(IEnumerable<OwnIdFacts?> Identities, string StoppedId)
	{
		return OwnIdLifecycleRules.FallbackCandidates<OwnIdFacts>(Identities, Item => Item, StoppedId, now);
	}

	/// <summary>
	/// Makes an approved ID made at a moment, valid from that day for two years and signed with the test key.
	/// </summary>
	/// <param name="Id">The ID's number.</param>
	/// <param name="Created">When it was made.</param>
	/// <returns>The facts.</returns>
	private static OwnIdFacts Approved(string Id, DateTime Created)
	{
		return new OwnIdFacts(Id, IdCardIdentityStatus.Approved, Created, Created.Date, Created.Date.AddYears(2), key);
	}
}
