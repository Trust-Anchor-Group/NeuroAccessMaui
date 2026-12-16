using Microsoft.Maui.Storage;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Pages;
using NeuroAccessMaui.UI.Pages.Main;
using NeuroAccessMaui.UI.Pages.Main.Settings;
using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UI.Popups.Settings
{
	/// <summary>
	/// Changes the app's language while it runs, and shows the new language at once, without a restart.
	/// </summary>
	/// <remarks>
	/// <para>Texts bound in XAML follow the language by themselves, but the texts view models put together in C# are read
	/// once, when a page is built. So, once the language is applied and the picker has closed, the pages are built again
	/// and put in place of the old ones, which are disposed. The sign-up pages put their own texts in the new language, so
	/// they stay, on the same step.</para>
	/// <para>A rebuild from Profile always ends as Home with Profile on top, shown at once and without a transition. If
	/// Profile was opened from a notification over another page, Back goes to Home after a change of language.</para>
	/// <para>What to do is decided by <see cref="LanguageSwitchRules"/>. The picked language is saved, and the app starts in
	/// it the next time.</para>
	/// </remarks>
	public static class LanguageSwitch
	{
		/// <summary>
		/// Switches the app to a picked language, closes the picker, and shows the pages in the new language. Picking the
		/// language in use only closes the picker.
		/// </summary>
		/// <param name="Language">The picked language.</param>
		/// <param name="ClosePickerAsync">Closes the picker. It runs after the language is applied and before the pages are
		/// built again.</param>
		/// <returns>A task that completes when the pages show the new language.</returns>
		public static async Task ChangeAsync(LanguageInfo Language, Func<Task> ClosePickerAsync)
		{
			ArgumentNullException.ThrowIfNull(Language);
			ArgumentNullException.ThrowIfNull(ClosePickerAsync);

			LanguageSwitchOrigin Origin = OriginOf(ServiceRef.NavigationService.CurrentPage);
			LanguageSwitchOutcome Outcome = LanguageSwitchRules.Decide(LocalizationManager.Current.CurrentCulture.Name,
				Language.Name, Origin);

			if (Outcome != LanguageSwitchOutcome.Unchanged)
				Apply(Language);

			await ClosePickerAsync();

			if (Outcome == LanguageSwitchOutcome.RebuildWithProfile)
				await RebuildWithProfileAsync();
		}

		/// <summary>
		/// Tells which page the language is picked on.
		/// </summary>
		/// <param name="Page">The page shown under the picker, if any.</param>
		/// <returns>The origin of the change.</returns>
		private static LanguageSwitchOrigin OriginOf(BaseContentPage? Page)
		{
			return Page switch
			{
				SettingsPage => LanguageSwitchOrigin.Profile,
				OnboardingPage => LanguageSwitchOrigin.Onboarding,
				_ => LanguageSwitchOrigin.Other
			};
		}

		/// <summary>
		/// Saves the language for the next start, and makes the app's texts, bindings and formats use it.
		/// </summary>
		/// <remarks>
		/// The preference is saved first, since those that listen to the change, such as Profile, read the language from it.
		/// </remarks>
		/// <param name="Language">The language.</param>
		private static void Apply(LanguageInfo Language)
		{
			Preferences.Set(LanguageSwitchRules.SelectedLanguagePreference, Language.TwoLetterISOLanguageName);
			LocalizationManager.Current.CurrentCulture = Language;
		}

		/// <summary>
		/// Builds the main page and Profile again, in the new language, and shows Profile over Home in place of the old pages.
		/// The navigation service disposes the pages they replace.
		/// </summary>
		/// <remarks>
		/// The pages are built here, where the new language is already the culture of the calling code, so their texts are
		/// read in it. The new main page shows Home, where Profile is opened from.
		/// </remarks>
		private static async Task RebuildWithProfileAsync()
		{
			List<BaseContentPage> Pages = new();

			try
			{
				Pages.Add(CreatePage(nameof(MainPage)));
				Pages.Add(CreatePage(nameof(SettingsPage)));
			}
			catch
			{
				// A page that was built but is never shown still ends the subscriptions of its view model.
				foreach (BaseContentPage Page in Pages)
					await DisposeUnusedAsync(Page);

				throw;
			}

			await ServiceRef.NavigationService.ReplaceStackAsync(Pages);
		}

		/// <summary>
		/// Builds the page of a route, as the navigation service does.
		/// </summary>
		/// <param name="Route">The route.</param>
		/// <returns>The page.</returns>
		private static BaseContentPage CreatePage(string Route)
		{
			return Routing.GetOrCreateContent(Route, ServiceRef.Provider) as BaseContentPage
				?? throw new InvalidOperationException("No page is registered for the route " + Route + ".");
		}

		/// <summary>
		/// Disposes a page that was built but is never shown. A failure is logged, so the failure that stopped the rebuild
		/// is the one passed on.
		/// </summary>
		/// <param name="Page">The page.</param>
		private static async Task DisposeUnusedAsync(BaseContentPage Page)
		{
			try
			{
				await Page.OnDisposeAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}
	}
}
