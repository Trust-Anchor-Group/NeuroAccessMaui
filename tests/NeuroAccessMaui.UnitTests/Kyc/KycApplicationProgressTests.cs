using System.Globalization;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks the progress rule of a sent application for a Personal ID: its step on the step bar, its tint, and the words for each phase.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycApplicationProgressTests
{
	/// <summary>Counts only the phases of a sent application that is not finished as running, so the step bar shows only for them.</summary>
	[TestMethod]
	public void Test_01_IsRunning_OnlyRunningPhases()
	{
		foreach (KycApplicationPhase Phase in Enum.GetValues<KycApplicationPhase>())
			Assert.AreEqual(Phase != KycApplicationPhase.None, KycApplicationProgress.IsRunning(Phase), Phase.ToString());
	}

	/// <summary>Puts each phase on its step, in its tint: checking on the automatic check in blue, review and needs changes on the third step in orange and red, and finishing on the last step in teal.</summary>
	[TestMethod]
	public void Test_03_StepAndTint_ByPhase()
	{
		Assert.AreEqual(KycApplicationProgress.AutomaticCheckStep, KycApplicationProgress.StepOf(KycApplicationPhase.Checking));
		Assert.AreEqual(KycApplicationProgress.InReviewStep, KycApplicationProgress.StepOf(KycApplicationPhase.InReview));
		Assert.AreEqual(KycApplicationProgress.InReviewStep, KycApplicationProgress.StepOf(KycApplicationPhase.NeedsChanges));
		Assert.AreEqual(KycApplicationProgress.ReadyStep, KycApplicationProgress.StepOf(KycApplicationPhase.Finishing));
		Assert.AreEqual(0, KycApplicationProgress.StepOf(KycApplicationPhase.None));

		Assert.AreEqual(Tint.Blue, KycApplicationProgress.TintOf(KycApplicationPhase.Checking));
		Assert.AreEqual(Tint.Orange, KycApplicationProgress.TintOf(KycApplicationPhase.InReview));
		Assert.AreEqual(Tint.Red, KycApplicationProgress.TintOf(KycApplicationPhase.NeedsChanges));
		Assert.AreEqual(Tint.Teal, KycApplicationProgress.TintOf(KycApplicationPhase.Finishing));
		Assert.AreEqual(Tint.Grey, KycApplicationProgress.TintOf(KycApplicationPhase.None));
	}

	/// <summary>Says the step for screen readers as "Step n of 4" with its name, and says that an application needs changes on the third step.</summary>
	[TestMethod]
	public void Test_04_SpokenStep_StepOfCountWithName()
	{
		Assert.AreEqual("ContractStepOf(2|4|KycProgressAutomaticCheck)", KycApplicationProgress.SpokenStep(KycApplicationPhase.Checking, Localize));
		Assert.AreEqual("ContractStepOf(3|4|IdCardChipWaitingConfirmation)", KycApplicationProgress.SpokenStep(KycApplicationPhase.InReview, Localize));
		Assert.AreEqual("ContractStepOf(3|4|IdCardChipNeedsChanges)", KycApplicationProgress.SpokenStep(KycApplicationPhase.NeedsChanges, Localize));
		Assert.AreEqual("ContractStepOf(4|4|KycProgressReady)", KycApplicationProgress.SpokenStep(KycApplicationPhase.Finishing, Localize));
		Assert.AreEqual(string.Empty, KycApplicationProgress.SpokenStep(KycApplicationPhase.None, Localize));
	}

	/// <summary>Names the four steps, and refuses a step that is not one of them.</summary>
	[TestMethod]
	public void Test_05_StepNames_FourSteps()
	{
		Assert.AreEqual("KycTimelineSent", KycApplicationProgress.StepNameKey(KycApplicationProgress.SentStep));
		Assert.AreEqual("KycProgressAutomaticCheck", KycApplicationProgress.StepNameKey(KycApplicationProgress.AutomaticCheckStep));
		Assert.AreEqual("IdCardChipWaitingConfirmation", KycApplicationProgress.StepNameKey(KycApplicationProgress.InReviewStep));
		Assert.AreEqual("KycProgressReady", KycApplicationProgress.StepNameKey(KycApplicationProgress.ReadyStep));

		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => KycApplicationProgress.StepNameKey(0));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => KycApplicationProgress.StepNameKey(5));
	}

	/// <summary>Checks that the resource formats accept the arguments supplied by the app.</summary>
	[TestMethod]
	public void Test_07_ResourceArgumentCounts()
	{
		Dictionary<string, int> Keys = new(StringComparer.Ordinal)
		{
			[KycApplicationProgress.SpokenStepKey] = 3
		};

		for (int Step = KycApplicationProgress.SentStep; Step <= KycApplicationProgress.ReadyStep; Step++)
			Keys[KycApplicationProgress.StepNameKey(Step)] = 0;

		foreach (KycApplicationPhase Phase in Enum.GetValues<KycApplicationPhase>())
		{
			string? StepName = KycApplicationProgress.SpokenStepNameKey(Phase);
			if (StepName is not null)
				Keys[StepName] = 0;
		}

		AppTranslations English = new("en");
		foreach ((string Key, int Arguments) in Keys)
			Assert.AreEqual(Arguments, System.Text.CompositeFormat.Parse(English[Key]).MinimumArgumentCount, Key);
	}

	private static string Localize(string Key, object[] Arguments)
	{
		if (Arguments.Length == 0)
			return Key;

		return Key + "(" + string.Join("|", Arguments.Select(Argument => Convert.ToString(Argument, CultureInfo.InvariantCulture))) + ")";
	}
}
