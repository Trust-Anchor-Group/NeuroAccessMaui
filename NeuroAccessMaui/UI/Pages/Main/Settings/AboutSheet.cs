using System.Reflection;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Main.Settings
{
	/// <summary>
	/// A sheet, opened from About the app in Profile, with the app's version and build, and the phone and system it runs on.
	/// Support asks for these when something goes wrong.
	/// </summary>
	public sealed class AboutSheet : BottomSheetPopup
	{
		/// <summary>
		/// What comes before the build time in the app's informational version.
		/// </summary>
		private const string buildMetadataPrefix = "+build";

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		private AboutSheet()
		{
			this.AutomationId = AutomationIds.PopupMainSettingsAbout;

			this.Add(this.CreateHeader(ServiceRef.Localizer[nameof(AppResources.SettingsAbout)], null));

			string BuildText = JoinParts(AppInfo.BuildString, BuildTime());
			string SystemText = JoinParts(DeviceInfo.Platform.ToString(), DeviceInfo.VersionString);
			string PhoneText = JoinParts(DeviceInfo.Manufacturer, DeviceInfo.Model);

			VerticalStackLayout Rows = new()
			{
				Children =
				{
					CreateDetail(nameof(AppResources.Version), AppInfo.VersionString, false),
					CreateDetail(nameof(AppResources.SettingsAboutBuild), BuildText, true),
					CreateDetail(nameof(AppResources.SettingsAboutSystem), SystemText, true),
					CreateDetail(nameof(AppResources.SettingsAboutPhone), PhoneText, true)
				}
			};

			Border Card = new()
			{
				StrokeShape = KitShapes.Rounded("CardCornerRadius"),
				Padding = new Thickness(16, 4),
				Content = Rows
			};
			Card.SetDynamicResource(Border.StrokeThicknessProperty, "ThinStrokeThickness");
			Card.SetDynamicResource(Border.StrokeProperty, "SurfaceDividerWL");
			Card.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceBackgroundWL");

			this.Add(Card);
		}

		/// <summary>
		/// Shows the sheet.
		/// </summary>
		/// <returns>A task that completes when the sheet has been shown.</returns>
		public static Task ShowAsync()
		{
			return ShowSheetAsync(new AboutSheet());
		}

		/// <summary>
		/// A line of the card: a name and its value.
		/// </summary>
		/// <param name="TitleKey">The key of the name.</param>
		/// <param name="Value">The value.</param>
		/// <param name="ShowsDivider">If a line is drawn above the row, as for every row but the first.</param>
		/// <returns>The row.</returns>
		private static DetailRow CreateDetail(string TitleKey, string Value, bool ShowsDivider)
		{
			return new DetailRow
			{
				Title = ServiceRef.Localizer[TitleKey].Value,
				Value = Value,
				ShowsDivider = ShowsDivider
			};
		}

		/// <summary>
		/// Joins the known parts of a value with a space, such as a phone's maker and model.
		/// </summary>
		/// <param name="Parts">The parts. Empty ones are left out.</param>
		/// <returns>The value.</returns>
		private static string JoinParts(params string?[] Parts)
		{
			return string.Join(' ', Parts.Where(Part => !string.IsNullOrWhiteSpace(Part)).Select(Part => Part!.Trim()));
		}

		/// <summary>
		/// Gets when the app was built, from the build information in its version, if it has any.
		/// </summary>
		/// <returns>The build time, or an empty string.</returns>
		private static string BuildTime()
		{
			AssemblyInformationalVersionAttribute? Attribute = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>();
			string? Version = Attribute?.InformationalVersion;
			if (Version is null)
				return string.Empty;

			int Position = Version.IndexOf(buildMetadataPrefix, StringComparison.OrdinalIgnoreCase);

			return Position > 0 ? Version[(Position + buildMetadataPrefix.Length)..] : string.Empty;
		}
	}
}
