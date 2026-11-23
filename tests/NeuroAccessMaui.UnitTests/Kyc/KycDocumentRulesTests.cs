using System.Collections.Generic;
using NeuroAccessMaui.Services.Kyc.Models;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks which details a scanned document and its chip lock, and what comes after the last page and without the chip.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycDocumentRulesTests
{
	/// <summary>A read chip checks the document, and a scan counts until the user goes on without the chip.</summary>
	[TestMethod]
	public void Test_01_IsDocumentChecked_ChipOrKeptScan()
	{
		Assert.IsTrue(KycDocumentRules.IsDocumentChecked(true, true, false));
		Assert.IsTrue(KycDocumentRules.IsDocumentChecked(true, false, false));
		Assert.IsTrue(KycDocumentRules.IsDocumentChecked(true, true, true));
		Assert.IsTrue(KycDocumentRules.IsDocumentChecked(false, true, false));
		Assert.IsFalse(KycDocumentRules.IsDocumentChecked(false, true, true));
		Assert.IsFalse(KycDocumentRules.IsDocumentChecked(false, false, false));
	}

	/// <summary>Locks the fields the scan filled in while the scan is kept, before the chip is read.</summary>
	[TestMethod]
	public void Test_02_LockedFieldIds_ScanLocksItsFields()
	{
		HashSet<string> Locked = KycDocumentRules.LockedFieldIds(true, ["firstNames", "lastNames", "dob"], false, null);

		Assert.AreEqual(3, Locked.Count);
		Assert.IsTrue(Locked.Contains("FIRSTNAMES"));
		Assert.IsTrue(Locked.Contains("dob"));
	}

	/// <summary>Nothing stays locked once the scan is let go and no chip is read, whatever field list is left behind.</summary>
	[TestMethod]
	public void Test_03_LockedFieldIds_NoScanNoLock()
	{
		HashSet<string> Locked = KycDocumentRules.LockedFieldIds(false, ["firstNames"], false, ["lastNames"]);

		Assert.AreEqual(0, Locked.Count);
	}

	/// <summary>After the chip read, the fields the chip filled in are locked too.</summary>
	[TestMethod]
	public void Test_04_LockedFieldIds_ChipAddsItsFields()
	{
		HashSet<string> Locked = KycDocumentRules.LockedFieldIds(true, ["firstNames"], true, ["lastNames", "firstNames"]);

		CollectionAssert.AreEquivalent(new[] { "firstNames", "lastNames" }, new List<string>(Locked));
	}

	/// <summary>Only details read from the document are locked; what the user typed, such as the address, never is.</summary>
	[TestMethod]
	public void Test_05_LockedFieldIds_TypedFieldsStayEditable()
	{
		HashSet<string> Locked = KycDocumentRules.LockedFieldIds(true, ["firstNames"], true, ["lastNames"]);

		Assert.IsFalse(Locked.Contains("address"));
		Assert.IsFalse(Locked.Contains("orgName"));
		Assert.IsFalse(Locked.Contains("isOrg"));
	}

	/// <summary>Empty and blank identifiers are left out.</summary>
	[TestMethod]
	public void Test_06_LockedFieldIds_BlankIdsLeftOut()
	{
		HashSet<string> Locked = KycDocumentRules.LockedFieldIds(true, ["", " ", " dob "], false, null);

		CollectionAssert.AreEquivalent(new[] { "dob" }, new List<string>(Locked));
	}

	/// <summary>Locked details are said to come from the chip only when the chip filled in every one of them.</summary>
	[TestMethod]
	public void Test_07_SourceOf_ChipOnlyWhenAllFromChip()
	{
		Assert.AreEqual(KycDetailsSource.Chip, KycDocumentRules.SourceOf(["firstNames", "dob"], true, ["FIRSTNAMES", "dob", "lastNames"]));
		Assert.AreEqual(KycDetailsSource.Scan, KycDocumentRules.SourceOf(["firstNames", "pnr"], true, ["firstNames"]));
		Assert.AreEqual(KycDetailsSource.Scan, KycDocumentRules.SourceOf(["firstNames"], true, null));
		Assert.AreEqual(KycDetailsSource.Scan, KycDocumentRules.SourceOf(["firstNames"], false, ["firstNames"]));
		Assert.AreEqual(KycDetailsSource.None, KycDocumentRules.SourceOf([], true, ["firstNames"]));
	}

	/// <summary>Only a provider that does not require the chip lets the user go on without it.</summary>
	[TestMethod]
	public void Test_08_MayGoOnWithoutChip_UnlessRequired()
	{
		Assert.IsTrue(KycDocumentRules.MayGoOnWithoutChip(false));
		Assert.IsFalse(KycDocumentRules.MayGoOnWithoutChip(true));
	}

	/// <summary>Going on without the chip keeps the scan, starts over without one, and is blocked when the chip is required.</summary>
	[TestMethod]
	public void Test_09_WithoutChip_KeepStartOverOrBlocked()
	{
		Assert.AreEqual(KycWithoutChip.KeepScan, KycDocumentRules.WithoutChip(false, false, true));
		Assert.AreEqual(KycWithoutChip.StartOver, KycDocumentRules.WithoutChip(false, false, false));
		Assert.AreEqual(KycWithoutChip.Blocked, KycDocumentRules.WithoutChip(true, false, true));
		Assert.AreEqual(KycWithoutChip.Blocked, KycDocumentRules.WithoutChip(true, false, false));
	}

	/// <summary>A read chip always goes on, required or not.</summary>
	[TestMethod]
	public void Test_10_WithoutChip_ReadChipContinues()
	{
		Assert.AreEqual(KycWithoutChip.Continue, KycDocumentRules.WithoutChip(true, true, true));
		Assert.AreEqual(KycWithoutChip.Continue, KycDocumentRules.WithoutChip(false, true, true));
		Assert.AreEqual(KycWithoutChip.Continue, KycDocumentRules.WithoutChip(false, true, false));
	}

	/// <summary>Without the requirement, sending waits for the chip only after a scan whose chip is unread and not skipped.</summary>
	[TestMethod]
	public void Test_11_MustReadChipBeforeSending_OnlyPendingChip()
	{
		Assert.IsTrue(KycDocumentRules.MustReadChipBeforeSending(true, false, true, false, false));
		Assert.IsFalse(KycDocumentRules.MustReadChipBeforeSending(true, false, true, false, true));
		Assert.IsFalse(KycDocumentRules.MustReadChipBeforeSending(true, false, true, true, false));
		Assert.IsFalse(KycDocumentRules.MustReadChipBeforeSending(true, false, false, false, false));
		Assert.IsFalse(KycDocumentRules.MustReadChipBeforeSending(false, false, true, false, false));
	}

	/// <summary>When the chip is required, sending waits for it until it is read, even with nothing scanned.</summary>
	[TestMethod]
	public void Test_11a_MustReadChipBeforeSending_RequiredEvenWithoutScan()
	{
		Assert.IsTrue(KycDocumentRules.MustReadChipBeforeSending(true, true, false, false, false));
		Assert.IsTrue(KycDocumentRules.MustReadChipBeforeSending(true, true, true, false, true));
		Assert.IsFalse(KycDocumentRules.MustReadChipBeforeSending(true, true, false, true, false));
		Assert.IsFalse(KycDocumentRules.MustReadChipBeforeSending(false, true, false, false, false));
	}

	/// <summary>The form opens where something is needed after the chip read or after going on without it.</summary>
	[TestMethod]
	public void Test_12_OpensWhereSomethingIsNeeded_AfterChipOrSkip()
	{
		Assert.IsTrue(KycDocumentRules.OpensWhereSomethingIsNeeded(true, false));
		Assert.IsTrue(KycDocumentRules.OpensWhereSomethingIsNeeded(false, true));
		Assert.IsFalse(KycDocumentRules.OpensWhereSomethingIsNeeded(false, false));
	}

	/// <summary>After the last page of a scanned application whose chip is unread, the chip read comes next.</summary>
	[TestMethod]
	public void Test_13_AfterLastPage_UnreadChipIsNext()
	{
		Assert.AreEqual(KycAfterLastPage.ReadChip, KycDocumentRules.AfterLastPage(true, false, true, false, false, false));
	}

	/// <summary>The summary comes next once the chip is read, when the user went on without it, or without a scan.</summary>
	[TestMethod]
	public void Test_14_AfterLastPage_SummaryWhenNothingToRead()
	{
		Assert.AreEqual(KycAfterLastPage.Summary, KycDocumentRules.AfterLastPage(true, false, true, true, false, false));
		Assert.AreEqual(KycAfterLastPage.Summary, KycDocumentRules.AfterLastPage(true, false, true, false, true, false));
		Assert.AreEqual(KycAfterLastPage.Summary, KycDocumentRules.AfterLastPage(true, false, false, false, false, false));
	}

	/// <summary>The summary comes next when the chip can't be read here: the form doesn't offer it, or the phone can't.</summary>
	[TestMethod]
	public void Test_15_AfterLastPage_SummaryWhenChipNotOffered()
	{
		Assert.AreEqual(KycAfterLastPage.Summary, KycDocumentRules.AfterLastPage(false, false, true, false, false, false));
		Assert.AreEqual(KycAfterLastPage.Summary, KycDocumentRules.AfterLastPage(false, true, false, false, false, false));
		Assert.AreEqual(KycAfterLastPage.Summary, KycDocumentRules.AfterLastPage(false, false, true, true, false, true));
	}

	/// <summary>An outdated reservation sends the user to read the chip again, even after a read.</summary>
	[TestMethod]
	public void Test_16_AfterLastPage_OutdatedReservationReadsAgain()
	{
		Assert.AreEqual(KycAfterLastPage.ReadChip, KycDocumentRules.AfterLastPage(true, false, true, true, false, true));
	}

	/// <summary>When the chip is required and unread, the chip read comes next even with nothing scanned, so the summary
	/// and sending can't be reached without it.</summary>
	[TestMethod]
	public void Test_16a_AfterLastPage_RequiredChipWithoutScan()
	{
		Assert.AreEqual(KycAfterLastPage.ReadChip, KycDocumentRules.AfterLastPage(true, true, false, false, false, false));
		Assert.AreEqual(KycAfterLastPage.ReadChip, KycDocumentRules.AfterLastPage(true, true, true, true, false, true));
		Assert.AreEqual(KycAfterLastPage.Summary, KycDocumentRules.AfterLastPage(true, true, true, true, false, false));
	}

	/// <summary>A value changed after the chip read makes the reservation outdated, a typed address included.</summary>
	[TestMethod]
	public void Test_17_IsReservationOutdated_ChangedValue()
	{
		string[] Reserved = KycReviewFingerprints.Take(Values(("firstNames", "ELIN"), ("address", "Storgatan 4")));

		Assert.IsTrue(KycDocumentRules.IsReservationOutdated(true, Reserved, Values(("firstNames", "ELIN"), ("address", "Storgatan 5"))));
	}

	/// <summary>A field filled in, or emptied, after the chip read makes the reservation outdated.</summary>
	[TestMethod]
	public void Test_18_IsReservationOutdated_FilledOrEmptied()
	{
		string[] Reserved = KycReviewFingerprints.Take(Values(("firstNames", "ELIN"), ("address", "Storgatan 4"), ("orgName", null)));

		Assert.IsTrue(KycDocumentRules.IsReservationOutdated(true, Reserved,
			Values(("firstNames", "ELIN"), ("address", "Storgatan 4"), ("orgName", "Acme"))));
		Assert.IsTrue(KycDocumentRules.IsReservationOutdated(true, Reserved,
			Values(("firstNames", "ELIN"), ("address", ""), ("orgName", null))));
	}

	/// <summary>The same values keep the reservation current.</summary>
	[TestMethod]
	public void Test_18a_IsReservationOutdated_SameValuesCurrent()
	{
		string[] Reserved = KycReviewFingerprints.Take(Values(("firstNames", "ELIN"), ("address", "Storgatan 4"), ("orgName", null)));

		Assert.IsFalse(KycDocumentRules.IsReservationOutdated(true, Reserved,
			Values(("address", "Storgatan 4"), ("firstNames", "ELIN"), ("orgName", ""))));
	}

	/// <summary>Without a reservation, or without fingerprints, nothing is outdated here; the check before sending decides.</summary>
	[TestMethod]
	public void Test_19_IsReservationOutdated_UnknownIsCurrent()
	{
		string[] Reserved = KycReviewFingerprints.Take(Values(("firstNames", "ELIN")));

		Assert.IsFalse(KycDocumentRules.IsReservationOutdated(false, Reserved, Values(("firstNames", "ANNA"))));
		Assert.IsFalse(KycDocumentRules.IsReservationOutdated(true, null, Values(("firstNames", "ANNA"))));
	}

	/// <summary>The form fills empty fields from the current ID only before sending and while no chip read's reservation is held.</summary>
	[TestMethod]
	public void Test_20_MayPrefillFromProfile_NotWithReservation()
	{
		Assert.IsTrue(KycDocumentRules.MayPrefillFromProfile(false, false));
		Assert.IsFalse(KycDocumentRules.MayPrefillFromProfile(false, true));
		Assert.IsFalse(KycDocumentRules.MayPrefillFromProfile(true, false));
	}

	private static List<KeyValuePair<string, string?>> Values(params (string Id, string? Value)[] Fields)
	{
		List<KeyValuePair<string, string?>> Result = new();
		foreach ((string Id, string? Value) in Fields)
			Result.Add(new KeyValuePair<string, string?>(Id, Value));

		return Result;
	}
}
