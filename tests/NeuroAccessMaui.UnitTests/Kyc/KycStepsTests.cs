using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks that the scan page and the form count the steps of an application the same way.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycStepsTests
{
	/// <summary>Counts the scan, each shown page of the form, and checking and sending.</summary>
	[TestMethod]
	public void Test_01_Total_ScanPagesAndSend()
	{
		Assert.AreEqual(6, KycSteps.Total(4, true));
		Assert.AreEqual(5, KycSteps.Total(4, false));
		Assert.AreEqual(0, KycSteps.Total(0, true));
	}

	/// <summary>Numbers the form's pages after the scan, so the first page of the form is step 2 when the scan comes first.</summary>
	[TestMethod]
	public void Test_02_Number_FormFollowsTheScan()
	{
		Assert.AreEqual(2, KycSteps.Number(1, true));
		Assert.AreEqual(1, KycSteps.Number(1, false));
		Assert.AreEqual(KycSteps.Total(4, true), KycSteps.Number(5, true));
		Assert.AreEqual(0, KycSteps.Number(0, true));
	}

	/// <summary>Makes the scan the first step, and reading the chip right before sending part of the last step.</summary>
	[TestMethod]
	public void Test_03_ScanStepNumber_FirstOrLast()
	{
		Assert.AreEqual(1, KycSteps.ScanStepNumber(4, false));
		Assert.AreEqual(6, KycSteps.ScanStepNumber(4, true));
		Assert.AreEqual(0, KycSteps.ScanStepNumber(0, false));
	}
}
