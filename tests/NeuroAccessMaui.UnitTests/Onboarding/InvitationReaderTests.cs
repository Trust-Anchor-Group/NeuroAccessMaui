using System.Xml;
using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding;

/// <summary>Checks what an invitation sets up, read before the user agrees and before anything is applied.</summary>
[TestClass, TestCategory("Unit")]
public sealed class InvitationReaderTests
{
	/// <summary>Reads a provider invitation with its key and secret.</summary>
	[TestMethod]
	public void Test_01_ApiKey_ChoosesProvider()
	{
		InvitationContents? Contents = InvitationReader.Read(Root("<ApiKey domain='lab.example' key='k' secret='s'/>"));

		Assert.IsNotNull(Contents);
		Assert.AreEqual("lab.example", Contents.Domain);
		Assert.AreEqual("k", Contents.ApiKey);
		Assert.AreEqual("s", Contents.ApiSecret);
		Assert.IsFalse(Contents.IsTransfer);
	}

	/// <summary>Treats a provider invitation without a domain as invalid, instead of asking for one.</summary>
	[TestMethod]
	public void Test_02_ApiKey_WithoutDomain_Invalid()
	{
		Assert.IsNull(InvitationReader.Read(Root("<ApiKey key='k' secret='s'/>")));
		Assert.IsNull(InvitationReader.Read(Root("<ApiKey domain=' ' key='k' secret='s'/>")));
	}

	/// <summary>Reads a move from an old phone with its account and ID, and no key.</summary>
	[TestMethod]
	public void Test_03_Transfer_AccountAndId()
	{
		InvitationContents? Contents = InvitationReader.Read(Root(
			"<Transfer><LegalId/><Account domain='id.example' userName='elin' password='p' passwordMethod='m'/><Pin/></Transfer>"));

		Assert.IsNotNull(Contents);
		Assert.IsTrue(Contents.IsTransfer);
		Assert.AreEqual("id.example", Contents.Domain);
		Assert.AreEqual("elin", Contents.AccountName);
		Assert.AreEqual("p", Contents.Password);
		Assert.AreEqual("m", Contents.PasswordMethod);
		Assert.AreEqual(string.Empty, Contents.ApiKey);
		Assert.IsNotNull(Contents.LegalIdentity);
	}

	/// <summary>Treats an account without a domain or a username as invalid.</summary>
	[TestMethod]
	public void Test_04_Account_Incomplete_Invalid()
	{
		Assert.IsNull(InvitationReader.Read(Root("<Transfer><Account userName='elin' password='p' passwordMethod='m'/></Transfer>")));
		Assert.IsNull(InvitationReader.Read(Root("<Transfer><Account domain='id.example' password='p' passwordMethod='m'/></Transfer>")));
	}

	/// <summary>Treats an invitation that chooses no provider as invalid.</summary>
	[TestMethod]
	public void Test_05_NoProvider_Invalid()
	{
		Assert.IsNull(InvitationReader.Read(Root("<Transfer><LegalId/></Transfer>")));
		Assert.IsNull(InvitationReader.Read(null));
	}

	/// <summary>Lets the last element that names a provider win, as the app always did.</summary>
	[TestMethod]
	public void Test_06_LastProviderWins()
	{
		InvitationContents? Contents = InvitationReader.Read(Root(
			"<Transfer><ApiKey domain='first.example' key='k' secret='s'/><Account domain='second.example' userName='elin' password='p' passwordMethod='m'/></Transfer>"));

		Assert.IsNotNull(Contents);
		Assert.AreEqual("second.example", Contents.Domain);
		Assert.AreEqual(string.Empty, Contents.ApiKey);
	}

	private static XmlElement Root(string Xml)
	{
		XmlDocument Document = new();
		Document.LoadXml(Xml);
		return Document.DocumentElement!;
	}
}
