using NeuroAccessMaui.Services.Localization;

namespace NeuroAccessMaui.UnitTests.Localization;

/// <summary>Checks what picking a language does: if it is a change, and where the user is brought back to.</summary>
[TestClass, TestCategory("Unit")]
public sealed class LanguageSwitchRulesTests
{
	private static readonly LanguageSwitchOrigin[] allOrigins =
		[LanguageSwitchOrigin.Other, LanguageSwitchOrigin.Onboarding, LanguageSwitchOrigin.Profile];

	/// <summary>Counts another language as a change.</summary>
	[TestMethod]
	public void Test_01_IsChange_OtherLanguage_True()
	{
		Assert.IsTrue(LanguageSwitchRules.IsChange("en", "sv"));
		Assert.IsTrue(LanguageSwitchRules.IsChange("sv", "pt"));
	}

	/// <summary>Does not count the language in use as a change, whatever the case of its name.</summary>
	[TestMethod]
	public void Test_02_IsChange_SameLanguage_False()
	{
		Assert.IsFalse(LanguageSwitchRules.IsChange("sv", "sv"));
		Assert.IsFalse(LanguageSwitchRules.IsChange("SV", "sv"));
		Assert.IsFalse(LanguageSwitchRules.IsChange("pt", "PT"));
	}

	/// <summary>Does not count a missing or blank pick as a change.</summary>
	[TestMethod]
	public void Test_03_IsChange_NothingPicked_False()
	{
		Assert.IsFalse(LanguageSwitchRules.IsChange("en", null));
		Assert.IsFalse(LanguageSwitchRules.IsChange("en", string.Empty));
		Assert.IsFalse(LanguageSwitchRules.IsChange("en", "  "));
		Assert.IsFalse(LanguageSwitchRules.IsChange(null, null));
	}

	/// <summary>Counts a pick as a change when no language, or the invariant culture, is in use.</summary>
	[TestMethod]
	public void Test_04_IsChange_NoLanguageInUse_True()
	{
		Assert.IsTrue(LanguageSwitchRules.IsChange(null, "en"));
		Assert.IsTrue(LanguageSwitchRules.IsChange(string.Empty, "en"));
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
