using System.Xml.Linq;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Pages.Main.Settings;

namespace NeuroAccessMaui.UnitTests.Settings;

/// <summary>Checks what the rows of the language sheet show: each language's name in the app's language, which row is in use, and when a row has a second line.</summary>
[TestClass, TestCategory("Unit")]
public sealed class LanguageSheetRulesTests
{
	private static readonly string[] handKeptLanguages = ["en", "sv", "es", "pt"];

	/// <summary>Has a name for every language the app offers, a different one for each.</summary>
	[TestMethod]
	public void Test_01_NameKey_EachSupportedLanguage_OwnKey()
	{
		HashSet<string> Keys = new(StringComparer.Ordinal);

		foreach (string Code in AppTranslations.SupportedCodes)
		{
			string? Key = LanguageSheetRules.NameKey(Code);
			Assert.IsNotNull(Key, $"{Code}: no name.");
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

	/// <summary>Names another language in the app's language under its own name.</summary>
	[TestMethod]
	public void Test_07_SecondLine_OtherLanguage_LocalName()
	{
		Assert.AreEqual("Swedish", LanguageSheetRules.SecondLine("Svenska", "Swedish", false));
		Assert.AreEqual("Engelska", LanguageSheetRules.SecondLine("English", " Engelska ", false));
	}

	/// <summary>Has no second line for the language in use.</summary>
	[TestMethod]
	public void Test_08_SecondLine_InUse_None()
	{
		Assert.IsNull(LanguageSheetRules.SecondLine("Svenska", "Swedish", true));
		Assert.IsNull(LanguageSheetRules.SecondLine("English", "English", true));
	}

	/// <summary>Has no second line when the name reads the same in both languages, whatever its case.</summary>
	[TestMethod]
	public void Test_09_SecondLine_SameAsOwnName_None()
	{
		Assert.IsNull(LanguageSheetRules.SecondLine("English", "English", false));
		Assert.IsNull(LanguageSheetRules.SecondLine("Svenska", "svenska", false));
		Assert.IsNull(LanguageSheetRules.SecondLine("Русский", "русский", false));
	}

	/// <summary>Has no second line when the app has no name for the language.</summary>
	[TestMethod]
	public void Test_10_SecondLine_NoName_None()
	{
		Assert.IsNull(LanguageSheetRules.SecondLine("Svenska", null, false));
		Assert.IsNull(LanguageSheetRules.SecondLine("Svenska", string.Empty, false));
		Assert.IsNull(LanguageSheetRules.SecondLine("Svenska", "  ", false));
	}

	/// <summary>Has every language's name, not blank, in each language kept by hand.</summary>
	[TestMethod]
	public void Test_11_NameKeys_InEachHandKeptLanguage()
	{
		foreach (string Language in handKeptLanguages)
		{
			Dictionary<string, string> Values = ReadResources(Language);

			foreach (string Code in AppTranslations.SupportedCodes)
			{
				string Key = LanguageSheetRules.NameKey(Code)!;
				Assert.IsTrue(Values.TryGetValue(Key, out string? Value), $"{Language}: missing {Key}.");
				Assert.IsFalse(string.IsNullOrWhiteSpace(Value), $"{Language}: {Key} is blank.");
			}
		}
	}

	private static Dictionary<string, string> ReadResources(string Code)
	{
		string Name = Code == "en" ? "AppResources.resx" : $"AppResources.{Code}.resx";
		XDocument Document = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "LocalizationSources", Name));
		Dictionary<string, string> Values = new(StringComparer.Ordinal);

		foreach (XElement Entry in Document.Root!.Elements("data"))
		{
			string? Key = (string?)Entry.Attribute("name");
			string? Value = Entry.Element("value")?.Value;

			if (Key is not null && Value is not null)
				Values[Key] = Value;
		}

		return Values;
	}
}
