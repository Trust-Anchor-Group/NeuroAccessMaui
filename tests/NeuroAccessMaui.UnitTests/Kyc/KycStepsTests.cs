using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks that the form counts the steps of an application the same way on every page.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycStepsTests
{
	/// <summary>Counts the scan, each shown page of the form, choosing what the ID shows, and checking and sending.</summary>
	[TestMethod]
	public void Test_01_Total_ScanPagesAndSend()
	{
		Assert.AreEqual(6, KycSteps.Total(4, true, false));
		Assert.AreEqual(5, KycSteps.Total(4, false, false));
		Assert.AreEqual(0, KycSteps.Total(0, true, false));
	}

	/// <summary>Adds one step for choosing what the ID shows, and none when the form shows no page.</summary>
	[TestMethod]
	public void Test_01a_Total_KeepStepAddsOne()
	{
		Assert.AreEqual(7, KycSteps.Total(4, true, true));
		Assert.AreEqual(6, KycSteps.Total(4, false, true));
		Assert.AreEqual(0, KycSteps.Total(0, true, true));
	}

	/// <summary>Numbers the form's pages after the scan, so the first page of the form is step 2 when the scan comes first,
	/// and the summary is the last step, after choosing what the ID shows.</summary>
	[TestMethod]
	public void Test_02_Number_FormFollowsTheScan()
	{
		Assert.AreEqual(2, KycSteps.Number(1, true));
		Assert.AreEqual(1, KycSteps.Number(1, false));
		Assert.AreEqual(KycSteps.Total(4, true, false), KycSteps.Number(5, true));
		Assert.AreEqual(KycSteps.Total(4, true, true), KycSteps.Number(6, true));
		Assert.AreEqual(0, KycSteps.Number(0, true));
	}
}
