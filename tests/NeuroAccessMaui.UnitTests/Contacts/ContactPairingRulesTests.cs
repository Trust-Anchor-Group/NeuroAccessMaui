using NeuroAccessMaui.Services.Contacts;

namespace NeuroAccessMaui.UnitTests.Contacts;

/// <summary>
/// Checks the rules for asking for someone's ID and to add them as a contact in one request, and for accepting their
/// contact request without asking: only from the same chat address, with the same checked and current ID, once, and within
/// a day.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class ContactPairingRulesTests
{
	private static readonly DateTime now = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

	/// <summary>A request that also asks to add the user is known by its petition ID, and a new one is different each time.</summary>
	[TestMethod]
	public void Test_01_NewPetitionId_AddsContact_Recognized()
	{
		string First = ContactPairingRules.NewPetitionId(true);
		string Second = ContactPairingRules.NewPetitionId(true);

		Assert.IsTrue(First.StartsWith(ContactPairingRules.PetitionIdPrefix, StringComparison.Ordinal));
		Assert.IsTrue(ContactPairingRules.AsksToAddContact(First));
		Assert.AreNotEqual(First, Second);
	}

	/// <summary>An ordinary request for the ID keeps the plain number it always had, and does not ask to add anyone.</summary>
	[TestMethod]
	public void Test_02_NewPetitionId_Plain_NotRecognized()
	{
		string Id = ContactPairingRules.NewPetitionId(false);

		Assert.IsTrue(Guid.TryParse(Id, out _));
		Assert.IsFalse(ContactPairingRules.AsksToAddContact(Id));
	}

	/// <summary>Only a petition ID that starts with the exact prefix, followed by more, asks to add the user.</summary>
	[TestMethod]
	public void Test_03_AsksToAddContact_OtherIds_False()
	{
		Assert.IsFalse(ContactPairingRules.AsksToAddContact(null));
		Assert.IsFalse(ContactPairingRules.AsksToAddContact(string.Empty));
		Assert.IsFalse(ContactPairingRules.AsksToAddContact(ContactPairingRules.PetitionIdPrefix));
		Assert.IsFalse(ContactPairingRules.AsksToAddContact("ADDCONTACT-" + Guid.NewGuid()));
		Assert.IsFalse(ContactPairingRules.AsksToAddContact("x" + ContactPairingRules.PetitionIdPrefix + Guid.NewGuid()));
	}

	/// <summary>A request from the same chat address, with the same checked and current ID, matches, whatever the letter case.</summary>
	[TestMethod]
	public void Test_04_Matches_SameAddressAndId_True()
	{
		ContactPairing Pairing = Pair("anna@example.org", "id1@legal.example.org", now);

		Assert.IsTrue(ContactPairingRules.Matches(Pairing, "anna@example.org", "id1@legal.example.org", true, now));
		Assert.IsTrue(ContactPairingRules.Matches(Pairing, "Anna@Example.org", "ID1@legal.example.org", true, now.AddHours(1)));
	}

	/// <summary>A request from another chat address does not match, even with the same ID.</summary>
	[TestMethod]
	public void Test_05_Matches_OtherAddress_False()
	{
		ContactPairing Pairing = Pair("anna@example.org", "id1@legal.example.org", now);

		Assert.IsFalse(ContactPairingRules.Matches(Pairing, "mallory@example.org", "id1@legal.example.org", true, now));
		Assert.IsFalse(ContactPairingRules.Matches(Pairing, "anna@example.org.evil", "id1@legal.example.org", true, now));
		Assert.IsFalse(ContactPairingRules.Matches(Pairing, null, "id1@legal.example.org", true, now));
	}

	/// <summary>A request from the same chat address with another ID does not match.</summary>
	[TestMethod]
	public void Test_06_Matches_OtherId_False()
	{
		ContactPairing Pairing = Pair("anna@example.org", "id1@legal.example.org", now);

		Assert.IsFalse(ContactPairingRules.Matches(Pairing, "anna@example.org", "id2@legal.example.org", true, now));
	}

	/// <summary>A request without a checked ID, as one whose ID was not signed or not the sender's own, does not match.</summary>
	[TestMethod]
	public void Test_07_Matches_NoCheckedId_False()
	{
		ContactPairing Pairing = Pair("anna@example.org", "id1@legal.example.org", now);

		Assert.IsFalse(ContactPairingRules.Matches(Pairing, "anna@example.org", null, true, now));
		Assert.IsFalse(ContactPairingRules.Matches(Pairing, "anna@example.org", string.Empty, true, now));
	}

	/// <summary>A request whose ID is not approved and valid now does not match.</summary>
	[TestMethod]
	public void Test_08_Matches_IdNotCurrent_False()
	{
		ContactPairing Pairing = Pair("anna@example.org", "id1@legal.example.org", now);

		Assert.IsFalse(ContactPairingRules.Matches(Pairing, "anna@example.org", "id1@legal.example.org", false, now));
	}

	/// <summary>A yes waits a day, and no longer.</summary>
	[TestMethod]
	public void Test_09_Matches_AfterADay_False()
	{
		ContactPairing Pairing = Pair("anna@example.org", "id1@legal.example.org", now);

		Assert.IsTrue(ContactPairingRules.Matches(Pairing, "anna@example.org", "id1@legal.example.org", true, now.Add(ContactPairingRules.Lifetime)));
		Assert.IsFalse(ContactPairingRules.Matches(Pairing, "anna@example.org", "id1@legal.example.org", true,
			now.Add(ContactPairingRules.Lifetime).AddSeconds(1)));
	}

	/// <summary>A yes from the future, as after the phone's clock was turned back, matches nothing.</summary>
	[TestMethod]
	public void Test_10_Matches_FromFuture_False()
	{
		ContactPairing Pairing = Pair("anna@example.org", "id1@legal.example.org", now.AddMinutes(5));

		Assert.IsFalse(ContactPairingRules.IsAlive(Pairing, now));
		Assert.IsFalse(ContactPairingRules.Matches(Pairing, "anna@example.org", "id1@legal.example.org", true, now));
	}

	/// <summary>A yes is used once: the same request sent again waits for the user.</summary>
	[TestMethod]
	public void Test_11_Take_UsedOnce()
	{
		List<ContactPairing> Kept = [Pair("anna@example.org", "id1@legal.example.org", now)];

		ContactPairing? First = ContactPairingRules.Take(Kept, "anna@example.org", "id1@legal.example.org", true, now, out List<ContactPairing> Left);
		ContactPairing? Again = ContactPairingRules.Take(Left, "anna@example.org", "id1@legal.example.org", true, now, out List<ContactPairing> LeftAgain);

		Assert.IsNotNull(First);
		Assert.AreEqual(0, Left.Count);
		Assert.IsNull(Again);
		Assert.AreEqual(0, LeftAgain.Count);
	}

	/// <summary>A request that matches nothing takes nothing, keeps the yeses that still wait, and drops the old ones.</summary>
	[TestMethod]
	public void Test_12_Take_NoMatch_KeepsWaiting_DropsOld()
	{
		ContactPairing Waiting = Pair("anna@example.org", "id1@legal.example.org", now.AddHours(-1));
		ContactPairing Old = Pair("bert@example.org", "id2@legal.example.org", now.AddDays(-2));

		ContactPairing? Found = ContactPairingRules.Take([Waiting, Old], "mallory@example.org", "id1@legal.example.org", true, now,
			out List<ContactPairing> Left);

		Assert.IsNull(Found);
		CollectionAssert.AreEqual(new[] { Waiting }, Left);
	}

	/// <summary>A request that matches takes only its own yes, and the others still wait.</summary>
	[TestMethod]
	public void Test_13_Take_Match_LeavesOthers()
	{
		ContactPairing Anna = Pair("anna@example.org", "id1@legal.example.org", now);
		ContactPairing Bert = Pair("bert@example.org", "id2@legal.example.org", now);

		ContactPairing? Found = ContactPairingRules.Take([Anna, Bert], "bert@example.org", "id2@legal.example.org", true, now,
			out List<ContactPairing> Left);

		Assert.AreEqual(Bert, Found);
		CollectionAssert.AreEqual(new[] { Anna }, Left);
	}

	/// <summary>A new yes for a chat address takes the place of the earlier one, and old yeses are dropped.</summary>
	[TestMethod]
	public void Test_14_Add_ReplacesSameAddress_DropsOld()
	{
		ContactPairing Earlier = Pair("anna@example.org", "id1@legal.example.org", now.AddHours(-2));
		ContactPairing Old = Pair("bert@example.org", "id2@legal.example.org", now.AddDays(-3));
		ContactPairing Other = Pair("carl@example.org", "id3@legal.example.org", now.AddHours(-1));
		ContactPairing Newer = Pair("ANNA@example.org", "id4@legal.example.org", now);

		List<ContactPairing> Kept = ContactPairingRules.Add([Earlier, Old, Other], Newer, now);

		CollectionAssert.AreEqual(new[] { Other, Newer }, Kept);
	}

	/// <summary>At most a set number of yeses are kept, and the oldest go first.</summary>
	[TestMethod]
	public void Test_15_Add_KeepsAtMostMax()
	{
		List<ContactPairing> Kept = [];

		for (int i = 0; i < ContactPairingRules.MaxKept + 5; i++)
			Kept = ContactPairingRules.Add(Kept, Pair("p" + i + "@example.org", "id" + i + "@legal.example.org", now), now);

		Assert.AreEqual(ContactPairingRules.MaxKept, Kept.Count);
		Assert.AreEqual("p5@example.org", Kept[0].BareJid);
		Assert.AreEqual("p" + (ContactPairingRules.MaxKept + 4) + "@example.org", Kept[^1].BareJid);
	}

	/// <summary>The request sent back goes without asking only while the user still has the ID they shared.</summary>
	[TestMethod]
	public void Test_16_SendsWithoutAsking_SameIdOnly()
	{
		Assert.IsTrue(ContactPairingRules.SendsWithoutAsking("mine@legal.example.org", "mine@legal.example.org"));
		Assert.IsTrue(ContactPairingRules.SendsWithoutAsking("Mine@legal.example.org", "mine@legal.example.org"));
		Assert.IsFalse(ContactPairingRules.SendsWithoutAsking("old@legal.example.org", "new@legal.example.org"));
		Assert.IsFalse(ContactPairingRules.SendsWithoutAsking(null, "mine@legal.example.org"));
		Assert.IsFalse(ContactPairingRules.SendsWithoutAsking("mine@legal.example.org", null));
		Assert.IsFalse(ContactPairingRules.SendsWithoutAsking(string.Empty, string.Empty));
	}

	/// <summary>Yeses written to text are read back the same.</summary>
	[TestMethod]
	public void Test_17_SerializeParse_RoundTrip()
	{
		List<ContactPairing> Pairings =
		[
			Pair("anna@example.org", "id1@legal.example.org", now),
			new ContactPairing("bert@example.org", "id2@legal.example.org", now.AddMinutes(-3), "other@legal.example.org")
		];

		List<ContactPairing> Read = ContactPairingRules.Parse(ContactPairingRules.Serialize(Pairings));

		CollectionAssert.AreEqual(Pairings, Read);
		Assert.AreEqual(DateTimeKind.Utc, Read[0].CreatedUtc.Kind);
	}

	/// <summary>Lines that can't be read are left out, and no text gives no yeses.</summary>
	[TestMethod]
	public void Test_18_Parse_BadLines_Skipped()
	{
		string Good = ContactPairingRules.Serialize([Pair("anna@example.org", "id1@legal.example.org", now)]);
		string Text = "broken\n" +
			"a@b\tid\tnot-a-number\tmine\n" +
			"a@b\tid\t-5\tmine\n" +
			"a@b\tid\t" + long.MaxValue + "\tmine\n" +
			"a@b\t\t1\tmine\n" +
			"a@b\tid\t1\tmine\textra\n" +
			Good;

		List<ContactPairing> Read = ContactPairingRules.Parse(Text);

		Assert.AreEqual(1, Read.Count);
		Assert.AreEqual("anna@example.org", Read[0].BareJid);
		Assert.AreEqual(0, ContactPairingRules.Parse(null).Count);
		Assert.AreEqual(0, ContactPairingRules.Parse(string.Empty).Count);
	}

	/// <summary>A yes with a tab or a line break in an address or ID number is not written, so it can't break the other lines.</summary>
	[TestMethod]
	public void Test_19_Serialize_SkipsUnstorable()
	{
		string Text = ContactPairingRules.Serialize(
		[
			Pair("anna@example.org\tx", "id1@legal.example.org", now),
			Pair("bert@example.org", "id2@legal.example.org\nx", now),
			new ContactPairing("carl@example.org", "id3@legal.example.org", now, string.Empty),
			Pair("dora@example.org", "id4@legal.example.org", now)
		]);

		List<ContactPairing> Read = ContactPairingRules.Parse(Text);

		Assert.AreEqual(1, Read.Count);
		Assert.AreEqual("dora@example.org", Read[0].BareJid);
	}

	/// <summary>Dropping a yes, as when the person is removed, drops only theirs, whatever the case, and the old ones.</summary>
	[TestMethod]
	public void Test_20_Without_DropsOnlyThatAddress()
	{
		ContactPairing Anna = Pair("anna@example.org", "id1@legal.example.org", now);
		ContactPairing Bert = Pair("bert@example.org", "id2@legal.example.org", now);
		ContactPairing Old = Pair("carl@example.org", "id3@legal.example.org", now.AddDays(-2));

		List<ContactPairing> Left = ContactPairingRules.Without([Anna, Bert, Old], "Anna@Example.org", now);

		CollectionAssert.AreEqual(new[] { Bert }, Left);
	}

	private static ContactPairing Pair(string BareJid, string LegalId, DateTime CreatedUtc)
	{
		return new ContactPairing(BareJid, LegalId, CreatedUtc, "mine@legal.example.org");
	}
}
