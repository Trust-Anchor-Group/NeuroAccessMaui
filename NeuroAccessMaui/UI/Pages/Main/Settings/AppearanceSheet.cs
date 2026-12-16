using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Main.Settings
{
	/// <summary>
	/// A sheet, opened from Appearance in Profile, where the user picks how the app looks: the same as the phone, light or
	/// dark. The choice in use says so in words.
	/// </summary>
	public sealed class AppearanceSheet : BottomSheetPopup
	{
		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Current">How the app looks now. <see cref="AppTheme.Unspecified"/> is the same as the phone.</param>
		/// <param name="Chosen">What to do with the user's choice.</param>
		private AppearanceSheet(AppTheme Current, Action<AppTheme> Chosen)
		{
			this.AutomationId = AutomationIds.PopupMainSettingsAppearance;

			this.Add(this.CreateHeader(ServiceRef.Localizer[nameof(AppResources.SettingsAppearance)], null));

			View SameAsPhone = this.CreateChoice(KitIcons.Phone, nameof(AppResources.SettingsAppearancePhone), AppTheme.Unspecified, Current, Chosen);
			SameAsPhone.AutomationId = AutomationIds.ButtonMainSettingsThemephone;

			View Light = this.CreateChoice(KitIcons.Sun, nameof(AppResources.SettingsAppearanceLight), AppTheme.Light, Current, Chosen);
			Light.AutomationId = AutomationIds.ButtonMainSettingsThemelight;

			View Dark = this.CreateChoice(KitIcons.Moon, nameof(AppResources.SettingsAppearanceDark), AppTheme.Dark, Current, Chosen);
			Dark.AutomationId = AutomationIds.ButtonMainSettingsThemedark;

			this.Add(CreateCard(SameAsPhone, Light, Dark));
		}

		/// <summary>
		/// Shows the sheet.
		/// </summary>
		/// <param name="Current">How the app looks now. <see cref="AppTheme.Unspecified"/> is the same as the phone.</param>
		/// <param name="Chosen">What to do with the user's choice. It runs when the user taps a choice, before the sheet
		/// closes.</param>
		/// <returns>A task that completes when the sheet has been shown.</returns>
		public static Task ShowAsync(AppTheme Current, Action<AppTheme> Chosen)
		{
			return ShowSheetAsync(new AppearanceSheet(Current, Chosen));
		}

		/// <summary>
		/// A row for one of the looks, which says "In use" for the look the app has now.
		/// </summary>
		/// <param name="Icon">The row's icon.</param>
		/// <param name="TitleKey">The key of the row's title.</param>
		/// <param name="Theme">The look the row picks.</param>
		/// <param name="Current">How the app looks now.</param>
		/// <param name="Chosen">What to do with the user's choice.</param>
		/// <returns>The row.</returns>
		private View CreateChoice(Geometry Icon, string TitleKey, AppTheme Theme, AppTheme Current, Action<AppTheme> Chosen)
		{
			string? Subtitle = Theme == Current ? ServiceRef.Localizer[nameof(AppResources.SettingsAppearanceInUse)].Value : null;

			return this.CreateRow(Icon, ServiceRef.Localizer[TitleKey].Value, Subtitle, false, null, () => Chosen(Theme));
		}
	}
}
