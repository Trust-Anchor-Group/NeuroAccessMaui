using System.Xml;
using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding;

/// <summary>Checks which invitations the welcome step uses, also after an unfinished sign-up made an account.</summary>
[TestClass, TestCategory("Unit")]
public sealed class InvitationRulesTests
{
	/// <summary>Chooses how to apply the invitation given the existing account and identity.</summary>
	/// <param name="IsTransfer">If the invitation moves an account from an old phone.</param>
	/// <param name="HasAccount">If the profile already has an account.</param>
	/// <param name="HasApprovedIdentity">If the profile holds an approved ID.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(false, false, false, InvitationUse.Apply)]
	[DataRow(true, false, false, InvitationUse.Apply)]
	[DataRow(false, true, false, InvitationUse.StartOver)]
	[DataRow(true, true, false, InvitationUse.ReplaceAccount)]
	[DataRow(false, true, true, InvitationUse.Refuse)]
	[DataRow(true, true, true, InvitationUse.Refuse)]
	public void Test_01_Decide(bool IsTransfer, bool HasAccount, bool HasApprovedIdentity, InvitationUse Expected)
	{
		Assert.AreEqual(Expected, InvitationRules.Decide(IsTransfer, HasAccount, HasApprovedIdentity));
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
