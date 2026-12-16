using DevTestPlatform.Catalog;
using DevTestPlatform.Fixtures;
using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding;

/// <summary>Checks onboarding preview inputs against the validation rules used by the app.</summary>
[TestClass, TestCategory("Unit")]
public sealed class PreviewVerificationTests
{
	/// <summary>The destination must never be shown in the boxes for a newly sent code.</summary>
	[TestMethod]
	public void Test_01_CodeSent_ShowsEmptyEntryWithWait()
	{
		ScenarioDefinition Sent = new CatalogRegistry().Scenarios.Single(Scenario => Scenario.Key == "code-sent");
		Assert.AreEqual(new VerificationFixture(string.Empty, CodeEntryState.Entering, 30), VerificationFixture.For(Sent));
	}

	/// <summary>Failed sends stay on the destination step, unlike failed checks.</summary>
	[TestMethod]
	public void Test_02_SendErrors_KeepDestinationVisible()
	{
		CatalogRegistry Registry = new();
		foreach (string Key in new[] { "backend-error", "network-error" })
		{
			ScenarioDefinition Error = Registry.Scenarios.Single(Scenario => Scenario.ScreenKey == "onboarding.phone" && Scenario.Key == Key);
			Assert.IsNull(VerificationFixture.For(Error));
		}
	}

	/// <summary>Phone and email show the same results, including the different resend rules for wrong and expired codes.</summary>
	[TestMethod]
	public void Test_03_Verification_UsesProductionResendRules()
	{
		CatalogRegistry Registry = new();
		foreach (string Screen in new[] { "verification.phone-code", "verification.email-code" })
		{
			Dictionary<string, ScenarioDefinition> Cases = Registry.Scenarios.Where(Scenario => Scenario.ScreenKey == Screen)
				.ToDictionary(Scenario => Scenario.Key);
			VerificationFixture? Wrong = VerificationFixture.For(Cases["wrong"]);
			VerificationFixture? Expired = VerificationFixture.For(Cases["expired"]);
			Assert.IsNotNull(Wrong);
			Assert.IsNotNull(Expired);
			Assert.AreEqual(CodeEntryState.Wrong, Wrong.State);
			Assert.IsFalse(CodeEntryRules.CanAskForNewCode(Wrong.State, Wrong.SecondsLeft, false));
			Assert.AreEqual(CodeEntryState.Expired, Expired.State);
			Assert.IsTrue(CodeEntryRules.CanAskForNewCode(Expired.State, Expired.SecondsLeft, false));
			Assert.AreEqual(CodeEntryState.Failed, VerificationFixture.For(Cases["backend-error"])?.State);
			Assert.AreEqual(CodeEntryState.Checking, VerificationFixture.For(Cases["verifying"])?.State);
			Assert.AreEqual(CodeEntryState.Accepted, VerificationFixture.For(Cases["verified"])?.State);
		}
	}

	/// <summary>Shows an actual invalid name so that production offers an alternative.</summary>
	[TestMethod]
	public void Test_04_InvalidUsername_TriggersSuggestion()
	{
		ScenarioDefinition Invalid = new CatalogRegistry().Scenarios.Single(Scenario =>
			Scenario.ScreenKey == "onboarding.username" && Scenario.Key == "invalid");
		Assert.AreEqual(UsernameCheck.NotAllowed, UsernameRules.Check(Invalid.Value));
		Assert.AreEqual(UsernameCheck.Valid, UsernameRules.Check(UsernameRules.Suggest(Invalid.Value, 42)));
	}
}
