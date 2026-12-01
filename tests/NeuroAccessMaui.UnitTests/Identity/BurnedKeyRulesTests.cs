using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;

namespace NeuroAccessMaui.UnitTests.Identity;

/// <summary>Checks how the other IDs signed with a key burned by a misuse report are blocked, kept and let go.</summary>
[TestClass, TestCategory("Unit")]
public sealed class BurnedKeyRulesTests
{
	private const string account = "elin@example.org";
	private const string basicId = "basic-1111@legal.example.org";
	private const string reportedId = "personal-2222@legal.example.org";
	private const string newBasicId = "basic-9999@legal.example.org";
	private const string burnedKey = "AQIDBA==";
	private const string newKey = "CQoLDA==";

	private static readonly DateTime now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
	private static readonly BurnedKeyEntry entry = new(account, reportedId, burnedKey, now,
		[new SeenOwnId(reportedId, IdCardIdentityStatus.Compromised)]);
	private static readonly CheckedOwnId reported = Trusted(reportedId, IdCardIdentityStatus.Compromised, burnedKey);

	/// <summary>Blocks a trusted approved copy signed with the burned key, such as the basic ID under the reported one.</summary>
	[TestMethod]
	public void Test_01_ToBlock_TrustedApprovedWithBurnedKey()
	{
		CheckedOwnId Basic = Trusted(basicId, IdCardIdentityStatus.Approved, burnedKey);

		CollectionAssert.AreEqual(new[] { basicId }, BurnedKeyRules.ToBlock([Basic, reported], entry, [], []).ToArray());
	}

	/// <summary>Never blocks a copy that can't be trusted, such as a forged or old one, or one whose number comes twice.</summary>
	[TestMethod]
	public void Test_02_ToBlock_NeverUntrusted()
	{
		CheckedOwnId Forged = Trusted(newBasicId, IdCardIdentityStatus.Approved, burnedKey) with { IsTrusted = false };

		Assert.AreEqual(0, BurnedKeyRules.ToBlock([Forged, reported], entry, [], []).Count);
	}

	/// <summary>Blocks only copies approved or waiting for approval and signed with the key, never one with another key or one
	/// that has ended.</summary>
	[TestMethod]
	public void Test_03_ToBlock_OnlyApprovedOrWaitingWithTheKey()
	{
		CheckedOwnId NewBasic = Trusted(newBasicId, IdCardIdentityStatus.Approved, newKey);
		CheckedOwnId Pending = Trusted("pending-3333@legal.example.org", IdCardIdentityStatus.Created, burnedKey);
		CheckedOwnId Replaced = Trusted("old-4444@legal.example.org", IdCardIdentityStatus.Obsoleted, burnedKey);
		CheckedOwnId NoKey = Trusted("nokey-5555@legal.example.org", IdCardIdentityStatus.Approved, null);

		CollectionAssert.AreEqual(new[] { "pending-3333@legal.example.org" },
			BurnedKeyRules.ToBlock([NewBasic, Pending, Replaced, NoKey, reported], entry, [], []).ToArray());
	}

	/// <summary>Never blocks the application the phone keeps, or a reserved preview ID, whatever the list says.</summary>
	[TestMethod]
	public void Test_04_ToBlock_NeverApplicationOrPreview()
	{
		CheckedOwnId Application = Trusted("application-6666@legal.example.org", IdCardIdentityStatus.Created, burnedKey);
		CheckedOwnId Preview = Trusted("preview-7777@legal.example.org", IdCardIdentityStatus.Approved, burnedKey);

		IReadOnlyList<string> Found = BurnedKeyRules.ToBlock([Application, Preview, reported], entry, [],
			["APPLICATION-6666@legal.example.org", "preview-7777@legal.example.org", null]);

		Assert.AreEqual(0, Found.Count);
	}

	/// <summary>Never blocks an ID of which the phone keeps its own copy signed with another key, such as the ID in use or
	/// a new basic ID under a new Personal ID, even when the list says it has the burned key.</summary>
	[TestMethod]
	public void Test_05_ToBlock_PhoneCopyWithAnotherKey_Never()
	{
		CheckedOwnId InUse = Trusted(newBasicId, IdCardIdentityStatus.Approved, burnedKey);

		Assert.AreEqual(0, BurnedKeyRules.ToBlock([InUse, reported], entry, [Copy(newBasicId, newKey)], []).Count);
		Assert.AreEqual(0, BurnedKeyRules.ToBlock([InUse, reported], entry, [Copy(newBasicId, null)], []).Count);
	}

	/// <summary>Blocks an ID the phone keeps a copy of when that copy is signed with the burned key too.</summary>
	[TestMethod]
	public void Test_06_ToBlock_PhoneCopyWithBurnedKey_Blocked()
	{
		CheckedOwnId Basic = Trusted(basicId, IdCardIdentityStatus.Approved, burnedKey);

		CollectionAssert.AreEqual(new[] { basicId },
			BurnedKeyRules.ToBlock([Basic, reported], entry, [Copy(basicId, burnedKey)], []).ToArray());
	}

	/// <summary>Blocks nothing until the list shows the reported ID reported, as for a key kept on an update that was not
	/// true: the reported ID itself, still approved, is never blocked by the pass.</summary>
	[TestMethod]
	public void Test_06a_ToBlock_NothingUntilReportedShown()
	{
		CheckedOwnId StillApproved = Trusted(reportedId, IdCardIdentityStatus.Approved, burnedKey);
		CheckedOwnId Basic = Trusted(basicId, IdCardIdentityStatus.Approved, burnedKey);

		Assert.AreEqual(0, BurnedKeyRules.ToBlock([StillApproved, Basic], entry, [], []).Count);
		Assert.AreEqual(0, BurnedKeyRules.ToBlock([Basic], entry, [], []).Count, "Reported ID left out");
		Assert.AreEqual(0, BurnedKeyRules.ToBlock([Basic, reported with { IsTrusted = false }], entry, [], []).Count, "Not trusted");
	}

	/// <summary>Shows the reported ID reported only in a trusted copy that is blocked, or turned down.</summary>
	[TestMethod]
	public void Test_07_ReportedIsBlocked()
	{
		Assert.IsTrue(BurnedKeyRules.ReportedIsBlocked([reported], entry));
		Assert.IsTrue(BurnedKeyRules.ReportedIsBlocked([Trusted(reportedId, IdCardIdentityStatus.Rejected, burnedKey)], entry),
			"A reported ID that was waiting for approval is turned down");
		Assert.IsFalse(BurnedKeyRules.ReportedIsBlocked([reported with { IsTrusted = false }], entry), "Not trusted");
		Assert.IsFalse(BurnedKeyRules.ReportedIsBlocked([Trusted(reportedId, IdCardIdentityStatus.Approved, burnedKey)], entry),
			"Still approved");
		Assert.IsFalse(BurnedKeyRules.ReportedIsBlocked([], entry), "An empty list, forged or not, never lets a key go");
		Assert.IsFalse(BurnedKeyRules.ReportedIsBlocked([Trusted(basicId, IdCardIdentityStatus.Compromised, burnedKey)], entry),
			"Another ID");
	}

	/// <summary>Lets a key go only when the list read after the blocks shows the reported ID reported, nothing left to
	/// block, every seen ID ended, no copy that matters it could not trust, and the key has been kept long enough.</summary>
	[TestMethod]
	public void Test_08_MayDrop()
	{
		Assert.IsTrue(BurnedKeyRules.MayDrop(true, 0, true, false, true));
		Assert.IsFalse(BurnedKeyRules.MayDrop(false, 0, true, false, true), "Reported ID not shown reported");
		Assert.IsFalse(BurnedKeyRules.MayDrop(true, 1, true, false, true), "Something left to block");
		Assert.IsFalse(BurnedKeyRules.MayDrop(true, 0, false, false, true), "A seen ID not shown ended");
		Assert.IsFalse(BurnedKeyRules.MayDrop(true, 0, true, true, true), "A copy that matters could not be trusted");
		Assert.IsFalse(BurnedKeyRules.MayDrop(true, 0, true, false, false), "Not kept long enough");
	}

	/// <summary>Keeps the key when the server answered that the basic ID is gone, an unsigned error that may be forged, while
	/// the list read afterwards still shows it approved.</summary>
	[TestMethod]
	public void Test_08a_GoneAnswer_NeverDropsTheKey()
	{
		Assert.IsTrue(BurnedKeyRules.BlockDone(true, basicId, null, IdCardIdentityStatus.None, false), "Not tried again in the pass");

		CheckedOwnId[] After = [reported, Trusted(basicId, IdCardIdentityStatus.Approved, burnedKey)];

		Assert.IsFalse(MayDropOn(After, BurnedKeyRules.SeenIn(After, entry), now.AddDays(31)));
	}

	/// <summary>Keeps the key when the basic ID could not be checked right after the report: the reported ID checks out as
	/// blocked, nothing can be blocked, but a copy that matters is not trusted.</summary>
	[TestMethod]
	public void Test_08b_UncheckedBasicId_KeyKept()
	{
		CheckedOwnId[] Before = [reported, Trusted(basicId, IdCardIdentityStatus.Approved, burnedKey) with { IsTrusted = false }];

		Assert.AreEqual(0, BurnedKeyRules.ToBlock(Before, entry, [], []).Count);
		Assert.IsTrue(BurnedKeyRules.ReportedIsBlocked(Before, entry));
		Assert.IsTrue(BurnedKeyRules.HasUntrusted(Before, entry));
		Assert.IsFalse(MayDropOn(Before, BurnedKeyRules.SeenIn(Before, entry), now.AddDays(31)));
	}

	/// <summary>Keeps the key when a later list leaves out an ID last seen approved, as a forged list may.</summary>
	[TestMethod]
	public void Test_08c_SeenApprovedLeftOut_KeyKept()
	{
		BurnedKeyEntry SeenBefore = entry with
		{
			SeenIds = [new SeenOwnId(reportedId, IdCardIdentityStatus.Compromised), new SeenOwnId(basicId, IdCardIdentityStatus.Approved)]
		};
		CheckedOwnId[] After = [reported];

		Assert.IsFalse(BurnedKeyRules.ShownEnded(After, SeenBefore.SeenIds));
		Assert.IsFalse(MayDropOn(After, BurnedKeyRules.SeenIn(After, SeenBefore), now.AddDays(31)));
	}

	/// <summary>Lets the key go when an ID last seen waiting for approval is no longer listed: the server deletes such IDs
	/// when a new application is made.</summary>
	[TestMethod]
	public void Test_08d_SeenWaitingLeftOut_KeyDropped()
	{
		BurnedKeyEntry SeenBefore = entry with
		{
			SeenIds = [new SeenOwnId(reportedId, IdCardIdentityStatus.Compromised), new SeenOwnId(basicId, IdCardIdentityStatus.Created)]
		};
		CheckedOwnId[] After = [reported];

		Assert.IsTrue(BurnedKeyRules.ShownEnded(After, SeenBefore.SeenIds));
		Assert.IsTrue(MayDropOn(After, BurnedKeyRules.SeenIn(After, SeenBefore), now.AddDays(31)));
		Assert.IsFalse(BurnedKeyRules.ShownEnded([reported, Trusted(basicId, IdCardIdentityStatus.Created, burnedKey) with { IsTrusted = false }],
			SeenBefore.SeenIds), "Still listed, though not trusted");
	}

	/// <summary>Keeps the key for at least the minimum time after the report, even when every list shows all ended, so an ID
	/// left out of the first lists is still found.</summary>
	[TestMethod]
	public void Test_08e_MinimumTime_KeyKept()
	{
		CheckedOwnId[] After = [reported, Trusted(basicId, IdCardIdentityStatus.Compromised, burnedKey)];

		Assert.IsFalse(BurnedKeyRules.KeptLongEnough(now, now.AddDays(29)));
		Assert.IsTrue(BurnedKeyRules.KeptLongEnough(now, now.Add(BurnedKeyRules.MinimumKeep)));
		Assert.IsFalse(MayDropOn(After, BurnedKeyRules.SeenIn(After, entry), now.AddDays(1)));
		Assert.IsTrue(MayDropOn(After, BurnedKeyRules.SeenIn(After, entry), now.AddDays(30)));
	}

	/// <summary>Shows a seen ID ended when a trusted copy says it is blocked, turned down or replaced, but not when it is still
	/// approved, not trusted, or left out after being seen approved.</summary>
	[TestMethod]
	public void Test_08f_ShownEnded_EndedStates()
	{
		CheckedOwnId[] After =
		[
			reported,
			Trusted(basicId, IdCardIdentityStatus.Rejected, burnedKey),
			Trusted("old-4444@legal.example.org", IdCardIdentityStatus.Obsoleted, burnedKey),
			Trusted(newBasicId, IdCardIdentityStatus.Approved, burnedKey)
		];

		Assert.IsTrue(BurnedKeyRules.ShownEnded(After, [Seen(reportedId), Seen(basicId), Seen("OLD-4444@legal.example.org")]));
		Assert.IsFalse(BurnedKeyRules.ShownEnded(After, [Seen(newBasicId)]), "Still approved");
		Assert.IsFalse(BurnedKeyRules.ShownEnded(After, [Seen("missing-5555@legal.example.org")]), "Left out");
		Assert.IsFalse(BurnedKeyRules.ShownEnded([After[1] with { IsTrusted = false }], [Seen(basicId)]), "Not trusted");
		Assert.IsTrue(BurnedKeyRules.ShownEnded(After, []), "None");
	}

	/// <summary>Records the IDs a list shows signed with the key in a trusted copy, with the state they are shown in now, adds
	/// them to the ones seen before, and always counts the reported ID.</summary>
	[TestMethod]
	public void Test_08g_SeenIn()
	{
		BurnedKeyEntry Start = entry with
		{
			SeenIds = [new SeenOwnId("old-4444@legal.example.org", IdCardIdentityStatus.Approved), new SeenOwnId(basicId, IdCardIdentityStatus.Created)]
		};
		CheckedOwnId[] Listed =
		[
			Trusted(basicId, IdCardIdentityStatus.Approved, burnedKey),
			Trusted(newBasicId, IdCardIdentityStatus.Approved, newKey),
			Trusted("forged-6666@legal.example.org", IdCardIdentityStatus.Approved, burnedKey) with { IsTrusted = false }
		];

		BurnedKeyEntry Recorded = BurnedKeyRules.SeenIn(Listed, Start);

		CollectionAssert.AreEqual(new[]
		{
			new SeenOwnId(reportedId, IdCardIdentityStatus.Compromised),
			new SeenOwnId("old-4444@legal.example.org", IdCardIdentityStatus.Approved),
			new SeenOwnId(basicId, IdCardIdentityStatus.Approved)
		}, Recorded.SeenIds.ToArray());
	}

	/// <summary>Confirms a report whose answer was lost once a trusted list shows the reported ID reported, and only then.</summary>
	[TestMethod]
	public void Test_08ga_SeenIn_ConfirmsReport()
	{
		BurnedKeyEntry Lost = entry with { Confirmed = false };

		Assert.IsTrue(BurnedKeyRules.SeenIn([reported], Lost).Confirmed);
		Assert.IsFalse(BurnedKeyRules.SeenIn([Trusted(reportedId, IdCardIdentityStatus.Approved, burnedKey)], Lost).Confirmed,
			"Still approved");
		Assert.IsFalse(BurnedKeyRules.SeenIn([reported with { IsTrusted = false }], Lost).Confirmed, "Not trusted");
		Assert.IsTrue(BurnedKeyRules.SeenIn([], entry).Confirmed, "A confirmed report stays confirmed");
	}

	/// <summary>Lets a key go when its report never reached the server: kept long enough, and a trusted list still shows the
	/// reported ID not reported. Never sooner, never on an untrusted or missing copy, and never when it is shown reported.</summary>
	[TestMethod]
	public void Test_08h_NeverReported()
	{
		CheckedOwnId StillApproved = Trusted(reportedId, IdCardIdentityStatus.Approved, burnedKey);

		Assert.IsTrue(BurnedKeyRules.NeverReported([StillApproved], entry, true));
		Assert.IsFalse(BurnedKeyRules.NeverReported([StillApproved], entry, false), "Not kept long enough");
		Assert.IsFalse(BurnedKeyRules.NeverReported([StillApproved with { IsTrusted = false }], entry, true), "Not trusted");
		Assert.IsFalse(BurnedKeyRules.NeverReported([], entry, true), "Left out");
		Assert.IsFalse(BurnedKeyRules.NeverReported([reported], entry, true), "Shown reported");
		Assert.IsFalse(BurnedKeyRules.NeverReported([StillApproved, reported], entry, true), "Also shown reported");
	}

	/// <summary>Counts a block as done when the server no longer has the ID or no longer lets it change, or answers with
	/// that ID blocked and signatures that check out.</summary>
	[TestMethod]
	public void Test_09_BlockDone()
	{
		IdCardIdentityStatus Compromised = IdCardIdentityStatus.Compromised;

		Assert.IsTrue(BurnedKeyRules.BlockDone(true, basicId, null, IdCardIdentityStatus.None, false), "Gone");
		Assert.IsTrue(BurnedKeyRules.BlockDone(false, basicId, basicId, Compromised, true));
		Assert.IsTrue(BurnedKeyRules.BlockDone(false, basicId, basicId, IdCardIdentityStatus.Rejected, true), "A waiting ID turned down");
		Assert.IsFalse(BurnedKeyRules.BlockDone(false, basicId, basicId, Compromised, false), "Signatures not checked");
		Assert.IsFalse(BurnedKeyRules.BlockDone(false, basicId, reportedId, Compromised, true), "Another ID");
		Assert.IsFalse(BurnedKeyRules.BlockDone(false, basicId, basicId, IdCardIdentityStatus.Approved, true), "Still approved");
	}

	/// <summary>Checks the copies that matter: a reported ID, and any copy signed with a burned key, whatever its state.</summary>
	[TestMethod]
	public void Test_09a_Matters()
	{
		Assert.IsTrue(BurnedKeyRules.Matters(Facts(reportedId, IdCardIdentityStatus.Compromised, newKey), [entry]), "Reported ID");
		Assert.IsTrue(BurnedKeyRules.Matters(Facts(basicId, IdCardIdentityStatus.Approved, burnedKey), [entry]), "Burned key");
		Assert.IsTrue(BurnedKeyRules.Matters(Facts(basicId, IdCardIdentityStatus.Compromised, burnedKey), [entry]), "Blocked already");
		Assert.IsFalse(BurnedKeyRules.Matters(Facts(newBasicId, IdCardIdentityStatus.Approved, newKey), [entry]), "New key");
		Assert.IsFalse(BurnedKeyRules.Matters(Facts(newBasicId, IdCardIdentityStatus.Approved, null), [entry]), "No key");
	}

	/// <summary>Trusts a copy only when it matters, its number comes once, it holds the user's address, and its signatures
	/// were checked now.</summary>
	[TestMethod]
	public void Test_09b_IsTrusted()
	{
		Assert.IsTrue(BurnedKeyRules.IsTrusted(true, false, true, true));
		Assert.IsFalse(BurnedKeyRules.IsTrusted(false, false, true, true), "Does not matter");
		Assert.IsFalse(BurnedKeyRules.IsTrusted(true, true, true, true), "Number twice in the list");
		Assert.IsFalse(BurnedKeyRules.IsTrusted(true, false, false, true), "Another address");
		Assert.IsFalse(BurnedKeyRules.IsTrusted(true, false, true, false), "Signatures not checked now");
	}

	/// <summary>Finds a burned key, as when the phone still signs with the key of an ID it reported.</summary>
	[TestMethod]
	public void Test_09c_IsBurned()
	{
		Assert.IsTrue(BurnedKeyRules.IsBurned(burnedKey, [entry]));
		Assert.IsFalse(BurnedKeyRules.IsBurned(newKey, [entry]));
		Assert.IsFalse(BurnedKeyRules.IsBurned(null, [entry]));
		Assert.IsFalse(BurnedKeyRules.IsBurned(burnedKey, []));
	}

	/// <summary>Finds a copy that matters but can't be trusted, such as an unchecked or doubled one, and ignores others.</summary>
	[TestMethod]
	public void Test_09d_HasUntrusted()
	{
		Assert.IsTrue(BurnedKeyRules.HasUntrusted([Trusted(basicId, IdCardIdentityStatus.Approved, burnedKey) with { IsTrusted = false }],
			entry));
		Assert.IsTrue(BurnedKeyRules.HasUntrusted([Trusted(reportedId, IdCardIdentityStatus.Compromised, newKey) with { IsTrusted = false }],
			entry), "The reported ID itself");
		Assert.IsFalse(BurnedKeyRules.HasUntrusted([Trusted(newBasicId, IdCardIdentityStatus.Approved, newKey) with { IsTrusted = false }],
			entry), "Another key, so it does not matter");
		Assert.IsFalse(BurnedKeyRules.HasUntrusted([Trusted(basicId, IdCardIdentityStatus.Approved, burnedKey)], entry), "Trusted");
	}

	/// <summary>Picks the copies the phone keeps that are signed with a burned key, so it tests its keys against them before
	/// signing, and none when no key is burned.</summary>
	[TestMethod]
	public void Test_09e_WithBurnedKey()
	{
		(string Id, string? Key)[] Kept = [(reportedId, burnedKey), (newBasicId, newKey), ("nokey-5555@legal.example.org", null)];

		CollectionAssert.AreEqual(new[] { reportedId },
			BurnedKeyRules.WithBurnedKey(Kept, Copy => Copy.Key, [entry]).Select(Copy => Copy.Id).ToArray());
		Assert.AreEqual(0, BurnedKeyRules.WithBurnedKey(Kept, Copy => Copy.Key, []).Count, "No burned key");
		(string Id, string? Key)[] Renewed = [(newBasicId, newKey)];
		Assert.AreEqual(0, BurnedKeyRules.WithBurnedKey(Renewed, Copy => Copy.Key, [entry]).Count, "New keys");
	}

	/// <summary>Refuses a signature on behalf of the user's ID while a confirmed burned key is kept and the ID in use is
	/// signed with it, or there is no ID in use; allows it for an ID with new keys, or with no confirmed burned key.</summary>
	[TestMethod]
	public void Test_09f_RefusesIdSignature()
	{
		Assert.IsTrue(BurnedKeyRules.RefusesIdSignature(true, true, true), "ID in use signed with the burned key");
		Assert.IsTrue(BurnedKeyRules.RefusesIdSignature(true, false, false), "No ID in use");
		Assert.IsFalse(BurnedKeyRules.RefusesIdSignature(true, true, false), "New ID with new keys");
		Assert.IsFalse(BurnedKeyRules.RefusesIdSignature(false, false, false), "No confirmed burned key");
	}

	/// <summary>Writes the kept keys so they read back the same, with parts that hold separators kept intact, and the state
	/// each seen ID was last seen in.</summary>
	[TestMethod]
	public void Test_10_List_FormatAndParse()
	{
		BurnedKeyEntry Odd = new("a|b;c@example.org", "x;y|z@legal.example.org", "BQYHCA==", now.AddDays(-2),
			[new SeenOwnId("x;y|z@legal.example.org", IdCardIdentityStatus.Rejected), new SeenOwnId("p,q=r@legal.example.org",
				IdCardIdentityStatus.Created)], Confirmed: false);
		IReadOnlyList<BurnedKeyEntry> Entries = BurnedKeyList.Add([entry], Odd);

		string Text = BurnedKeyList.Format(Entries);
		IReadOnlyList<BurnedKeyEntry> Read = BurnedKeyList.Parse(Text);

		Assert.AreEqual(2, Read.Count);
		Assert.AreEqual(Text, BurnedKeyList.Format(Read));
		Assert.AreEqual(Odd.Account, Read[1].Account);
		Assert.AreEqual(Odd.ReportedId, Read[1].ReportedId);
		Assert.AreEqual(Odd.ReportedUtc, Read[1].ReportedUtc);
		CollectionAssert.AreEqual(Odd.SeenIds.ToArray(), Read[1].SeenIds.ToArray());
		Assert.IsFalse(Read[1].Confirmed);
		Assert.IsTrue(Read[0].Confirmed);
		Assert.AreEqual(string.Empty, BurnedKeyList.Format([]));
		Assert.AreEqual(0, BurnedKeyList.Parse(null).Count);
	}

	/// <summary>Leaves out stored parts that can't be read, and reads each entry once.</summary>
	[TestMethod]
	public void Test_11_List_ParseSkipsBadParts()
	{
		string Good = BurnedKeyList.Format([entry]);
		IReadOnlyList<BurnedKeyEntry> Read = BurnedKeyList.Parse(Good + ";broken;|only|;a|b|c|not-a-time|;" + Good);

		Assert.AreEqual(1, Read.Count);
		Assert.AreEqual(Good, BurnedKeyList.Format(Read));
	}

	/// <summary>Keeps an entry whose seen ID has a state that can't be read, with that ID as not ended, so the key is neither
	/// lost nor let go on it.</summary>
	[TestMethod]
	public void Test_11a_List_UnknownStateKeepsEntry()
	{
		string Text = "a|b|c|" + Uri.EscapeDataString(now.ToString("o", System.Globalization.CultureInfo.InvariantCulture)) +
			"|x=NoSuchState";

		IReadOnlyList<BurnedKeyEntry> Read = BurnedKeyList.Parse(Text);

		Assert.AreEqual(1, Read.Count);
		CollectionAssert.Contains(Read[0].SeenIds.ToArray(), new SeenOwnId("x", IdCardIdentityStatus.None));
		Assert.IsFalse(BurnedKeyRules.ShownEnded([], Read[0].SeenIds), "Not shown ended when left out");
	}

	/// <summary>Reads an entry stored without the confirmed part as confirmed, and one marked 0 as not.</summary>
	[TestMethod]
	public void Test_11b_List_ConfirmedPart()
	{
		string Head = "a|b|c|" + Uri.EscapeDataString(now.ToString("o", System.Globalization.CultureInfo.InvariantCulture)) + "|b=Compromised";

		Assert.IsTrue(BurnedKeyList.Parse(Head)[0].Confirmed, "Without the part");
		Assert.IsTrue(BurnedKeyList.Parse(Head + "|1")[0].Confirmed);
		Assert.IsFalse(BurnedKeyList.Parse(Head + "|0")[0].Confirmed);
		Assert.AreEqual(0, BurnedKeyList.Parse(Head + "|1|extra").Count, "Too many parts");
	}

	/// <summary>Adds an entry once, last, and removes entries that are done.</summary>
	[TestMethod]
	public void Test_12_List_AddAndRemove()
	{
		BurnedKeyEntry Other = new(account, "personal-8888@legal.example.org", "BQYHCA==", now, [Seen("personal-8888@legal.example.org")]);

		IReadOnlyList<BurnedKeyEntry> Entries = BurnedKeyList.Add([entry], Other);
		Entries = BurnedKeyList.Add(Entries, entry with { Account = account.ToUpperInvariant() });
		Entries = BurnedKeyList.Add(Entries, null);

		Assert.AreEqual(2, Entries.Count);
		CollectionAssert.AreEqual(new[] { Other }, BurnedKeyList.Remove(Entries, [entry]).ToArray());
	}

	/// <summary>Confirms a kept entry when the same entry is added confirmed, and never takes a confirmation back.</summary>
	[TestMethod]
	public void Test_12a_List_AddConfirms()
	{
		BurnedKeyEntry Lost = entry with { Confirmed = false };

		Assert.IsTrue(BurnedKeyList.Add([Lost], entry).Single().Confirmed);
		Assert.IsTrue(BurnedKeyList.Add([entry], Lost).Single().Confirmed);
		Assert.IsFalse(BurnedKeyList.Add([], Lost).Single().Confirmed);
	}

	/// <summary>Acts only on the keys of the account in use.</summary>
	[TestMethod]
	public void Test_13_List_OfAccount()
	{
		BurnedKeyEntry OtherAccount = entry with { Account = "someone@example.org" };
		IReadOnlyList<BurnedKeyEntry> Entries = [entry, OtherAccount];

		CollectionAssert.AreEqual(new[] { entry }, BurnedKeyList.OfAccount(Entries, account.ToUpperInvariant()).ToArray());
		Assert.AreEqual(0, BurnedKeyList.OfAccount(Entries, null).Count);
	}

	/// <summary>Applies what a pass found to the list as stored at the end: removes the entries that are done, adds the seen
	/// IDs to the others with the pass's states, and keeps an entry kept while the pass ran.</summary>
	[TestMethod]
	public void Test_14_List_Apply()
	{
		BurnedKeyEntry Done = new(account, "personal-8888@legal.example.org", "BQYHCA==", now, [Seen("personal-8888@legal.example.org")]);
		BurnedKeyEntry KeptMeanwhile = new(account, "personal-7777@legal.example.org", "CAkKCw==", now, [Seen("personal-7777@legal.example.org")]);
		BurnedKeyEntry Stored = entry with { SeenIds = [Seen(reportedId), new SeenOwnId(basicId, IdCardIdentityStatus.Approved)] };
		BurnedKeyEntry FromPass = entry with { SeenIds = [Seen(reportedId), new SeenOwnId(basicId, IdCardIdentityStatus.Compromised)] };

		IReadOnlyList<BurnedKeyEntry> Applied = BurnedKeyList.Apply([Stored, Done, KeptMeanwhile], [FromPass, Done], [Done]);

		Assert.AreEqual(2, Applied.Count);
		Assert.IsTrue(BurnedKeyList.Same(entry, Applied[0]));
		CollectionAssert.AreEqual(new[] { Seen(reportedId), new SeenOwnId(basicId, IdCardIdentityStatus.Compromised) },
			Applied[0].SeenIds.ToArray());
		Assert.AreSame(KeptMeanwhile, Applied[1]);
		Assert.IsTrue(BurnedKeyList.Apply([Stored with { Confirmed = false }], [FromPass], []).Single().Confirmed,
			"A pass that confirmed the report");
		Assert.IsFalse(BurnedKeyList.Apply([Stored with { Confirmed = false }], [FromPass with { Confirmed = false }], []).Single().Confirmed);
	}

	/// <summary>Leaves the keys of IDs signed with a burned key out of the keys moved to another phone, and keeps the rest of
	/// the export as it is.</summary>
	[TestMethod]
	public void Test_15_Export_LeavesOutBurnedKeys()
	{
		string Exported = "<LegalId xmlns=\"urn:example:onboarding\"><S n=\"k\" v=\"v\"/>" +
			"<State legalId=\"" + reportedId + "\" publicKey=\"" + burnedKey + "\" privateKey=\"cHJpdmF0ZQ==\"/>" +
			"<State legalId=\"" + newBasicId + "\" publicKey=\"" + newKey + "\" privateKey=\"bmV3\"/>" +
			"<C id=\"contract\"/></LegalId>";

		string Filtered = BurnedKeyExport.WithoutBurnedKeys(Exported, [burnedKey]);

		StringAssert.Contains(Filtered, newBasicId);
		StringAssert.Contains(Filtered, "<C id=\"contract\"");
		StringAssert.Contains(Filtered, "<S n=\"k\"");
		Assert.IsFalse(Filtered.Contains(reportedId, StringComparison.Ordinal), "The burned key's ID is left out");
		Assert.IsFalse(Filtered.Contains("cHJpdmF0ZQ==", StringComparison.Ordinal), "Its private key is left out");
		Assert.AreEqual(Exported, BurnedKeyExport.WithoutBurnedKeys(Exported, []), "Nothing burned");
	}

	/// <summary>
	/// Gets if a key is let go on a list, as a pass decides it at a moment, with no phone copies and nothing protected.
	/// </summary>
	/// <param name="Listed">The list read after the blocks.</param>
	/// <param name="Entry">The burned key, with its seen IDs.</param>
	/// <param name="NowUtc">The time of the pass.</param>
	/// <returns>If the key is let go.</returns>
	private static bool MayDropOn(IReadOnlyList<CheckedOwnId> Listed, BurnedKeyEntry Entry, DateTime NowUtc)
	{
		return BurnedKeyRules.MayDrop(
			BurnedKeyRules.ReportedIsBlocked(Listed, Entry),
			BurnedKeyRules.ToBlock(Listed, Entry, [], []).Count,
			BurnedKeyRules.ShownEnded(Listed, Entry.SeenIds),
			BurnedKeyRules.HasUntrusted(Listed, Entry),
			BurnedKeyRules.KeptLongEnough(Entry.ReportedUtc, NowUtc));
	}

	/// <summary>
	/// Makes a seen ID last seen blocked.
	/// </summary>
	/// <param name="Id">The ID's number.</param>
	/// <returns>The seen ID.</returns>
	private static SeenOwnId Seen(string Id)
	{
		return new SeenOwnId(Id, IdCardIdentityStatus.Compromised);
	}

	/// <summary>
	/// Makes a trusted copy of one of the user's IDs.
	/// </summary>
	/// <param name="Id">The ID's number.</param>
	/// <param name="Status">The ID's state.</param>
	/// <param name="ClientKey">The key the ID was signed with, if any.</param>
	/// <returns>The checked copy.</returns>
	private static CheckedOwnId Trusted(string Id, IdCardIdentityStatus Status, string? ClientKey)
	{
		return new CheckedOwnId(Facts(Id, Status, ClientKey), true);
	}

	/// <summary>
	/// Makes the facts of one of the user's IDs.
	/// </summary>
	/// <param name="Id">The ID's number.</param>
	/// <param name="Status">The ID's state.</param>
	/// <param name="ClientKey">The key the ID was signed with, if any.</param>
	/// <returns>The facts.</returns>
	private static OwnIdFacts Facts(string Id, IdCardIdentityStatus Status, string? ClientKey)
	{
		return new OwnIdFacts(Id, Status, now.AddMonths(-6), now.AddMonths(-6), now.AddMonths(18), ClientKey);
	}

	/// <summary>
	/// Makes the phone's own copy of an ID, by its number and key.
	/// </summary>
	/// <param name="Id">The ID's number.</param>
	/// <param name="ClientKey">The key of the copy, if any.</param>
	/// <returns>The copy.</returns>
	private static KeyValuePair<string, string?> Copy(string Id, string? ClientKey)
	{
		return new KeyValuePair<string, string?>(Id, ClientKey);
	}
}
