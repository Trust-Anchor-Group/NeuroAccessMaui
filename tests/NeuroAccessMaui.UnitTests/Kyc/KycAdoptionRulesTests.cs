using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks what happens with an application that already waits for review on the server when the user sends a new one.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycAdoptionRulesTests
{
	/// <summary>Attaches only an unclaimed application that the current keys can sign.</summary>
	/// <param name="HasOwner">If an application on the phone follows the waiting one, by its identifier or by its link to a preview.</param>
	/// <param name="HasPreviewLink">If the waiting application links to a preview, which makes it a final application.</param>
	/// <param name="CanSignWithCurrentKeys">If the phone's keys can sign for the waiting application.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(true, false, true, KycAdoptionDecision.ShowOwner)]
	[DataRow(true, true, true, KycAdoptionDecision.ShowOwner)]
	[DataRow(false, true, true, KycAdoptionDecision.SendNormally)]
	[DataRow(false, false, false, KycAdoptionDecision.SendNormally)]
	[DataRow(true, false, false, KycAdoptionDecision.SendNormally)]
	[DataRow(false, false, true, KycAdoptionDecision.AttachToCurrent)]
	public void Test_01_Decide(bool HasOwner, bool HasPreviewLink, bool CanSignWithCurrentKeys, KycAdoptionDecision Expected)
	{
		Assert.AreEqual(Expected, KycAdoptionRules.Decide(HasOwner, HasPreviewLink, CanSignWithCurrentKeys));
	}
}
