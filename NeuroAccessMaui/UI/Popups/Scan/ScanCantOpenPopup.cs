using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Controls.Markdown;

namespace NeuroAccessMaui.UI.Popups.Scan
{
	/// <summary>
	/// The sheet over the scanner after a code the app can't open. For a code that isn't the app's, it shows the text the code
	/// holds, which can be copied. The app's own codes can hold keys, so their text is never shown.
	/// </summary>
	public sealed class ScanCantOpenPopup : BottomSheetPopup
	{
		private const int maxShownCharacters = 600;

		private readonly string text;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Text">The code's text.</param>
		/// <param name="ShowsText">Whether the text may be shown and copied.</param>
		private ScanCantOpenPopup(string Text, bool ShowsText)
		{
			this.text = Text;
			this.AutomationId = AutomationIds.PopupScanCantopen;

			this.Add(CreateTitle(ServiceRef.Localizer[nameof(AppResources.ScanCantOpenTitle)]));

			// Scan again is the one main action, and fills the width.
			TextButton ScanAgain = CreateButton(ServiceRef.Localizer[nameof(AppResources.ScanAgain)], "FilledTextButton",
				new AsyncRelayCommand(() => this.CloseAsync()));
			ScanAgain.AutomationId = AutomationIds.ButtonScanCantopenAgain;

			if (ShowsText)
			{
				this.Add(CreateBodyText(ServiceRef.Localizer[nameof(AppResources.ScanCantOpenText)]));
				this.Add(this.CreateTextBox());
				this.Add(ScanAgain);

				TextButton Copy = CreateButton(ServiceRef.Localizer[nameof(AppResources.ScanCopyText)], "OutlinedTextButton",
					new AsyncRelayCommand(this.CopyAsync));
				Copy.HorizontalOptions = LayoutOptions.Center;
				Copy.AutomationId = AutomationIds.ButtonScanCantopenCopy;
				this.Add(Copy);
			}
			else
			{
				this.Add(CreateBodyText(ServiceRef.Localizer[nameof(AppResources.ScanCantOpenAppCode)]));
				this.Add(ScanAgain);
			}
		}

		/// <summary>
		/// Shows the sheet over the scanner, and waits until it has closed.
		/// </summary>
		/// <param name="Text">The code's text.</param>
		/// <param name="ShowsText">Whether the text may be shown and copied. It never may for the app's own codes.</param>
		/// <returns>A task that completes when the sheet has closed.</returns>
		public static Task ShowAsync(string Text, bool ShowsText)
		{
			return ShowSheetAsync(new ScanCantOpenPopup(Text, ShowsText));
		}

		/// <summary>
		/// The sheet's title, a heading.
		/// </summary>
		/// <param name="Title">The title.</param>
		/// <returns>The label.</returns>
		private static Label CreateTitle(string Title)
		{
			Label TitleLabel = new()
			{
				Text = Title,
				FontFamily = "SpaceGroteskSemiBold",
				Padding = new Thickness(4, 0),
				LineBreakMode = LineBreakMode.WordWrap
			};
			TitleLabel.SetDynamicResource(Label.FontSizeProperty, "FontSize2xl");
			TitleLabel.SetDynamicResource(Label.TextColorProperty, "ContentPrimaryWL");
			SemanticProperties.SetHeadingLevel(TitleLabel, SemanticHeadingLevel.Level1);

			return TitleLabel;
		}

		/// <summary>
		/// A line that explains the sheet, in the quiet text colour.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>The label.</returns>
		private static Label CreateBodyText(string Text)
		{
			Label BodyLabel = CreateText(Text, "FontSizeMd", true);
			BodyLabel.Padding = new Thickness(4, 0);

			return BodyLabel;
		}

		/// <summary>
		/// A box with the code's text, in a fixed-width font. Very long text is cut short here; Copy text copies all of it.
		/// </summary>
		/// <returns>The box.</returns>
		private View CreateTextBox()
		{
			string Shown = this.text.Length > maxShownCharacters ? this.text[..maxShownCharacters] + "…" : this.text;

			Label TextLabel = new()
			{
				Text = Shown,
				FontFamily = MarkdownFonts.Monospace,
				LineBreakMode = LineBreakMode.CharacterWrap
			};
			TextLabel.SetDynamicResource(Label.FontSizeProperty, "FontSizeSm");
			TextLabel.SetDynamicResource(Label.TextColorProperty, "ContentPrimaryWL");
			TextLabel.AutomationId = AutomationIds.LabelScanCantopenText;

			Border Box = new()
			{
				StrokeShape = KitShapes.Rounded("TileCornerRadius"),
				Padding = new Thickness(16, 12),
				Content = TextLabel
			};
			Box.SetDynamicResource(Border.StrokeThicknessProperty, "ThinStrokeThickness");
			Box.SetDynamicResource(Border.StrokeProperty, "SurfaceDividerWL");
			Box.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceBackgroundWL");

			return Box;
		}

		/// <summary>
		/// Copies the code's text, and says so.
		/// </summary>
		/// <returns>A task that completes when the text has been copied.</returns>
		private async Task CopyAsync()
		{
			try
			{
				await Clipboard.Default.SetTextAsync(this.text);
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ContactCopied)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertScanCopyFailedTitle)]);
			}
		}
	}
}
