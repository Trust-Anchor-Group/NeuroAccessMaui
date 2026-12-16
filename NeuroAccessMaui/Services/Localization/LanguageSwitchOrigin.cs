namespace NeuroAccessMaui.Services.Localization
{
	/// <summary>
	/// The page the user picked a new language on, which decides how the app shows the new language.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum LanguageSwitchOrigin
	{
		/// <summary>
		/// A page the language switch knows nothing about.
		/// </summary>
		Other,

		/// <summary>
		/// The sign-up pages, which put their own texts in the new language.
		/// </summary>
		Onboarding,

		/// <summary>
		/// Profile, which is opened over the main page.
		/// </summary>
		Profile
	}
}
