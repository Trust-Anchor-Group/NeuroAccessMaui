using System.Xml;
using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding;

/// <summary>Checks which invitations the welcome step uses, also after an unfinished sign-up made an account.</summary>
[TestClass, TestCategory("Unit")]
public sealed class InvitationRulesTests
{
	/// <summary>Without an account, a code that chooses a provider is used.</summary>
	[TestMethod]
	public void Test_01_NoAccount_ProviderCode_Applied()
	{
		Assert.AreEqual(InvitationUse.Apply, InvitationRules.Decide(false, false, false));
	}

	/// <summary>Without an account, a code from an old phone is used.</summary>
	[TestMethod]
	public void Test_02_NoAccount_OldPhoneCode_Applied()
	{
		Assert.AreEqual(InvitationUse.Apply, InvitationRules.Decide(true, false, false));
	}

	/// <summary>After an unfinished sign-up made an account, a code that only chooses a provider is refused.</summary>
	[TestMethod]
	public void Test_03_Account_ProviderCode_Refused()
	{
		Assert.AreEqual(InvitationUse.Refuse, InvitationRules.Decide(false, true, false));
	}

	/// <summary>After an unfinished sign-up made an account, a code from an old phone is used, and its account replaces the one on this phone.</summary>
	[TestMethod]
	public void Test_04_Account_OldPhoneCode_ReplacesAccount()
	{
		Assert.AreEqual(InvitationUse.ReplaceAccount, InvitationRules.Decide(true, true, false));
	}

	/// <summary>With an approved ID, no code is used here.</summary>
	[TestMethod]
	public void Test_05_ApprovedId_AnyCode_Refused()
	{
		Assert.AreEqual(InvitationUse.Refuse, InvitationRules.Decide(false, true, true));
		Assert.AreEqual(InvitationUse.Refuse, InvitationRules.Decide(true, true, true));
	}

	/// <summary>A provider code read from its XML is refused after a sign-up made an account, and an old-phone code read
	/// from its XML replaces the account.</summary>
	[TestMethod]
	public void Test_06_ReadInvitations_FollowTheRule()
	{
		InvitationContents? Provider = InvitationReader.Read(Root("<ApiKey domain='provider.example' key='k' secret='s'/>"));
		InvitationContents? OldPhone = InvitationReader.Read(Root(
			"<Transfer><LegalId/><Account domain='provider.example' userName='anna' password='p' passwordMethod='m'/><Pin/></Transfer>"));

		Assert.IsNotNull(Provider);
		Assert.IsNotNull(OldPhone);
		Assert.AreEqual(InvitationUse.Refuse, InvitationRules.Decide(Provider.IsTransfer, true, false));
		Assert.AreEqual(InvitationUse.ReplaceAccount, InvitationRules.Decide(OldPhone.IsTransfer, true, false));
	}

	private static XmlElement Root(string Xml)
	{
		XmlDocument Doc = new();
		Doc.LoadXml(Xml);
		return Doc.DocumentElement!;
	}
}
