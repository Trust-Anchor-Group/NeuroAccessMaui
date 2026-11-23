using NeuroAccessMaui.UI.Pages.Identity;

namespace NeuroAccessMaui.UnitTests.Identity;

/// <summary>Checks what a check of an ID from someone else found, what the app may do with the ID afterwards, and the record it
/// keeps of a check that found the ID authentic.</summary>
[TestClass, TestCategory("Unit")]
public sealed class IdCheckRulesTests
{
	private const string fingerprint = "q83vEjRWeJq8sN7wESIzRA==";

	/// <summary>Valid signatures of an ID that is its provider's: checked.</summary>
	[TestMethod]
	public void Test_01_OutcomeOf_Valid_Checked()
	{
		Assert.AreEqual(IdCheck.Checked, IdCheckRules.OutcomeOf(true, true, false));
		Assert.AreEqual(IdCheck.Checked, IdCheckRules.OutcomeOf(true, true, true));
	}

	/// <summary>Signatures that don't check out, or an ID that isn't its provider's, can't be authentic, whatever else
	/// holds.</summary>
	[TestMethod]
	public void Test_02_OutcomeOf_Invalid_NotAuthentic()
	{
		Assert.AreEqual(IdCheck.NotAuthentic, IdCheckRules.OutcomeOf(false, true, true));
		Assert.AreEqual(IdCheck.NotAuthentic, IdCheckRules.OutcomeOf(true, false, true));
		Assert.AreEqual(IdCheck.NotAuthentic, IdCheckRules.OutcomeOf(null, false, true));
	}

	/// <summary>A check that couldn't run counts as checked before only with a record of this very copy.</summary>
	[TestMethod]
	public void Test_03_OutcomeOf_CouldNotRun()
	{
		Assert.AreEqual(IdCheck.CheckedEarlier, IdCheckRules.OutcomeOf(null, true, true));
		Assert.AreEqual(IdCheck.CouldNotCheck, IdCheckRules.OutcomeOf(null, true, false));
	}

	/// <summary>Details show for an ID found authentic, now or before; files are downloaded only for one found authentic
	/// now; a check is worth trying again only when it couldn't run.</summary>
	[TestMethod]
	public void Test_04_WhatEachOutcomeAllows()
	{
		Assert.IsTrue(IdCheckRules.ShowsDetails(IdCheck.Checked));
		Assert.IsTrue(IdCheckRules.ShowsDetails(IdCheck.CheckedEarlier));
		Assert.IsFalse(IdCheckRules.ShowsDetails(IdCheck.CouldNotCheck));
		Assert.IsFalse(IdCheckRules.ShowsDetails(IdCheck.NotAuthentic));

		Assert.IsTrue(IdCheckRules.MayDownload(IdCheck.Checked));
		Assert.IsFalse(IdCheckRules.MayDownload(IdCheck.CheckedEarlier));
		Assert.IsFalse(IdCheckRules.MayDownload(IdCheck.CouldNotCheck));
		Assert.IsFalse(IdCheckRules.MayDownload(IdCheck.NotAuthentic));

		Assert.IsTrue(IdCheckRules.CanTryAgain(IdCheck.CouldNotCheck));
		Assert.IsTrue(IdCheckRules.CanTryAgain(IdCheck.CheckedEarlier));
		Assert.IsFalse(IdCheckRules.CanTryAgain(IdCheck.Checked));
		Assert.IsFalse(IdCheckRules.CanTryAgain(IdCheck.NotAuthentic));
	}

	/// <summary>An ID is current only when approved and between its first and last valid moments.</summary>
	[TestMethod]
	public void Test_05_IsCurrent()
	{
		DateTime Now = new(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc);

		Assert.IsTrue(IdCheckRules.IsCurrent(true, Now.AddDays(-1), Now.AddDays(1), Now));
		Assert.IsFalse(IdCheckRules.IsCurrent(false, Now.AddDays(-1), Now.AddDays(1), Now));
		Assert.IsFalse(IdCheckRules.IsCurrent(true, Now.AddDays(-10), Now.AddDays(-1), Now), "Expired.");
		Assert.IsFalse(IdCheckRules.IsCurrent(true, Now.AddDays(1), Now.AddDays(10), Now), "Not valid yet.");
	}

	/// <summary>A record matches the very copy it was written for, and gives back when it was checked.</summary>
	[TestMethod]
	public void Test_06_Record_RoundTrip()
	{
		DateTime Checked = new(2026, 11, 19, 8, 30, 0, DateTimeKind.Utc);
		string Record = IdCheckRules.RecordOf(fingerprint, Checked);

		Assert.IsTrue(IdCheckRules.IsRecordOf(Record, fingerprint, out DateTime Read));
		Assert.AreEqual(Checked, Read);
		Assert.AreEqual(DateTimeKind.Utc, Read.Kind);
	}

	/// <summary>A record of another copy, a damaged record, or no record at all, never counts.</summary>
	[TestMethod]
	public void Test_07_Record_OtherCopy_False()
	{
		string Record = IdCheckRules.RecordOf(fingerprint, DateTime.UtcNow);

		Assert.IsFalse(IdCheckRules.IsRecordOf(Record, "AAAAAAAAAAAAAAAAAAAAAA==", out _));
		Assert.IsFalse(IdCheckRules.IsRecordOf(fingerprint + "|x", fingerprint, out _));
		Assert.IsFalse(IdCheckRules.IsRecordOf(fingerprint + "|-5", fingerprint, out _));
		Assert.IsFalse(IdCheckRules.IsRecordOf("|1", string.Empty, out _));
		Assert.IsFalse(IdCheckRules.IsRecordOf(null, fingerprint, out _));
		Assert.IsFalse(IdCheckRules.IsRecordOf(string.Empty, fingerprint, out _));
	}

	/// <summary>A check writes its record only when the kept one is of another copy, or older than an hour.</summary>
	[TestMethod]
	public void Test_08_NeedsNewRecord()
	{
		DateTime Now = new(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc);

		Assert.IsTrue(IdCheckRules.NeedsNewRecord(null, fingerprint, Now));
		Assert.IsTrue(IdCheckRules.NeedsNewRecord(IdCheckRules.RecordOf("other", Now), fingerprint, Now));
		Assert.IsTrue(IdCheckRules.NeedsNewRecord(IdCheckRules.RecordOf(fingerprint, Now.AddHours(-2)), fingerprint, Now));
		Assert.IsFalse(IdCheckRules.NeedsNewRecord(IdCheckRules.RecordOf(fingerprint, Now.AddMinutes(-10)), fingerprint, Now));
	}

	/// <summary>Records are kept per ID number, without regard to its case.</summary>
	[TestMethod]
	public void Test_09_RecordKeyOf()
	{
		Assert.AreEqual(IdCheckRules.RecordKeyOf("2C6F@Legal.Example.org"), IdCheckRules.RecordKeyOf("2c6f@legal.example.org"));
	}

	/// <summary>Only an ID checked now and valid now is stored as a contact's ID; an old, replaced or blocked one that is
	/// forwarded, or one checked only before, never is.</summary>
	[TestMethod]
	public void Test_10_MayStore()
	{
		Assert.IsTrue(IdCheckRules.MayStore(IdCheck.Checked, true));
		Assert.IsFalse(IdCheckRules.MayStore(IdCheck.Checked, false), "Authentic, but not current.");
		Assert.IsFalse(IdCheckRules.MayStore(IdCheck.CheckedEarlier, true));
		Assert.IsFalse(IdCheckRules.MayStore(IdCheck.CouldNotCheck, true));
		Assert.IsFalse(IdCheckRules.MayStore(IdCheck.NotAuthentic, true));
	}
}
