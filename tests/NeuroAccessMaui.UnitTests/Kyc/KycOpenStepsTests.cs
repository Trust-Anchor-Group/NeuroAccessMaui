using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks that opening an application stops waiting for a step that takes too long, and says which step it was.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycOpenStepsTests
{
	/// <summary>A step that ends in time gives its result, and is the step named.</summary>
	[TestMethod]
	public async Task Test_01_RunAsync_StepEndsInTime_GivesItsResult()
	{
		KycOpenSteps Steps = new(TimeSpan.FromSeconds(5));

		int Result = await Steps.RunAsync("FindPageToShow", () => Task.FromResult(3));

		Assert.AreEqual(3, Result);
		Assert.AreEqual("FindPageToShow", Steps.Current);
	}

	/// <summary>A step that never ends stops the waiting with a timeout, and stays the step named, so the log can say it.</summary>
	[TestMethod]
	public async Task Test_02_RunAsync_StepNeverEnds_TimesOutAndNamesIt()
	{
		KycOpenSteps Steps = new(TimeSpan.FromMilliseconds(50));
		TaskCompletionSource NeverEnds = new();

		await Steps.RunAsync("LoadForm", () => Task.CompletedTask);
		await Assert.ThrowsExactlyAsync<TimeoutException>(() => Steps.RunAsync("ForgetScan", () => NeverEnds.Task));

		Assert.AreEqual("ForgetScan", Steps.Current);
	}

	/// <summary>A step that fails passes its error on, and stays the step named.</summary>
	[TestMethod]
	public async Task Test_03_RunAsync_StepFails_PassesErrorOnAndNamesIt()
	{
		KycOpenSteps Steps = new(TimeSpan.FromSeconds(5));

		await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
			Steps.RunAsync<int>("BuildSummary", () => Task.FromException<int>(new InvalidOperationException())));

		Assert.AreEqual("BuildSummary", Steps.Current);
	}

	/// <summary>A step that runs at once is named from its start, so a failure in it names it, and no step is named before the first.</summary>
	[TestMethod]
	public void Test_04_Begin_NamesStepThatRunsAtOnce()
	{
		KycOpenSteps Steps = new(TimeSpan.FromSeconds(5));
		Assert.AreEqual(string.Empty, Steps.Current);

		Steps.Begin("FillFromId");

		Assert.AreEqual("FillFromId", Steps.Current);
	}
}
