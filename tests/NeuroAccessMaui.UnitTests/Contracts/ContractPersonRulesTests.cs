using NeuroAccessMaui.UI.Pages.Contracts;

namespace NeuroAccessMaui.UnitTests.Contracts;

/// <summary>
/// Checks what the sheet about a person in a contract offers: the ID or a request to see it, the signature or sending the
/// contract again, a message and copying the legal ID, in that order, and nothing for the user's own row.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class ContractPersonRulesTests
{
	/// <summary>A signer whose ID the user can see gets the ID, the signature, a message and copying.</summary>
	[TestMethod]
	public void Test_01_ActionsFor_SignedWithId_IdSignatureMessageCopy()
	{
		ContractPersonFacts Facts = Person(HasIdentity: true, CanViewSignature: true, HasChatAddress: true);

		CollectionAssert.AreEqual(new[]
		{
			ContractPersonAction.ViewId,
			ContractPersonAction.SignatureDetails,
			ContractPersonAction.Message,
			ContractPersonAction.CopyLegalId
		}, ContractPersonRules.ActionsFor(Facts).ToArray());
	}

	/// <summary>Someone who hasn't shared their ID gets the request instead of the ID.</summary>
	[TestMethod]
	public void Test_02_ActionsFor_NoIdShared_AskForId()
	{
		ContractPersonFacts Facts = Person(CanRequestIdentity: true, HasChatAddress: true);

		CollectionAssert.AreEqual(new[]
		{
			ContractPersonAction.AskForId,
			ContractPersonAction.Message,
			ContractPersonAction.CopyLegalId
		}, ContractPersonRules.ActionsFor(Facts).ToArray());
	}

	/// <summary>A request already sent isn't offered again; the sheet says it was sent.</summary>
	[TestMethod]
	public void Test_03_ActionsFor_RequestPending_NoAskAgain()
	{
		ContractPersonFacts Facts = Person(IsIdentityRequested: true, CanRequestIdentity: true);

		CollectionAssert.DoesNotContain(ContractPersonRules.ActionsFor(Facts).ToArray(), ContractPersonAction.AskForId);
	}

	/// <summary>Someone who hasn't signed can be sent the contract again, only by the user who manages the parts.</summary>
	[TestMethod]
	public void Test_04_ActionsFor_NotSigned_SendAgainOnlyWhenManaging()
	{
		ContractPersonFacts Managing = Person(HasIdentity: true, CanSendProposal: true, CanManageParts: true);
		ContractPersonFacts NotManaging = Person(HasIdentity: true, CanSendProposal: true, CanManageParts: false);

		CollectionAssert.AreEqual(new[]
		{
			ContractPersonAction.ViewId,
			ContractPersonAction.SendAgain,
			ContractPersonAction.CopyLegalId
		}, ContractPersonRules.ActionsFor(Managing).ToArray());
		CollectionAssert.DoesNotContain(ContractPersonRules.ActionsFor(NotManaging).ToArray(), ContractPersonAction.SendAgain);
	}

	/// <summary>A signer is never offered to be sent the contract again, even when the user manages the parts.</summary>
	[TestMethod]
	public void Test_05_ActionsFor_Signed_NoSendAgain()
	{
		ContractPersonFacts Facts = Person(HasIdentity: true, CanViewSignature: true, CanSendProposal: true, CanManageParts: true);

		CollectionAssert.DoesNotContain(ContractPersonRules.ActionsFor(Facts).ToArray(), ContractPersonAction.SendAgain);
	}

	/// <summary>Without a known chat address there's no Message.</summary>
	[TestMethod]
	public void Test_06_ActionsFor_NoChatAddress_NoMessage()
	{
		ContractPersonFacts Facts = Person(HasIdentity: true, HasChatAddress: false);

		CollectionAssert.DoesNotContain(ContractPersonRules.ActionsFor(Facts).ToArray(), ContractPersonAction.Message);
	}

	/// <summary>The user's own row opens Your ID, not a sheet, so it has no actions.</summary>
	[TestMethod]
	public void Test_07_OwnRow_OpensYourIdNotSheet()
	{
		ContractPersonFacts Facts = Person(IsMe: true, HasIdentity: true, CanViewSignature: true, HasChatAddress: true);

		Assert.IsFalse(ContractPersonRules.OpensSheet(Facts));
		Assert.AreEqual(0, ContractPersonRules.ActionsFor(Facts).Count);
		Assert.IsTrue(ContractPersonRules.OpensSheet(Person()));
	}

	/// <summary>Builds the facts about a person, with a known legal ID and everything else off unless given.</summary>
	private static ContractPersonFacts Person(bool IsMe = false, bool HasIdentity = false, bool IsIdentityRequested = false,
		bool CanRequestIdentity = false, bool CanViewSignature = false, bool CanSendProposal = false, bool CanManageParts = false,
		bool HasChatAddress = false)
	{
		return new ContractPersonFacts(IsMe, HasIdentity, IsIdentityRequested, CanRequestIdentity, CanViewSignature, CanSendProposal,
			CanManageParts, HasChatAddress, HasLegalId: true);
	}
}
