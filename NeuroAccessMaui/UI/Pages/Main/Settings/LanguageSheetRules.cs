using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.Localization;

namespace NeuroAccessMaui.UI.Pages.Main.Settings
{
	/// <summary>
	/// Decides what the rows of the language sheet show: the text that names each language in the app's language, which row
	/// is the language in use, and when a row has a second line under the language's own name.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it and check that every name exists in each language kept by hand.
	/// </remarks>
	public static class LanguageSheetRules
	{
		/// <summary>
		/// The names of the texts that name each supported language in the app's language, by the language's code.
		/// </summary>
		private static readonly Dictionary<string, string> nameKeys = new(StringComparer.OrdinalIgnoreCase)
		{
			["en"] = nameof(AppResources.LanguageNameEnglish),
			["sv"] = nameof(AppResources.LanguageNameSwedish),
			["es"] = nameof(AppResources.LanguageNameSpanish),
			["fr"] = nameof(AppResources.LanguageNameFrench),
			["de"] = nameof(AppResources.LanguageNameGerman),
			["da"] = nameof(AppResources.LanguageNameDanish),
			["no"] = nameof(AppResources.LanguageNameNorwegian),
			["fi"] = nameof(AppResources.LanguageNameFinnish),
			["sr"] = nameof(AppResources.LanguageNameSerbian),
			["pt"] = nameof(AppResources.LanguageNamePortuguese),
			["ro"] = nameof(AppResources.LanguageNameRomanian),
			["ru"] = nameof(AppResources.LanguageNameRussian)
		};

		/// <summary>
		/// Gets the text that names a language in the app's language, such as "Swedish" in English.
		/// </summary>
		/// <param name="Code">The language's code, such as "sv".</param>
		/// <returns>The name of the text, or null for a language the app does not offer.</returns>
		public static string? NameKey(string? Code)
		{
			if (string.IsNullOrWhiteSpace(Code))
				return null;

			return nameKeys.TryGetValue(Code.Trim(), out string? Key) ? Key : null;
		}

		/// <summary>
		/// Checks if a row's language is the language in use. It is the one row that is shown as chosen, and tapping it only
		/// closes the sheet, as <see cref="LanguageSwitchRules"/> decides.
		/// </summary>
		/// <param name="Code">The row's language code, such as "sv".</param>
		/// <param name="CurrentLanguage">The name of the language in use, such as "en", if any.</param>
		/// <returns>If the row's language is in use.</returns>
		public static bool IsInUse(string? Code, string? CurrentLanguage)
		{
			if (string.IsNullOrWhiteSpace(Code) || string.IsNullOrWhiteSpace(CurrentLanguage))
				return false;

			return !LanguageSwitchRules.IsChange(CurrentLanguage, Code);
		}

		/// <summary>
		/// Gets the line under a language's own name: its name in the app's language. The language in use has none, and
		/// neither has a language whose name reads the same in both, such as English while the app is in English.
		/// </summary>
		/// <param name="NativeName">The language's name in its own words, such as "Svenska".</param>
		/// <param name="LocalName">The language's name in the app's language, such as "Swedish", if there is one.</param>
		/// <param name="InUse">If the row's language is the language in use.</param>
		/// <returns>The second line, or null for none.</returns>
		public static string? SecondLine(string NativeName, string? LocalName, bool InUse)
		{
			if (InUse || string.IsNullOrWhiteSpace(LocalName))
				return null;

			string Name = LocalName.Trim();

			if (string.Equals(Name, NativeName.Trim(), StringComparison.OrdinalIgnoreCase))
				return null;

			return Name;
		}
	}
}
