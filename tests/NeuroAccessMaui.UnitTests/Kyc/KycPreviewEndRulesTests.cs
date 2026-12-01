using NeuroAccessMaui.Services.Kyc.Models;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks what it means when the server obsoletes a preview, which it does just before it removes the preview some
/// days after it was made: the application ran out of time, or it goes on, or it keeps the end it had.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycPreviewEndRulesTests
{
	/// <summary>Says an application ran out of time when its preview waited for review, or was approved but its final
	/// application was never sent.</summary>
	[TestMethod]
	public void Test_01_RanOutOfTime_PreviewNotFinished()
	{
		Assert.IsTrue(KycPreviewEndRules.RanOutOfTime(false, KycServerState.Created));
		Assert.IsTrue(KycPreviewEndRules.RanOutOfTime(false, KycServerState.Approved));
		Assert.IsTrue(KycPreviewEndRules.RanOutOfTime(false, null), "A preview whose state the phone never learnt.");
	}

	/// <summary>Says nothing ran out when the final application made from the approved preview was sent, since it goes on
	/// without its preview, whatever the preview's state was.</summary>
	[TestMethod]
	public void Test_02_RanOutOfTime_NotWhenFinalWasSent()
	{
		foreach (KycServerState State in Enum.GetValues<KycServerState>())
			Assert.IsFalse(KycPreviewEndRules.RanOutOfTime(true, State), State.ToString());

		Assert.IsFalse(KycPreviewEndRules.RanOutOfTime(true, null));
	}

	/// <summary>Says nothing ran out when the preview had already ended, such as a preview turned down with things to
	/// change, which keeps that end.</summary>
	[TestMethod]
	public void Test_03_RanOutOfTime_NotWhenAlreadyEnded()
	{
		Assert.IsFalse(KycPreviewEndRules.RanOutOfTime(false, KycServerState.Ended));
	}

	/// <summary>Leaves out only the update that obsoletes a preview that had already ended. A turn-down that arrives after
	/// it still counts, since the server always obsoletes a preview last.</summary>
	[TestMethod]
	public void Test_04_KeepsEndedPreview_OnlyObsoletedAfterEnd()
	{
		Assert.IsTrue(KycPreviewEndRules.KeepsEndedPreview(true, true));

		Assert.IsFalse(KycPreviewEndRules.KeepsEndedPreview(false, true), "A preview that waited ran out of time.");
		Assert.IsFalse(KycPreviewEndRules.KeepsEndedPreview(true, false), "A late turn-down still counts.");
		Assert.IsFalse(KycPreviewEndRules.KeepsEndedPreview(false, false));
	}
}
