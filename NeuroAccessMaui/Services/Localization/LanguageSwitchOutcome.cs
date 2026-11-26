namespace NeuroAccessMaui.Services.Localization
{
	/// <summary>
	/// What the app does when the user picks a language, as <see cref="LanguageSwitchRules.Decide"/> decides it.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum LanguageSwitchOutcome
	{
		/// <summary>
		/// The picked language is the one in use. The picker only closes.
		/// </summary>
		Unchanged,

		/// <summary>
		/// The language changes, and the pages stay as they are. The page shown puts its own texts in the new language, as
		/// the sign-up pages do, so the user stays on the same step with what they typed.
		/// </summary>
		InPlace,

		/// <summary>
		/// The language changes, and the pages are built again in it: a new main page on Home, with a new Profile on top, so
		/// the user is back where they picked the language.
		/// </summary>
		RebuildWithProfile
	}
}
