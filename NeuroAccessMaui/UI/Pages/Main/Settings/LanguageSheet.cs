using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Localization;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Popups;
using NeuroAccessMaui.UI.Popups.Settings;

namespace NeuroAccessMaui.UI.Pages.Main.Settings
{
	/// <summary>
	/// A sheet, opened from Language in Profile and from the language button on the Welcome page, where the user picks the
	/// app's language. Each language is named in its own words, with its name in the app's language under it. The language
	/// in use is tinted and checked, and a screen reader says it is selected. A tap switches the app to the language at once,
	/// through <see cref="LanguageSwitch"/>, and closes the sheet; tapping the language in use only closes it.
	/// </summary>
	public sealed class LanguageSheet : BottomSheetPopup
	{
		/// <summary>
		/// The row of the language in use, if one of the rows is.
		/// </summary>
		private View? inUseRow;

		/// <summary>
		/// If a picked language is being applied. Another tap meanwhile is ignored.
		/// </summary>
		private bool switching;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Languages">The languages, in the order they are listed.</param>
		/// <param name="CurrentLanguage">The name of the language in use, such as "en".</param>
		private LanguageSheet(IReadOnlyList<LanguageInfo> Languages, string CurrentLanguage)
		{
			this.AutomationId = AutomationIds.PopupSettingsLanguage;

			this.Add(this.CreateHeader(ServiceRef.Localizer[nameof(AppResources.SettingsLanguage)].Value, null));

			// The rows have no icon tile, so the lines between them run the full width of the card.
			VerticalStackLayout Options = new();

			foreach (LanguageInfo Language in Languages)
			{
				if (Options.Count > 0)
					Options.Add(CreateLine());

				bool InUse = LanguageSheetRules.IsInUse(Language.Name, CurrentLanguage);
				View Row = this.CreateLanguageRow(Language, InUse);

				if (InUse)
					this.inUseRow = Row;

				Options.Add(Row);
			}

			this.Add(CreateCard(Options));
		}

		/// <summary>
		/// Shows the sheet, with the languages the app offers.
		/// </summary>
		/// <returns>A task that completes when the sheet has closed.</returns>
		public static Task ShowAsync()
		{
			return ShowSheetAsync(new LanguageSheet(App.SupportedLanguages, LocalizationManager.Current.CurrentCulture.Name));
		}

		/// <inheritdoc/>
		public override Task OnAppearingAsync()
		{
			// The scroll is not awaited, so showing the sheet never waits on it.
			_ = this.ShowLanguageInUseAsync();

			return base.OnAppearingAsync();
		}

		/// <summary>
		/// A row for one language: its own name, its name in the app's language under it, and a check if it is in use.
		/// The row is at least 56 high and grows with the text.
		/// </summary>
		/// <param name="Language">The language.</param>
		/// <param name="InUse">If the language is in use.</param>
		/// <returns>The row.</returns>
		private View CreateLanguageRow(LanguageInfo Language, bool InUse)
		{
			string NativeName = Language.MyNativeName;
			string? SecondLine = LanguageSheetRules.SecondLine(NativeName, LocalNameOf(Language.Name), InUse);

			Label NameLabel = CreateText(NativeName, "FontSizeLg", false);
			NameLabel.FontFamily = "HaasGroteskMedium";

			VerticalStackLayout Texts = new()
			{
				VerticalOptions = LayoutOptions.Center,
				Children = { NameLabel }
			};

			if (SecondLine is not null)
				Texts.Add(CreateText(SecondLine, "FontSizeSm", true));

			Grid Row = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Star),
					new ColumnDefinition(GridLength.Auto)
				},
				ColumnSpacing = 12,
				Padding = new Thickness(16, 8),
				MinimumHeightRequest = 56,
				InputTransparent = true
			};
			Row.Add(Texts, 0, 0);

			if (InUse)
			{
				Row.SetDynamicResource(VisualElement.BackgroundColorProperty, "TintTealbgWL");
				Row.Add(CreateCheck(), 1, 0);
			}

			// The tap goes through a command, which the button keeps. The button's Clicked event only keeps weak references to
			// its handlers, so a handler that captures values here can be collected before the tap, and the row does nothing.
			TemplatedButton Button = new()
			{
				Content = Row,
				Command = new AsyncRelayCommand(() => this.ChooseAsync(Language))
			};
			Button.AutomationId = AutomationIds.ForKey(AutomationIds.ItemSettingsLanguageOption, Language.Name);

			string Spoken = SecondLine is null ? NativeName : NativeName + ", " + SecondLine;
			string StateKey = InUse ? nameof(AppResources.FormOptionSelected) : nameof(AppResources.FormOptionNotSelected);
			SemanticProperties.SetDescription(Button, ServiceRef.Localizer[StateKey, Spoken].Value);

			return Button;
		}

		/// <summary>
		/// Switches the app to a picked language and closes the sheet. Picking the language in use only closes it.
		/// </summary>
		/// <param name="Language">The picked language.</param>
		private async Task ChooseAsync(LanguageInfo Language)
		{
			if (this.switching)
				return;

			this.switching = true;

			try
			{
				await LanguageSwitch.ChangeAsync(Language, () => this.CloseAsync());
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertSettingsLanguageFailedTitle)]);
			}
			finally
			{
				this.switching = false;
			}
		}

		/// <summary>
		/// Scrolls the sheet so the row of the language in use shows, for when the list is taller than the sheet, such as with
		/// large text.
		/// </summary>
		/// <returns>A task that completes when the sheet has scrolled.</returns>
		private async Task ShowLanguageInUseAsync()
		{
			View? Row = this.inUseRow;
			if (Row is null)
				return;

			Element? Ancestor = Row.Parent;
			while (Ancestor is not null and not ScrollView)
				Ancestor = Ancestor.Parent;

			if (Ancestor is not ScrollView Scroller)
				return;

			try
			{
				await MainThread.InvokeOnMainThreadAsync(() => Scroller.ScrollToAsync(Row, ScrollToPosition.MakeVisible, false));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Gets a language's name in the app's language.
		/// </summary>
		/// <param name="Code">The language's code, such as "sv".</param>
		/// <returns>The name, or null when the app has no text for it.</returns>
		private static string? LocalNameOf(string Code)
		{
			string? Key = LanguageSheetRules.NameKey(Code);
			if (Key is null)
				return null;

			LocalizedString Name = ServiceRef.Localizer[Key];

			return Name.ResourceNotFound ? null : Name.Value;
		}

		/// <summary>
		/// The check that marks the language in use, in the teal that goes with the row's tint.
		/// </summary>
		/// <returns>The check.</returns>
		private static Microsoft.Maui.Controls.Shapes.Path CreateCheck()
		{
			Microsoft.Maui.Controls.Shapes.Path Check = new()
			{
				Data = KitIcons.Check,
				VerticalOptions = LayoutOptions.Center
			};
			Check.SetDynamicResource(VisualElement.StyleProperty, "KitLineIcon");
			Check.SetDynamicResource(Shape.StrokeProperty, "TintTealContentWL");
			AutomationProperties.SetIsInAccessibleTree(Check, false);

			return Check;
		}

		/// <summary>
		/// A line between two rows, across the full width of the card.
		/// </summary>
		/// <returns>The line.</returns>
		private static BoxView CreateLine()
		{
			BoxView Line = new()
			{
				HeightRequest = 1,
				InputTransparent = true
			};
			Line.SetDynamicResource(BoxView.ColorProperty, "SurfaceDividerWL");

			return Line;
		}
	}
}
