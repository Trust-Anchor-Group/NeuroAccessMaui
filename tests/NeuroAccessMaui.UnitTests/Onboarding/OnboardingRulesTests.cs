using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding;

/// <summary>Checks which steps each onboarding scenario has, where it starts, which steps are passed over, and what comes next.</summary>
[TestClass, TestCategory("Unit")]
public sealed class OnboardingRulesTests
{
	/// <summary>Signs up with welcome, phone, email, username, ID, PIN, fingerprint and the last page, in that order.</summary>
	[TestMethod]
	public void Test_01_BaseSequence_FullSetup()
	{
		CollectionAssert.AreEqual(
			new[]
			{
				OnboardingStep.Welcome, OnboardingStep.ValidatePhone, OnboardingStep.ValidateEmail, OnboardingStep.NameEntry,
				OnboardingStep.CreateAccount, OnboardingStep.DefinePassword, OnboardingStep.Biometrics, OnboardingStep.Finalize
			},
			OnboardingRules.BaseSequence(OnboardingScenario.FullSetup).ToArray());
	}

	/// <summary>Changes the PIN with the PIN, the fingerprint and the last page.</summary>
	[TestMethod]
	public void Test_02_BaseSequence_ChangePin()
	{
		CollectionAssert.AreEqual(
			new[] { OnboardingStep.DefinePassword, OnboardingStep.Biometrics, OnboardingStep.Finalize },
			OnboardingRules.BaseSequence(OnboardingScenario.ChangePin).ToArray());
	}

	/// <summary>Confirms the phone and email again, and sets up a new ID, without a new username.</summary>
	[TestMethod]
	public void Test_03_BaseSequence_ReverifyIdentity()
	{
		CollectionAssert.AreEqual(
			new[] { OnboardingStep.ValidatePhone, OnboardingStep.ValidateEmail, OnboardingStep.CreateAccount, OnboardingStep.Finalize },
			OnboardingRules.BaseSequence(OnboardingScenario.ReverifyIdentity).ToArray());
	}

	/// <summary>Starts a new sign-up at the welcome page.</summary>
	[TestMethod]
	public void Test_04_InitialStep_NewProfile_Welcome()
	{
		Assert.AreEqual(OnboardingStep.Welcome, InitialStep(new OnboardingFacts()));
	}

	/// <summary>Resumes a sign-up with an account but no ID at the phone number.</summary>
	[TestMethod]
	public void Test_05_InitialStep_AccountWithoutId_Phone()
	{
		Assert.AreEqual(OnboardingStep.ValidatePhone, InitialStep(new OnboardingFacts { HasAccount = true }));
	}

	/// <summary>Resumes a sign-up with an ID, approved or waiting, at the PIN.</summary>
	[TestMethod]
	public void Test_06_InitialStep_WithId_Pin()
	{
		Assert.AreEqual(OnboardingStep.DefinePassword, InitialStep(new OnboardingFacts { Identity = OnboardingIdentityStatus.Pending }));
		Assert.AreEqual(OnboardingStep.DefinePassword, InitialStep(new OnboardingFacts { Identity = OnboardingIdentityStatus.Approved, HasAccount = true }));
	}

	/// <summary>Starts confirming the ID again at the phone number, and changing the PIN at the PIN.</summary>
	[TestMethod]
	public void Test_07_InitialStep_OtherScenarios()
	{
		Assert.AreEqual(OnboardingStep.ValidatePhone, InitialStep(new OnboardingFacts { Scenario = OnboardingScenario.ReverifyIdentity, Identity = OnboardingIdentityStatus.Approved }));
		Assert.AreEqual(OnboardingStep.DefinePassword, InitialStep(new OnboardingFacts { Scenario = OnboardingScenario.ChangePin }));
	}

	/// <summary>Passes over the phone and email when the profile has an ID, or an account with its ID comes from another phone.</summary>
	[TestMethod]
	public void Test_08_Skip_PhoneAndEmail_WhenIdKept()
	{
		OnboardingFacts WithId = new() { Identity = OnboardingIdentityStatus.Pending };
		OnboardingFacts Moved = new() { HasPendingTransfer = true, TransferIncludesIdentity = true };

		Assert.AreEqual(OnboardingRules.IdentityAlreadyEstablishedReason, SkipReason(OnboardingStep.ValidatePhone, WithId));
		Assert.AreEqual(OnboardingRules.IdentityAlreadyEstablishedReason, SkipReason(OnboardingStep.ValidateEmail, WithId));
		Assert.AreEqual(OnboardingRules.IdentityAlreadyEstablishedReason, SkipReason(OnboardingStep.ValidatePhone, Moved));
	}

	/// <summary>Shows the phone and email when the ID is confirmed again, even with an ID in the profile.</summary>
	[TestMethod]
	public void Test_09_Skip_PhoneAndEmail_ShownWhenReverifying()
	{
		OnboardingFacts Facts = new() { Scenario = OnboardingScenario.ReverifyIdentity, Identity = OnboardingIdentityStatus.Approved };

		Assert.AreEqual(string.Empty, SkipReason(OnboardingStep.ValidatePhone, Facts));
		Assert.AreEqual(string.Empty, SkipReason(OnboardingStep.ValidateEmail, Facts));
	}

	/// <summary>Passes over the email after a test phone number with a temporary code.</summary>
	[TestMethod]
	public void Test_10_Skip_Email_AfterTemporaryCode()
	{
		OnboardingFacts Facts = new() { UsedTemporaryCode = true };

		Assert.AreEqual(OnboardingRules.TemporaryOtpUsedReason, SkipReason(OnboardingStep.ValidateEmail, Facts));
		Assert.AreEqual(string.Empty, SkipReason(OnboardingStep.ValidatePhone, Facts));
	}

	/// <summary>Passes over the username when the profile has an account, or one comes from another phone.</summary>
	[TestMethod]
	public void Test_11_Skip_Username_WithAccount()
	{
		Assert.AreEqual(OnboardingRules.AccountAlreadySelectedReason, SkipReason(OnboardingStep.NameEntry, new OnboardingFacts { HasAccount = true }));
		Assert.AreEqual(OnboardingRules.AccountTransferredReason, SkipReason(OnboardingStep.NameEntry, new OnboardingFacts { HasPendingTransfer = true }));
		Assert.AreEqual(string.Empty, SkipReason(OnboardingStep.NameEntry, new OnboardingFacts()));
	}

	/// <summary>Passes over setting up the ID when it is approved or comes from another phone, but not while it waits.</summary>
	[TestMethod]
	public void Test_12_Skip_SetUpId_WhenApprovedOrMoved()
	{
		Assert.AreEqual(OnboardingRules.IdentityAlreadyPresentReason, SkipReason(OnboardingStep.CreateAccount, new OnboardingFacts { Identity = OnboardingIdentityStatus.Approved }));
		Assert.AreEqual(OnboardingRules.AccountTransferredReason, SkipReason(OnboardingStep.CreateAccount, new OnboardingFacts { TransferIncludesIdentity = true }));
		Assert.AreEqual(string.Empty, SkipReason(OnboardingStep.CreateAccount, new OnboardingFacts { Identity = OnboardingIdentityStatus.Pending }));
	}

	/// <summary>Passes over the PIN when there is one, except when the PIN is changed.</summary>
	[TestMethod]
	public void Test_13_Skip_Pin_WhenSetExceptChangePin()
	{
		Assert.AreEqual(OnboardingRules.PasswordAlreadyDefinedReason, SkipReason(OnboardingStep.DefinePassword, new OnboardingFacts { HasLocalPassword = true }));
		Assert.AreEqual(string.Empty, SkipReason(OnboardingStep.DefinePassword, new OnboardingFacts { Scenario = OnboardingScenario.ChangePin, HasLocalPassword = true }));
	}

	/// <summary>Passes over the fingerprint when it is already on, or the phone can't use one.</summary>
	[TestMethod]
	public void Test_14_Skip_Fingerprint_OnOrUnsupported()
	{
		Assert.AreEqual(OnboardingRules.BiometricsAlreadyEnabledReason, SkipReason(OnboardingStep.Biometrics, new OnboardingFacts { BiometricsOn = true, BiometricsSupported = true }));
		Assert.AreEqual(OnboardingRules.BiometricsUnavailableReason, SkipReason(OnboardingStep.Biometrics, new OnboardingFacts()));
		Assert.AreEqual(string.Empty, SkipReason(OnboardingStep.Biometrics, new OnboardingFacts { BiometricsSupported = true }));
	}

	/// <summary>Never shows a finished step again, and never passes over the welcome page otherwise.</summary>
	[TestMethod]
	public void Test_15_Skip_CompletedStepOnly()
	{
		OnboardingFacts Facts = new() { BiometricsSupported = true, CompletedSteps = [OnboardingStep.Biometrics] };

		Assert.AreEqual(OnboardingRules.StepCompletedReason, SkipReason(OnboardingStep.Biometrics, Facts));
		Assert.AreEqual(string.Empty, SkipReason(OnboardingStep.Welcome, new OnboardingFacts { HasAccount = true, Identity = OnboardingIdentityStatus.Approved }));
	}

	/// <summary>Keeps the user from going back once the PIN is chosen.</summary>
	[TestMethod]
	public void Test_16_IsBackRestricted_FromPinOn()
	{
		Assert.IsTrue(OnboardingRules.IsBackRestricted(OnboardingStep.DefinePassword));
		Assert.IsTrue(OnboardingRules.IsBackRestricted(OnboardingStep.Biometrics));
		Assert.IsTrue(OnboardingRules.IsBackRestricted(OnboardingStep.Finalize));
		Assert.IsFalse(OnboardingRules.IsBackRestricted(OnboardingStep.ValidatePhone));
		Assert.IsFalse(OnboardingRules.IsBackRestricted(OnboardingStep.NameEntry));
	}

	/// <summary>Goes from the phone straight to the username when the email is passed over after a temporary code.</summary>
	[TestMethod]
	public void Test_17_NextShownStep_PassesOverSkipped()
	{
		OnboardingFacts Facts = new() { UsedTemporaryCode = true };
		IReadOnlyList<OnboardingStep> Sequence = OnboardingRules.BaseSequence(OnboardingScenario.FullSetup);

		Assert.AreEqual(OnboardingStep.NameEntry, OnboardingRules.NextShownStep(Sequence, OnboardingStep.ValidatePhone, Step => IsSkipped(Step, Facts)));
	}

	/// <summary>Always reaches the last page, even when every step before it is passed over.</summary>
	[TestMethod]
	public void Test_18_NextShownStep_FinalizeNeverSkipped()
	{
		IReadOnlyList<OnboardingStep> Sequence = OnboardingRules.BaseSequence(OnboardingScenario.FullSetup);

		Assert.AreEqual(OnboardingStep.Finalize, OnboardingRules.NextShownStep(Sequence, OnboardingStep.ValidatePhone, Step => true));
		Assert.IsNull(OnboardingRules.NextShownStep(Sequence, OnboardingStep.Finalize, Step => false));
	}

	/// <summary>Has no next step for a step outside the scenario.</summary>
	[TestMethod]
	public void Test_19_NextShownStep_OutsideSequence_Null()
	{
		IReadOnlyList<OnboardingStep> Sequence = OnboardingRules.BaseSequence(OnboardingScenario.ChangePin);

		Assert.IsNull(OnboardingRules.NextShownStep(Sequence, OnboardingStep.ValidatePhone, Step => false));
	}

	/// <summary>Goes straight to Home after sign-up, and shows the last page when the PIN is changed or the ID confirmed again.</summary>
	[TestMethod]
	public void Test_20_ShowsFinishPage_NotForSignUp()
	{
		Assert.IsFalse(OnboardingRules.ShowsFinishPage(OnboardingScenario.FullSetup));
		Assert.IsTrue(OnboardingRules.ShowsFinishPage(OnboardingScenario.ChangePin));
		Assert.IsTrue(OnboardingRules.ShowsFinishPage(OnboardingScenario.ReverifyIdentity));
	}

	/// <summary>Names the provider on the phone step during sign-up once one is chosen, and shows nothing without one.</summary>
	[TestMethod]
	public void Test_21_NamesProvider_OnlyWhenChosen()
	{
		Assert.IsTrue(OnboardingRules.NamesProvider(OnboardingScenario.FullSetup, "lab.example"));
		Assert.IsFalse(OnboardingRules.NamesProvider(OnboardingScenario.FullSetup, null));
		Assert.IsFalse(OnboardingRules.NamesProvider(OnboardingScenario.FullSetup, " "));
		Assert.IsFalse(OnboardingRules.NamesProvider(OnboardingScenario.ReverifyIdentity, "lab.example"));
		Assert.IsFalse(OnboardingRules.NamesProvider(null, "lab.example"));
	}

	/// <summary>Puts only the PIN step's title in the page header.</summary>
	[TestMethod]
	public void Test_22_HasTitleInHeader_PinOnly()
	{
		Assert.IsTrue(OnboardingRules.HasTitleInHeader(OnboardingStep.DefinePassword));
		Assert.IsFalse(OnboardingRules.HasTitleInHeader(OnboardingStep.ValidatePhone));
		Assert.IsFalse(OnboardingRules.HasTitleInHeader(OnboardingStep.Welcome));
	}

	/// <summary>Keeps the number on file when a sign-up resumes with an account, or the identity is confirmed again.</summary>
	[TestMethod]
	public void Test_23_KeepsStoredPhoneNumber_ResumeOrReverify()
	{
		Assert.IsTrue(OnboardingRules.KeepsStoredPhoneNumber(OnboardingScenario.FullSetup, true, "+46701234567"));
		Assert.IsTrue(OnboardingRules.KeepsStoredPhoneNumber(OnboardingScenario.ReverifyIdentity, false, "+46701234567"));
	}

	/// <summary>Lets a new sign-up type the number, also when an earlier attempt left a number on file.</summary>
	[TestMethod]
	public void Test_24_KeepsStoredPhoneNumber_NewSignUp_Editable()
	{
		Assert.IsFalse(OnboardingRules.KeepsStoredPhoneNumber(OnboardingScenario.FullSetup, false, null));
		Assert.IsFalse(OnboardingRules.KeepsStoredPhoneNumber(OnboardingScenario.FullSetup, false, "+46701234567"));
	}

	/// <summary>Lets the number be typed when there is none on file, as after an account was moved from an old phone, so the
	/// field is never locked and empty.</summary>
	[TestMethod]
	public void Test_25_KeepsStoredPhoneNumber_NoNumber_Editable()
	{
		Assert.IsFalse(OnboardingRules.KeepsStoredPhoneNumber(OnboardingScenario.FullSetup, true, null));
		Assert.IsFalse(OnboardingRules.KeepsStoredPhoneNumber(OnboardingScenario.FullSetup, true, string.Empty));
		Assert.IsFalse(OnboardingRules.KeepsStoredPhoneNumber(OnboardingScenario.ReverifyIdentity, false, " "));
	}

	/// <summary>Goes on to the phone step after an invitation, since sign-up goes on from the welcome step and not from the
	/// step a link was read on.</summary>
	[TestMethod]
	public void Test_26_StepAfterInvitation_PhoneStep()
	{
		Assert.AreEqual(OnboardingStep.ValidatePhone,
			OnboardingRules.StepAfterInvitation(OnboardingRules.BaseSequence(OnboardingScenario.FullSetup), Step => false));
	}

	/// <summary>Goes on to the phone step after an invitation when the phone has an account but no ID, where a link opened
	/// from another app is read with the phone step on screen.</summary>
	[TestMethod]
	public void Test_26a_StepAfterInvitation_AccountWithoutId_PhoneStep()
	{
		OnboardingFacts Facts = new() { HasAccount = true };

		Assert.AreEqual(OnboardingStep.ValidatePhone, InitialStep(Facts));
		Assert.AreEqual(OnboardingStep.ValidatePhone,
			OnboardingRules.StepAfterInvitation(OnboardingRules.BaseSequence(Facts.Scenario), Step => OnboardingRules.TryGetSkipReason(Step, Facts, out _)));
	}

	/// <summary>Passes over the steps the profile doesn't need after an invitation, as after any step.</summary>
	[TestMethod]
	public void Test_27_StepAfterInvitation_PassesOverSkipped()
	{
		Assert.AreEqual(OnboardingStep.NameEntry,
			OnboardingRules.StepAfterInvitation(OnboardingRules.BaseSequence(OnboardingScenario.FullSetup),
				Step => Step is OnboardingStep.Welcome or OnboardingStep.ValidatePhone or OnboardingStep.ValidateEmail));
	}

	/// <summary>Has no step after an invitation in a scenario without the welcome step.</summary>
	[TestMethod]
	public void Test_28_StepAfterInvitation_NoWelcome_Null()
	{
		Assert.IsNull(OnboardingRules.StepAfterInvitation(OnboardingRules.BaseSequence(OnboardingScenario.ReverifyIdentity), Step => false));
	}

	private static OnboardingStep InitialStep(OnboardingFacts Facts)
	{
		return OnboardingRules.InitialStep(Facts, OnboardingRules.BaseSequence(Facts.Scenario));
	}

	private static string SkipReason(OnboardingStep Step, OnboardingFacts Facts)
	{
		OnboardingRules.TryGetSkipReason(Step, Facts, out string Reason);
		return Reason;
	}

	private static bool IsSkipped(OnboardingStep Step, OnboardingFacts Facts)
	{
		return OnboardingRules.TryGetSkipReason(Step, Facts, out _);
	}
}
