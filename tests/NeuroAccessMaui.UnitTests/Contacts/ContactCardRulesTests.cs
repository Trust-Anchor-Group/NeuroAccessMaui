using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Contacts.VCard;

namespace NeuroAccessMaui.UnitTests.Contacts
{
	/// <summary>Checks how a contact survives conversion, merging and sharing.</summary>
	[TestClass, TestCategory("Unit")]
	public sealed class ContactCardRulesTests
	{
		/// <summary>Legacy Jabber properties retain the bare chat address.</summary>
		[TestMethod]
		public void Test_01_LegacyCard_KeepsAddress()
		{
			VCard Card = VCardReader.Parse("BEGIN:VCARD\r\nVERSION:2.1\r\nX-JABBER:a@example.org/phone\r\nEND:VCARD")[0];
			Assert.AreEqual("a@example.org", ContactCardRules.EnsureChatLink(Card));
			Assert.AreEqual("xmpp:a@example.org", Card.Impp.Single());
		}

		/// <summary>A roster placeholder can pick up a name and a legal ID without changing the address.</summary>
		[TestMethod]
		public void Test_02_RosterCard_RestoresNameAndId()
		{
			VCard Target = new() { FormattedName = "asa" };
			Target.AddImpp("xmpp:asa@example.org");
			VCard Source = new() { FormattedName = "Åsa Andersson" };
			Source.SetSingle(ContactCardRules.LegalIdProperty, "id");
			Assert.IsTrue(ContactCardRules.IsFallback(Target, "asa@example.org"));
			Assert.AreEqual(ContactFields.Name | ContactFields.LegalId, ContactCardRules.Merge(Target, Source, true));
			Assert.AreEqual("Åsa Andersson", Target.DisplayName);
			Assert.AreEqual(ContactFields.None, ContactCardRules.Merge(Target, Source));
		}

		/// <summary>A legal ID alone counts as an update and a local alias wins over another name.</summary>
		[TestMethod]
		public void Test_03_Merge_PreservesAlias()
		{
			VCard Target = new() { FormattedName = "Grandma" };
			VCard Source = new() { FormattedName = "Anna" };
			Source.SetSingle(ContactCardRules.LegalIdProperty, "id");
			Assert.AreEqual(ContactFields.LegalId, ContactCardRules.Merge(Target, Source));
			Assert.AreEqual("Grandma", Target.DisplayName);
		}

		/// <summary>A standard phone contact needs no messaging address and keeps its phone and email.</summary>
		[TestMethod]
		public void Test_04_AddressBook_WithoutChat()
		{
			VCard Card = VCardReader.Parse("BEGIN:VCARD\nVERSION:3.0\nFN:Åsa\nTEL:+46701234567\nEMAIL:a@example.org\nEND:VCARD")[0];
			Assert.IsNull(ContactCardRules.EnsureChatLink(Card));
			VCard Copy = VCardReader.Parse(VCardWriter.Write(Card)).Single();
			Assert.AreEqual("Åsa", Copy.FormattedName);
			Assert.AreEqual("+46701234567", Copy.Telephones.Single().Value);
			Assert.IsTrue(ContactCardRules.SameDetails(Card, Copy));
		}

		/// <summary>Personal information stays out of the default share file.</summary>
		[TestMethod]
		public void Test_05_Export_RespectsChoices()
		{
			VCard Card = new() { FormattedName = "Anna", Note = "personal", Categories = ["Family"] };
			Card.SetSingle(ContactCardRules.LegalIdProperty, "id");
			Card.SetPhoto([1, 2, 3], "image/jpeg");
			VCard Full = VCardReader.Parse(ContactCardRules.Export(Card, true, true, true, true)).Single();
			Assert.AreEqual("personal", Full.Note);
			Assert.AreEqual(3, Full.Photo?.Data?.Length);
			VCard Public = VCardReader.Parse(ContactCardRules.Export(Card, false, false, false, false)).Single();
			Assert.IsNull(Public.Note);
			Assert.IsNull(Public.Photo);
			Assert.IsEmpty(Public.Categories);
			Assert.IsNull(Public.GetValue(ContactCardRules.LegalIdProperty));
		}

		/// <summary>Duplicate imports retain additional details just once.</summary>
		[TestMethod]
		public void Test_06_Duplicate_CombinesDetails()
		{
			VCard A = new() { Note = "First" };
			A.AddImpp("xmpp:anna@example.org");
			A.AddTelephone("+46 70 123 45 67");
			VCard B = new() { Note = "Second" };
			B.AddImpp("xmpp:Anna@example.org");
			B.AddTelephone("+46701234567");
			B.AddEmail("a@example.org");
			Assert.AreEqual(ContactCardRules.ImportKey(A), ContactCardRules.ImportKey(B));
			Assert.AreEqual(ContactFields.Notes | ContactFields.Email, ContactCardRules.Merge(A, B));
			Assert.AreEqual(ContactFields.None, ContactCardRules.Merge(A, B));
			Assert.AreEqual("First\n\nSecond", A.Note);
			Assert.IsTrue(ContactCardRules.Conflicts("a@example.org", "b@example.org"));
		}

		/// <summary>Upgrading an ID-backed contact retains the alias, identity reference and address.</summary>
		[TestMethod]
		public void Test_07_Upgrade_PreservesLegacyAlias()
		{
			VCard Card = new() { FormattedName = "Anna Andersson" };
			ContactCardRules.ApplyLegacyFields(Card, "anna@example.org", "id", "Grandma", "anna@example.org");
			VCard Copy = VCardReader.Parse(VCardWriter.Write(Card)).Single();
			Assert.AreEqual("Grandma", Copy.FormattedName);
			Assert.AreEqual("id", Copy.GetValue(ContactCardRules.LegalIdProperty));
			Assert.AreEqual("anna@example.org", ContactCardRules.ChatAddressOf(Copy));
		}

		/// <summary>An address used as a fallback must not overwrite an identity name.</summary>
		[TestMethod]
		public void Test_08_Upgrade_PreservesKnownName()
		{
			VCard Card = new() { FormattedName = "Anna Andersson" };
			ContactCardRules.ApplyLegacyFields(Card, "anna@example.org", null, "anna@example.org", "anna@example.org");
			Assert.AreEqual("Anna Andersson", Card.FormattedName);
		}

		/// <summary>Missing or invalid addresses still produce a usable local card.</summary>
		[TestMethod]
		public void Test_09_Upgrade_NoChatAddress()
		{
			VCard Card = new();
			ContactCardRules.ApplyLegacyFields(Card, null, null, "Old friend", "");
			Assert.AreEqual("Old friend", Card.DisplayName);
			Assert.IsNull(ContactCardRules.ChatAddressOf(Card));
			VCard Other = new();
			ContactCardRules.ApplyLegacyFields(Other, null, null, null, "old-address");
			Assert.AreEqual("old-address", Other.DisplayName);
		}
	}
}
