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

	/// <summary>After an unfinished sign-up made an account with nothing approved, a code that only chooses a provider offers to start over with it.</summary>
	[TestMethod]
	public void Test_03_Account_ProviderCode_OffersStartOver()
	{
		Assert.AreEqual(InvitationUse.StartOver, InvitationRules.Decide(false, true, false));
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

	/// <summary>A provider code read from its XML offers to start over after a sign-up made an account, and an old-phone
	/// code read from its XML replaces the account.</summary>
	[TestMethod]
	public void Test_06_ReadInvitations_FollowTheRule()
	{
		InvitationContents? Provider = InvitationReader.Read(Root("<ApiKey domain='provider.example' key='k' secret='s'/>"));
		InvitationContents? OldPhone = InvitationReader.Read(Root(
			"<Transfer><LegalId/><Account domain='provider.example' userName='anna' password='p' passwordMethod='m'/><Pin/></Transfer>"));

		Assert.IsNotNull(Provider);
		Assert.IsNotNull(OldPhone);
		Assert.AreEqual(InvitationUse.StartOver, InvitationRules.Decide(Provider.IsTransfer, true, false));
		Assert.AreEqual(InvitationUse.ReplaceAccount, InvitationRules.Decide(OldPhone.IsTransfer, true, false));
	}

	/// <summary>An ID approved while the sheet is open turns the decision, made again once the user agrees, into a refusal,
	/// for a move and for starting over alike.</summary>
	[TestMethod]
	public void Test_07_ApprovedWhileSheetOpen_DecidedAgain_Refused()
	{
		InvitationUse BeforeMove = InvitationRules.Decide(true, true, false);
		InvitationUse BeforeStartOver = InvitationRules.Decide(false, true, false);

		InvitationUse AfterMove = InvitationRules.Decide(true, true, true);
		InvitationUse AfterStartOver = InvitationRules.Decide(false, true, true);

		Assert.AreEqual(InvitationUse.ReplaceAccount, BeforeMove);
		Assert.AreEqual(InvitationUse.StartOver, BeforeStartOver);
		Assert.AreEqual(InvitationUse.Refuse, AfterMove);
		Assert.AreEqual(InvitationUse.Refuse, AfterStartOver);
	}

	/// <summary>Forgets the number once an account was moved here, since a number on file was confirmed for the sign-up the
	/// move set aside, also when the old account could not be cleaned up.</summary>
	[TestMethod]
	public void Test_08_MoveDone_ForgetsPhone()
	{
		Assert.IsTrue(InvitationRules.ForgetsPhoneAfterMove(AccountMoveOutcome.Moved));
		Assert.IsTrue(InvitationRules.ForgetsPhoneAfterMove(AccountMoveOutcome.MovedCleanupFailed));
	}

	/// <summary>Keeps the number when no account was moved, since then everything on this phone stays as it was.</summary>
	[TestMethod]
	public void Test_09_MoveNotDone_KeepsPhone()
	{
		Assert.IsFalse(InvitationRules.ForgetsPhoneAfterMove(AccountMoveOutcome.ApprovedIdKept));
		Assert.IsFalse(InvitationRules.ForgetsPhoneAfterMove(AccountMoveOutcome.NotReached));
		Assert.IsFalse(InvitationRules.ForgetsPhoneAfterMove(AccountMoveOutcome.Refused));
		Assert.IsFalse(InvitationRules.ForgetsPhoneAfterMove(AccountMoveOutcome.TimedOut));
		Assert.IsFalse(InvitationRules.ForgetsPhoneAfterMove(AccountMoveOutcome.Failed));
	}

	private static XmlElement Root(string Xml)
	{
		XmlDocument Doc = new();
		Doc.LoadXml(Xml);
		return Doc.DocumentElement!;
	}
}
