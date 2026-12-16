using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Pages.Main.Settings;

namespace NeuroAccessMaui.UnitTests.Settings;

/// <summary>Checks what the rows of the language sheet show: each language's name in the app's language, which row is in use, and when a row has a second line.</summary>
[TestClass, TestCategory("Unit")]
public sealed class LanguageSheetRulesTests
{
	/// <summary>Has a name for every language the app offers, a different one for each.</summary>
	[TestMethod]
	public void Test_01_NameKey_EachSupportedLanguage_OwnKey()
	{
		HashSet<string> Keys = new(StringComparer.Ordinal);
		AppTranslations English = new("en");

		foreach (string Code in AppTranslations.SupportedCodes)
		{
			string? Key = LanguageSheetRules.NameKey(Code);
			Assert.IsNotNull(Key, $"{Code}: no name.");
			Assert.IsNotEmpty(English[Key]);
			Assert.IsTrue(Keys.Add(Key), $"{Code}: {Key} names another language too.");
		}

		Assert.AreEqual("LanguageNameEnglish", LanguageSheetRules.NameKey("en"));
		Assert.AreEqual("LanguageNameSwedish", LanguageSheetRules.NameKey("sv"));
		Assert.AreEqual("LanguageNameNorwegian", LanguageSheetRules.NameKey("no"));
		Assert.AreEqual("LanguageNameSerbian", LanguageSheetRules.NameKey("sr"));
	}

	/// <summary>Finds a name whatever the case of the code, and none for a language the app does not offer.</summary>
	[TestMethod]
	public void Test_02_NameKey_CaseAndUnknown()
	{
		Assert.AreEqual("LanguageNameSwedish", LanguageSheetRules.NameKey("SV"));
		Assert.AreEqual("LanguageNamePortuguese", LanguageSheetRules.NameKey(" pt "));
		Assert.IsNull(LanguageSheetRules.NameKey("xx"));
		Assert.IsNull(LanguageSheetRules.NameKey(string.Empty));
		Assert.IsNull(LanguageSheetRules.NameKey("  "));
		Assert.IsNull(LanguageSheetRules.NameKey(null));
	}

	/// <summary>Shows the language in use as chosen, whatever the case of its name.</summary>
	[TestMethod]
	public void Test_03_IsInUse_SameLanguage_True()
	{
		Assert.IsTrue(LanguageSheetRules.IsInUse("en", "en"));
		Assert.IsTrue(LanguageSheetRules.IsInUse("sv", "SV"));
	}

	/// <summary>Does not show another language, or a row without a code, as chosen, nor any row when no language is in use.</summary>
	[TestMethod]
	public void Test_04_IsInUse_OtherOrMissing_False()
	{
		Assert.IsFalse(LanguageSheetRules.IsInUse("sv", "en"));
		Assert.IsFalse(LanguageSheetRules.IsInUse(null, "en"));
		Assert.IsFalse(LanguageSheetRules.IsInUse(string.Empty, "en"));
		Assert.IsFalse(LanguageSheetRules.IsInUse("en", null));
		Assert.IsFalse(LanguageSheetRules.IsInUse("en", string.Empty));
	}

	/// <summary>Shows exactly one row as chosen for each language the app offers.</summary>
	[TestMethod]
	public void Test_05_IsInUse_OneRowForEachLanguage()
	{
		foreach (string Current in AppTranslations.SupportedCodes)
		{
			int Chosen = AppTranslations.SupportedCodes.Count(Code => LanguageSheetRules.IsInUse(Code, Current));
			Assert.AreEqual(1, Chosen, $"{Current}: {Chosen} rows chosen.");
		}
	}

	/// <summary>Agrees with the switch: the row shown as chosen is the one whose tap changes nothing.</summary>
	[TestMethod]
	public void Test_06_IsInUse_MatchesSwitch()
	{
		foreach (string Current in AppTranslations.SupportedCodes)
		{
			foreach (string Code in AppTranslations.SupportedCodes)
			{
				Assert.AreEqual(!LanguageSwitchRules.IsChange(Current, Code),
					LanguageSheetRules.IsInUse(Code, Current), $"{Current} in use, row {Code}.");
			}
		}
	}

	/// <summary>Shows a distinct translated name only for inactive languages.</summary>
	/// <param name="NativeName">The language's name in its own words, such as "Svenska".</param>
	/// <param name="LocalName">The language's name in the app's language, such as "Swedish", if there is one.</param>
	/// <param name="InUse">If the row's language is the language in use.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow("Svenska", "Swedish", false, "Swedish")]
	[DataRow("English", " Engelska ", false, "Engelska")]
	[DataRow("Svenska", "Swedish", true, null)]
	[DataRow("English", "English", false, null)]
	[DataRow("Svenska", "svenska", false, null)]
	[DataRow("Русский", "русский", false, null)]
	[DataRow("Svenska", null, false, null)]
	[DataRow("Svenska", "  ", false, null)]
	public void Test_07_SecondLine(string NativeName, string? LocalName, bool InUse, string? Expected)
	{
		Assert.AreEqual(Expected, LanguageSheetRules.SecondLine(NativeName, LocalName, InUse));
	}
}
