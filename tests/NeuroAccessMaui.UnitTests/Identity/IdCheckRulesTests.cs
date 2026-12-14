using NeuroAccessMaui.UI.Pages.Identity;

namespace NeuroAccessMaui.UnitTests.Identity;

/// <summary>Checks what a check of an ID from someone else found, what the app may do with the ID afterwards, and the record it
/// keeps of a check that found the ID authentic.</summary>
[TestClass, TestCategory("Unit")]
public sealed class IdCheckRulesTests
{
	private const string fingerprint = "q83vEjRWeJq8sN7wESIzRA==";

	/// <summary>Only a matching issuer can use a previous check when signatures cannot be checked now.</summary>
	/// <param name="Valid">Signature validation result, or null when unavailable.</param>
	/// <param name="Issuer">Whether the provider issued the identity.</param>
	/// <param name="Previous">Whether this copy passed an earlier check.</param>
	/// <param name="Expected">Result of the identity check.</param>
	[TestMethod]
	[DataRow(true, true, false, IdCheck.Checked)]
	[DataRow(true, true, true, IdCheck.Checked)]
	[DataRow(false, true, true, IdCheck.NotAuthentic)]
	[DataRow(true, false, true, IdCheck.NotAuthentic)]
	[DataRow(null, false, true, IdCheck.NotAuthentic)]
	[DataRow(null, true, true, IdCheck.CheckedEarlier)]
	[DataRow(null, true, false, IdCheck.CouldNotCheck)]
	public void Test_01_OutcomeOf(bool? Valid, bool Issuer, bool Previous, IdCheck Expected)
	{
		Assert.AreEqual(Expected, IdCheckRules.OutcomeOf(Valid, Issuer, Previous));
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

	/// <summary>An ID that came with a request is stored on the sender's contact only when the app's own check found it
	/// authentic now, it is valid now, and it holds the sender's own address, without regard to case or the device part.</summary>
	[TestMethod]
	public void Test_11_MayStoreOnContact_SendersCheckedCurrentId_True()
	{
		Assert.IsTrue(IdCheckRules.MayStoreOnContact(IdCheck.Checked, true, "bob@good.example", "bob@good.example"));
		Assert.IsTrue(IdCheckRules.MayStoreOnContact(IdCheck.Checked, true, "Bob@Good.example", "bob@good.example/phone"));
	}

	/// <summary>Nothing is stored from an ID that only Waher checked, one that isn't current, or one that isn't the sender's,
	/// such as a forged application with someone else's address.</summary>
	[TestMethod]
	public void Test_12_MayStoreOnContact_Otherwise_False()
	{
		Assert.IsFalse(IdCheckRules.MayStoreOnContact(IdCheck.NotAuthentic, true, "bob@good.example", "bob@good.example"));
		Assert.IsFalse(IdCheckRules.MayStoreOnContact(IdCheck.CouldNotCheck, true, "bob@good.example", "bob@good.example"));
		Assert.IsFalse(IdCheckRules.MayStoreOnContact(IdCheck.CheckedEarlier, true, "bob@good.example", "bob@good.example"));
		Assert.IsFalse(IdCheckRules.MayStoreOnContact(IdCheck.Checked, false, "bob@good.example", "bob@good.example"), "Not current.");
		Assert.IsFalse(IdCheckRules.MayStoreOnContact(IdCheck.Checked, true, "bob@good.example", "mallory@evil.example"),
			"Someone else's ID.");
		Assert.IsFalse(IdCheckRules.MayStoreOnContact(IdCheck.Checked, true, null, "bob@good.example"), "No address.");
	}

	/// <summary>An ID in the provider's list of the user's IDs is listed, and recorded, as an older ID only when it checks out
	/// now and holds the user's own address; a raced or forged entry is left out.</summary>
	[TestMethod]
	public void Test_13_ListsAsOlderId()
	{
		Assert.IsTrue(IdCheckRules.ListsAsOlderId(IdCheck.Checked, "elin@example.org", "Elin@example.org"));
		Assert.IsFalse(IdCheckRules.ListsAsOlderId(IdCheck.NotAuthentic, "elin@example.org", "elin@example.org"), "Forged copy.");
		Assert.IsFalse(IdCheckRules.ListsAsOlderId(IdCheck.CouldNotCheck, "elin@example.org", "elin@example.org"));
		Assert.IsFalse(IdCheckRules.ListsAsOlderId(IdCheck.CheckedEarlier, "elin@example.org", "elin@example.org"));
		Assert.IsFalse(IdCheckRules.ListsAsOlderId(IdCheck.Checked, "bob@good.example", "elin@example.org"), "Someone else's ID.");
		Assert.IsFalse(IdCheckRules.ListsAsOlderId(IdCheck.Checked, null, "elin@example.org"));
		Assert.IsFalse(IdCheckRules.ListsAsOlderId(IdCheck.Checked, "elin@example.org", null));
	}
}
