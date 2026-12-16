using System.Xml;
using System.Xml.Linq;
using NeuroAccessMaui.Services.Profiles;

namespace NeuroAccessMaui.UnitTests.Contacts
{
	/// <summary>Verifies private storage responses and the portable and private parts of a backup.</summary>
	[TestClass, TestCategory("Unit")]
	public sealed class ContactBackupTests
	{
		private const string owner = "owner@example.org";
		private const string card = "BEGIN:VCARD\r\nVERSION:4.0\r\nUID:one\r\nFN:Åsa & Co\r\nEND:VCARD\r\n";

		/// <summary>Reads the original file under the query element of the complete IQ.</summary>
		[TestMethod]
		public void Test_01_Legacy_ReadsNestedQuery()
		{
			XElement Element = new(XName.Get("contacts", ContactBackupInfo.Legacy),
				new XAttribute("count", 1), new XAttribute("updated", DateTime.UtcNow), card);
			ContactBackupInfo Info = ContactBackupInfo.Read(Response(Element), owner, ContactBackupInfo.Legacy);
			Assert.IsTrue(Info.Exists);
			Assert.AreEqual(1, Info.Count);
			Assert.AreEqual(card.ReplaceLineEndings("\n"), Info.Text);
			Assert.IsEmpty(Info.Blocked);
		}

		/// <summary>Private flags remain linked to the right card even when XML normalizes CRLF.</summary>
		[TestMethod]
		public void Test_02_Current_PreservesPrivacy()
		{
			XElement Element = ContactBackupInfo.Create(owner, card + card.Replace("one", "two"), "34", DateTime.UtcNow);
			ContactBackupInfo Info = ContactBackupInfo.Read(Response(Element), owner, ContactBackupInfo.Current);
			Assert.AreEqual("one", Info.Blocked.Single());
			Assert.AreEqual("one", Info.Stopped.Single());
			Assert.AreEqual("two", Info.Automatic.Single());
			Assert.IsFalse(string.IsNullOrEmpty(Info.Revision));
		}

		/// <summary>A different owner or changed content must never authorize a replacement.</summary>
		[TestMethod]
		public void Test_03_Current_RejectsWrongOwnerAndDamage()
		{
			XElement Element = ContactBackupInfo.Create(owner, card, "1", DateTime.UtcNow);
			Assert.ThrowsExactly<InvalidDataException>(() => ContactBackupInfo.Read(Response(Element), "other@example.org", ContactBackupInfo.Current));
			Element.Value = card.Replace("Åsa", "Anna");
			Assert.ThrowsExactly<InvalidDataException>(() => ContactBackupInfo.Read(Response(Element), owner, ContactBackupInfo.Current));
		}

		/// <summary>An unexpected envelope or missing card is different from a missing backup.</summary>
		[TestMethod]
		public void Test_04_Incomplete_Throws()
		{
			Assert.ThrowsExactly<InvalidDataException>(() => ContactBackupInfo.Read(null, owner, ContactBackupInfo.Legacy));
			XElement Element = new(XName.Get("contacts", ContactBackupInfo.Legacy),
				new XAttribute("count", 2), new XAttribute("updated", DateTime.UtcNow), card);
			Assert.ThrowsExactly<InvalidDataException>(() => ContactBackupInfo.Read(Response(Element), owner, ContactBackupInfo.Legacy));
		}

		/// <summary>Recovery preserves the original revision, date and sharing restrictions.</summary>
		[TestMethod]
		public void Test_05_Previous_PreservesSnapshot()
		{
			XElement Element = ContactBackupInfo.Create(owner, card, "3", DateTime.UtcNow);
			ContactBackupInfo Current = ContactBackupInfo.Read(Response(Element), owner, ContactBackupInfo.Current);
			Assert.IsNotNull(Current.PreviousCopy);
			ContactBackupInfo Previous = ContactBackupInfo.Read(Response(Current.PreviousCopy), owner, ContactBackupInfo.Previous);
			Assert.IsTrue(Previous.IsPrevious);
			Assert.AreEqual(Current.Revision, Previous.Revision);
			Assert.AreEqual(Current.Updated, Previous.Updated);
			Assert.AreEqual("one", Previous.Blocked.Single());
			Assert.AreEqual("one", Previous.Stopped.Single());
		}

		/// <summary>Two different privacy settings must never be applied to a single card identifier.</summary>
		[TestMethod]
		public void Test_06_DuplicateUid_Throws()
		{
			XElement Element = ContactBackupInfo.Create(owner, card + card, "01", DateTime.UtcNow);
			Assert.ThrowsExactly<InvalidDataException>(() => ContactBackupInfo.Read(Response(Element), owner, ContactBackupInfo.Current));
		}

		private static XmlElement? Response(XElement Element)
		{
			XmlDocument Doc = new();
			Doc.LoadXml(new XElement("iq", new XElement(XName.Get("query", ContactBackupInfo.Storage), Element)).ToString(SaveOptions.DisableFormatting));
			return Doc.DocumentElement;
		}
	}
}
