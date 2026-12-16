using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Forms.Rules;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// The searchable sheet of a choice with many options. For one option, tapping an option chooses it and closes the sheet;
	/// for several, tapping turns options on and off, and Done keeps the choice. The form gets the options' values; the user
	/// sees their labels.
	/// </summary>
	public sealed class FormOptionSheet : BottomSheetPopup
	{
		private readonly bool several;
		private readonly HashSet<string> chosen;
		private readonly List<(FormOptionItem Option, View Row, Border Mark, View Indicator)> rows = [];
		private readonly Label noMatches;
		private string? picked;
		private bool done;

		private FormOptionSheet(string Title, IReadOnlyList<FormOptionItem> Options, IEnumerable<string> Selected, bool Several)
		{
			this.several = Several;
			this.chosen = new HashSet<string>(Selected, StringComparer.Ordinal);
			this.AutomationId = AutomationIds.PopupFormsOptions;

			// The search narrows the list while the user types, so the sheet keeps the height it opened with, and its title
			// and search field stay where they are.
			this.KeepsOpeningHeight = true;

			this.Add(this.CreateHeader(Title, null));

			Entry Search = new()
			{
				VerticalOptions = LayoutOptions.Center,
				FontFamily = "HaasGroteskRegular",
				Placeholder = FormTexts.Get(nameof(AppResources.Search)),
				IsTextPredictionEnabled = false,
				IsSpellCheckEnabled = false
			};
			Search.SetDynamicResource(Entry.FontSizeProperty, "FontSizeLg");
			Search.SetDynamicResource(Entry.TextColorProperty, "ContentPrimaryWL");
			Search.SetDynamicResource(Entry.PlaceholderColorProperty, "ContentSecondaryWL");
			Search.AutomationId = AutomationIds.InputFormsOptionsSearch;
			SemanticProperties.SetDescription(Search, FormTexts.Get(nameof(AppResources.Search)));
			Search.TextChanged += this.Search_TextChanged;

			Grid SearchRow = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star)
				},
				ColumnSpacing = 8
			};
			SearchRow.Add(CreateIcon(KitIcons.Search, "ContentSecondaryWL", 20), 0, 0);
			SearchRow.Add(Search, 1, 0);

			this.Add(new FormInputBox { Content = SearchRow });

			VerticalStackLayout OptionList = new();

			foreach (FormOptionItem Option in Options)
			{
				if (OptionList.Count > 0)
				{
					BoxView Line = new() { HeightRequest = 1, InputTransparent = true };
					Line.SetDynamicResource(BoxView.ColorProperty, "SurfaceDividerWL");
					OptionList.Add(Line);
				}

				OptionList.Add(this.CreateOptionRow(Option));
			}

			Border Card = new()
			{
				Padding = new Thickness(0),
				StrokeShape = KitShapes.Rounded("CardCornerRadius"),
				Content = OptionList
			};
			Card.SetDynamicResource(Border.StrokeProperty, "SurfaceDividerWL");
			Card.SetDynamicResource(Border.StrokeThicknessProperty, "ThinStrokeThickness");
			Card.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceBackgroundWL");
			this.Add(Card);

			this.noMatches = CreateText(FormTexts.Get(nameof(AppResources.FormNoOptionsMatch)), "FontSizeMd", true);
			this.noMatches.IsVisible = false;
			this.noMatches.AutomationId = AutomationIds.LabelFormsOptionsEmpty;
			ScreenReader.SetAnnouncesChanges(this.noMatches, true);
			this.Add(this.noMatches);

			if (Several)
			{
				TextButton Done = CreateButton(FormTexts.Get(nameof(AppResources.FormDone)), "FilledTextButton", new AsyncRelayCommand(this.DoneAsync));
				Done.HorizontalOptions = LayoutOptions.Fill;
				Done.AutomationId = AutomationIds.ButtonFormsOptionsDone;
				this.Add(Done);
			}
		}

		/// <summary>
		/// Lets the user choose one option.
		/// </summary>
		/// <param name="Title">The sheet's title: the question's label.</param>
		/// <param name="Options">The options.</param>
		/// <param name="Selected">The value chosen now, or null.</param>
		/// <returns>The value chosen, or null when the sheet was closed without a choice.</returns>
		public static async Task<string?> PickOneAsync(string Title, IReadOnlyList<FormOptionItem> Options, string? Selected)
		{
			string[] Initial = Selected is null ? [] : [Selected];
			FormOptionSheet Sheet = new(Title, Options, Initial, false);
			await ShowSheetAsync(Sheet);
			return Sheet.picked;
		}

		/// <summary>
		/// Lets the user choose several options.
		/// </summary>
		/// <param name="Title">The sheet's title: the question's label.</param>
		/// <param name="Options">The options.</param>
		/// <param name="Selected">The values chosen now.</param>
		/// <returns>The values chosen, or null when the sheet was closed without Done.</returns>
		public static async Task<IReadOnlyCollection<string>?> PickSeveralAsync(string Title, IReadOnlyList<FormOptionItem> Options,
			IReadOnlyCollection<string> Selected)
		{
			FormOptionSheet Sheet = new(Title, Options, Selected, true);
			await ShowSheetAsync(Sheet);
			return Sheet.done ? Sheet.chosen : null;
		}

		private View CreateOptionRow(FormOptionItem Option)
		{
			// Several choices get a rounded box; one choice gets a ring.
			IShape Outline;

			if (this.several)
				Outline = KitShapes.Rounded("SmallCornerRadius");
			else
				Outline = new Ellipse();

			Border Mark = new()
			{
				WidthRequest = 24,
				HeightRequest = 24,
				Padding = new Thickness(0),
				VerticalOptions = LayoutOptions.Center,
				StrokeShape = Outline,
				InputTransparent = true
			};
			Mark.SetDynamicResource(Border.StrokeThicknessProperty, "MediumStrokeThickness");

			// Several choices get a check mark in a filled box; one choice gets a dot in a ring.
			View Indicator;

			if (this.several)
				Indicator = CreateIcon(KitIcons.Check, "ButtonAccessPrimaryContentWL", 16);
			else
			{
				Ellipse Dot = new()
				{
					WidthRequest = 12,
					HeightRequest = 12,
					HorizontalOptions = LayoutOptions.Center,
					VerticalOptions = LayoutOptions.Center,
					InputTransparent = true
				};
				Dot.SetDynamicResource(Shape.FillProperty, "ButtonAccessPrimarybgWL");
				Indicator = Dot;
			}

			Mark.Content = Indicator;

			Label Name = CreateText(Option.Label, "FontSizeLg", false);
			Name.VerticalOptions = LayoutOptions.Center;

			Grid Row = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star)
				},
				ColumnSpacing = 12,
				Padding = new Thickness(16, 12),
				MinimumHeightRequest = 48,
				InputTransparent = true
			};
			Row.Add(Mark, 0, 0);
			Row.Add(Name, 1, 0);

			// The tap goes through a command, which the button keeps; the button keeps only weak references to Clicked handlers.
			TemplatedButton Button = new()
			{
				Content = Row,
				Command = new AsyncRelayCommand(() => this.ChooseAsync(Option))
			};

			if (Option.AutomationKey.Length > 0)
				Button.AutomationId = AutomationIds.ForKey(AutomationIds.ItemFormsOptionsOption, Option.AutomationKey);

			this.rows.Add((Option, Button, Mark, Indicator));
			this.ShowMark(Option, Button, Mark, Indicator);

			return Button;
		}

		private async Task ChooseAsync(FormOptionItem Option)
		{
			if (!this.several)
			{
				this.picked = Option.Value;
				await this.CloseAsync();
				return;
			}

			if (!this.chosen.Remove(Option.Value))
				this.chosen.Add(Option.Value);

			foreach ((FormOptionItem Item, View Row, Border Mark, View Indicator) in this.rows)
			{
				if (ReferenceEquals(Item, Option))
					this.ShowMark(Item, Row, Mark, Indicator);
			}
		}

		private async Task DoneAsync()
		{
			this.done = true;
			await this.CloseAsync();
		}

		private void ShowMark(FormOptionItem Option, View Row, Border Mark, View Indicator)
		{
			bool Selected = this.chosen.Contains(Option.Value);

			Indicator.IsVisible = Selected;

			if (Selected)
				Mark.SetDynamicResource(Border.StrokeProperty, "ButtonAccessPrimarybgWL");
			else
				Mark.SetDynamicResource(Border.StrokeProperty, "ContentSecondaryWL");

			if (this.several && Selected)
				Mark.SetDynamicResource(VisualElement.BackgroundColorProperty, "ButtonAccessPrimarybgWL");
			else
				Mark.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceBackgroundWL");

			SemanticProperties.SetDescription(Row, FormTexts.Format(
				Selected ? nameof(AppResources.FormOptionSelected) : nameof(AppResources.FormOptionNotSelected), Option.Label));
		}

		private void Search_TextChanged(object? Sender, TextChangedEventArgs Args)
		{
			string? Query = Args.NewTextValue;
			bool Any = false;

			foreach ((FormOptionItem Option, View Row, Border _, View _) in this.rows)
			{
				bool Shown = FormListDisplay.MatchesLabel(Option.Label, Query, LocalizationManager.Current.CurrentCulture);
				Row.IsVisible = Shown;
				Any |= Shown;
			}

			this.noMatches.IsVisible = !Any;
		}

		private static Microsoft.Maui.Controls.Shapes.Path CreateIcon(Geometry Data, string ColorKey, double Size)
		{
			Microsoft.Maui.Controls.Shapes.Path Icon = new()
			{
				Data = Data
			};
			Icon.SetDynamicResource(VisualElement.StyleProperty, "KitLineIcon");
			Icon.SetDynamicResource(Shape.StrokeProperty, ColorKey);
			LineIcon.Apply(Icon, Size);
			AutomationProperties.SetIsInAccessibleTree(Icon, false);
			return Icon;
		}
	}
}
