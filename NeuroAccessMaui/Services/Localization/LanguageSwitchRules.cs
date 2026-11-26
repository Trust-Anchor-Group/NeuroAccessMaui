namespace NeuroAccessMaui.Services.Localization
{
	/// <summary>
	/// Decides what a change of language does: if the picked language is a change at all, and where the user is brought
	/// back to once the app shows it.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. <c>LanguageSwitch</c> applies the decision.
	/// </remarks>
	public static class LanguageSwitchRules
	{
		/// <summary>
		/// The preference that keeps the language the user picked, as its two-letter name. The app starts in it.
		/// </summary>
		public const string SelectedLanguagePreference = "user_selected_language";

		/// <summary>
		/// Checks if a picked language differs from the language in use. Names are compared without regard to case.
		/// </summary>
		/// <param name="CurrentLanguage">The name of the language in use, such as "en", if any.</param>
		/// <param name="PickedLanguage">The name of the picked language, such as "sv", if any.</param>
		/// <returns>If the picked language is another language. Nothing picked is no change.</returns>
		public static bool IsChange(string? CurrentLanguage, string? PickedLanguage)
		{
			if (string.IsNullOrWhiteSpace(PickedLanguage))
				return false;

			return !string.Equals(CurrentLanguage, PickedLanguage, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Decides what the app does when the user picks a language.
		/// </summary>
		/// <remarks>
		/// Texts the view models put together are read when a page is built, so Profile and the main page under it are built
		/// again. The sign-up pages put their own texts in the new language, and building them again would lose the step
		/// and what the user typed, so they stay. A page the switch does not know also stays, so nothing the user was doing
		/// is lost; only its texts bound in XAML change then.
		/// </remarks>
		/// <param name="CurrentLanguage">The name of the language in use, such as "en", if any.</param>
		/// <param name="PickedLanguage">The name of the picked language, such as "sv", if any.</param>
		/// <param name="Origin">The page the language was picked on.</param>
		/// <returns>What to do.</returns>
		public static LanguageSwitchOutcome Decide(string? CurrentLanguage, string? PickedLanguage, LanguageSwitchOrigin Origin)
		{
			if (!IsChange(CurrentLanguage, PickedLanguage))
				return LanguageSwitchOutcome.Unchanged;

			return Origin == LanguageSwitchOrigin.Profile
				? LanguageSwitchOutcome.RebuildWithProfile
				: LanguageSwitchOutcome.InPlace;
		}
	}
}
