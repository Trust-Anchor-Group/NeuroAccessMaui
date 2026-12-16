using NeuroAccessMaui.UITests.Models;
using NeuroAccessMaui.UITests.Workflows;

namespace NeuroAccessMaui.UITests.Tests.Kyc;

/// <summary>Checks that the approved Personal ID appears after an administrator approves the application.</summary>
[TestClass, TestCategory("Kyc"), TestCategory("KycApproval")]
public sealed class PersonalIdApprovalFlowTests : BaseUiTest
{
	/// <summary>Checks that the approved Personal ID appears after an administrator approves the application.</summary>
	[TestMethod]
	public void Test_01_SubmitAndWaitForManualApproval()
	{
		TestSettings Settings = new TestSettings(this.TestContext);
		bool NewApplication = Settings.Flag("KYC_NEW_APPLICATION", true);
		PersonalIdentityData Identity = PersonalIdWorkflow.Validate(Settings, NewApplication, ManualApproval: true);
		PersonalIdWorkflow Workflow = new PersonalIdWorkflow(this.Open(), this.TestContext);
		Workflow.Submit(Identity, NewApplication);
		Workflow.WaitForApproval("Application submitted. Approve it in admin.");
	}
}
