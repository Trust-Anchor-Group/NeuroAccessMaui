using NeuroAccessMaui.Services.Localization;

namespace NeuroAccessMaui.UnitTests.Localization;

/// <summary>Checks what picking a language does: if it is a change, and where the user is brought back to.</summary>
[TestClass, TestCategory("Unit")]
public sealed class LanguageSwitchRulesTests
{
	private static readonly LanguageSwitchOrigin[] allOrigins =
		[LanguageSwitchOrigin.Other, LanguageSwitchOrigin.Onboarding, LanguageSwitchOrigin.Profile];

	/// <summary>Ignores blank selections and changes in code casing.</summary>
	/// <param name="CurrentLanguage">The name of the language in use, such as "en", if any.</param>
	/// <param name="PickedLanguage">The name of the picked language, such as "sv", if any.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow("en", "sv", true)]
	[DataRow("sv", "sv", false)]
	[DataRow("SV", "sv", false)]
	[DataRow("en", null, false)]
	[DataRow("en", "  ", false)]
	[DataRow(null, null, false)]
	[DataRow(null, "en", true)]
	[DataRow("", "en", true)]
	public void Test_01_IsChange(string? CurrentLanguage, string? PickedLanguage, bool Expected)
	{
		Assert.AreEqual(Expected, LanguageSwitchRules.IsChange(CurrentLanguage, PickedLanguage));
	}

	/// <summary>Only closes the picker for the language in use, wherever it was picked.</summary>
	[TestMethod]
	public void Test_05_Decide_SameLanguage_Unchanged()
	{
		foreach (LanguageSwitchOrigin Origin in allOrigins)
		{
			Assert.AreEqual(LanguageSwitchOutcome.Unchanged, LanguageSwitchRules.Decide("sv", "sv", Origin));
			Assert.AreEqual(LanguageSwitchOutcome.Unchanged, LanguageSwitchRules.Decide("en", "EN", Origin));
			Assert.AreEqual(LanguageSwitchOutcome.Unchanged, LanguageSwitchRules.Decide("en", null, Origin));
		}
	}

	/// <summary>Builds the pages again from Profile, so Profile shows again over Home in the new language.</summary>
	[TestMethod]
	public void Test_06_Decide_FromProfile_RebuildsWithProfile()
	{
		Assert.AreEqual(LanguageSwitchOutcome.RebuildWithProfile,
			LanguageSwitchRules.Decide("en", "sv", LanguageSwitchOrigin.Profile));
	}

	/// <summary>Leaves the sign-up pages in place, since they put their own texts in the new language.</summary>
	[TestMethod]
	public void Test_07_Decide_FromOnboarding_InPlace()
	{
		Assert.AreEqual(LanguageSwitchOutcome.InPlace,
			LanguageSwitchRules.Decide("en", "sv", LanguageSwitchOrigin.Onboarding));
	}

	/// <summary>Leaves a page the switch does not know in place, so nothing the user was doing is lost.</summary>
	[TestMethod]
	public void Test_08_Decide_FromOtherPage_InPlace()
	{
		Assert.AreEqual(LanguageSwitchOutcome.InPlace,
			LanguageSwitchRules.Decide("sv", "en", LanguageSwitchOrigin.Other));
	}
}
