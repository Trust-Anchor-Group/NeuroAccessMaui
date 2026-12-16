using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding;

/// <summary>Checks the bar of steps in the sign-up header: which steps it counts, and where the user is.</summary>
[TestClass, TestCategory("Unit")]
public sealed class SignUpProgressTests
{
	private static readonly IReadOnlyList<OnboardingStep> fullSetup = OnboardingRules.BaseSequence(OnboardingScenario.FullSetup);

	/// <summary>Shows the phone as step 1 of 4: phone, email, username, and the PIN with the fingerprint.</summary>
	[TestMethod]
	public void Test_01_Phone_Step1Of4()
	{
		Assert.AreEqual(new SignUpPosition(1, 4), SignUpProgress.Of(OnboardingStep.ValidatePhone, fullSetup, Step => true));
	}

	/// <summary>Shows the username as step 3 of 4.</summary>
	[TestMethod]
	public void Test_02_Username_Step3Of4()
	{
		Assert.AreEqual(new SignUpPosition(3, 4), SignUpProgress.Of(OnboardingStep.NameEntry, fullSetup, Step => true));
	}

	/// <summary>Counts the PIN and the fingerprint as one step, the last one.</summary>
	[TestMethod]
	public void Test_03_PinAndFingerprint_OneStep()
	{
		Assert.AreEqual(new SignUpPosition(4, 4), SignUpProgress.Of(OnboardingStep.DefinePassword, fullSetup, Step => true));
		Assert.AreEqual(new SignUpPosition(4, 4), SignUpProgress.Of(OnboardingStep.Biometrics, fullSetup, Step => true));
	}

	/// <summary>Leaves out the email after a test phone number, so the username is step 2 of 3.</summary>
	[TestMethod]
	public void Test_04_EmailPassedOver_ThreeSteps()
	{
		SignUpPosition Position = SignUpProgress.Of(OnboardingStep.NameEntry, fullSetup, Step => Step != OnboardingStep.ValidateEmail);

		Assert.AreEqual(new SignUpPosition(2, 3), Position);
	}

	/// <summary>Counts the step shown even when it would be passed over now.</summary>
	[TestMethod]
	public void Test_05_StepShown_AlwaysCounted()
	{
		SignUpPosition Position = SignUpProgress.Of(OnboardingStep.ValidateEmail, fullSetup, Step => Step != OnboardingStep.ValidateEmail);

		Assert.AreEqual(new SignUpPosition(2, 4), Position);
	}

	/// <summary>Shows no bar on the welcome page, while the ID is set up, and on the last page.</summary>
	[TestMethod]
	public void Test_06_NotInBar_NoPosition()
	{
		Assert.IsFalse(SignUpProgress.Of(OnboardingStep.Welcome, fullSetup, Step => true).IsShown);
		Assert.IsFalse(SignUpProgress.Of(OnboardingStep.CreateAccount, fullSetup, Step => true).IsShown);
		Assert.IsFalse(SignUpProgress.Of(OnboardingStep.Finalize, fullSetup, Step => true).IsShown);
	}

	/// <summary>Shows two steps when the ID is confirmed again: the phone and the email.</summary>
	[TestMethod]
	public void Test_07_Reverify_TwoSteps()
	{
		IReadOnlyList<OnboardingStep> Sequence = OnboardingRules.BaseSequence(OnboardingScenario.ReverifyIdentity);

		Assert.AreEqual(new SignUpPosition(2, 2), SignUpProgress.Of(OnboardingStep.ValidateEmail, Sequence, Step => true));
	}

	/// <summary>Shows no bar for a flow of a single step, such as changing the PIN.</summary>
	[TestMethod]
	public void Test_08_SingleStep_NoBar()
	{
		IReadOnlyList<OnboardingStep> Sequence = OnboardingRules.BaseSequence(OnboardingScenario.ChangePin);

		Assert.IsFalse(SignUpProgress.Of(OnboardingStep.DefinePassword, Sequence, Step => true).IsShown);
	}
}
