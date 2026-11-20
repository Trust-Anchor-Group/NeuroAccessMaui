using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks what happens with an application that already waits for review on the server when the user sends a new one.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycAdoptionRulesTests
{
	/// <summary>Shows the status of the application on the phone that follows the waiting one, by its identifier or by its link
	/// to a preview.</summary>
	[TestMethod]
	public void Test_01_Owner_IsShown()
	{
		Assert.AreEqual(KycAdoptionDecision.ShowOwner, KycAdoptionRules.Decide(true, false, true));
		Assert.AreEqual(KycAdoptionDecision.ShowOwner, KycAdoptionRules.Decide(true, true, true));
	}

	/// <summary>Never gives a final application made from a preview to another application: the new one is sent as usual.</summary>
	[TestMethod]
	public void Test_02_PreviewLinkWithoutOwner_SendsNormally()
	{
		Assert.AreEqual(KycAdoptionDecision.SendNormally, KycAdoptionRules.Decide(false, true, true));
	}

	/// <summary>Never takes in an application the phone's keys can't sign for, even one with an owner, since once approved it
	/// would replace the ID in use.</summary>
	[TestMethod]
	public void Test_03_KeysCantSign_SendsNormally()
	{
		Assert.AreEqual(KycAdoptionDecision.SendNormally, KycAdoptionRules.Decide(false, false, false));
		Assert.AreEqual(KycAdoptionDecision.SendNormally, KycAdoptionRules.Decide(true, false, false));
	}

	/// <summary>Lets the open application take over a direct application nothing on the phone follows, that the phone can sign
	/// for.</summary>
	[TestMethod]
	public void Test_04_UnownedDirectApplication_IsAttached()
	{
		Assert.AreEqual(KycAdoptionDecision.AttachToCurrent, KycAdoptionRules.Decide(false, false, true));
	}
}
