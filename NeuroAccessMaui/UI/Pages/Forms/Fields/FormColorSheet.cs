using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Forms.Rules;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// The colour sheet of a colour answer: a large swatch, the colour code to type, and sliders for red, green, blue and, for
	/// a colour with opacity, opacity. Done keeps the colour.
	/// </summary>
	public sealed class FormColorSheet : BottomSheetPopup
	{
		private readonly bool hasAlpha;
		private readonly Border swatch;
		private readonly Entry code;
		private readonly Slider red;
		private readonly Slider green;
		private readonly Slider blue;
		private readonly Slider? alpha;
		private readonly Label problem;
		private string? picked;
		private bool updating;

		private FormColorSheet(string Title, string Hex, bool HasAlpha)
		{
			this.hasAlpha = HasAlpha;
			this.AutomationId = AutomationIds.PopupFormsColor;

			this.Add(this.CreateHeader(Title, null));

			this.swatch = new Border
			{
				MinimumHeightRequest = 64,
				StrokeShape = KitShapes.Rounded("TileCornerRadius"),
				InputTransparent = true
			};
			this.swatch.SetDynamicResource(Border.StrokeProperty, "SurfaceDividerWL");
			this.swatch.SetDynamicResource(Border.StrokeThicknessProperty, "ThinStrokeThickness");
			AutomationProperties.SetIsInAccessibleTree(this.swatch, false);
			this.Add(this.swatch);

			Label Hash = CreateText("#", "FontSizeLg", true);
			Hash.VerticalOptions = LayoutOptions.Center;
			AutomationProperties.SetIsInAccessibleTree(Hash, false);

			this.code = new Entry
			{
				VerticalOptions = LayoutOptions.Center,
				FontFamily = "HaasGroteskRegular",
				MaxLength = HasAlpha ? 8 : 6,
				Keyboard = Keyboard.Plain,
				IsTextPredictionEnabled = false,
				IsSpellCheckEnabled = false
			};
			this.code.SetDynamicResource(Entry.FontSizeProperty, "FontSizeLg");
			this.code.SetDynamicResource(Entry.TextColorProperty, "ContentPrimaryWL");
			this.code.AutomationId = AutomationIds.InputFormsColorCode;
			SemanticProperties.SetDescription(this.code, FormTexts.Get(nameof(AppResources.FormColorCode)));
			this.code.TextChanged += this.Code_TextChanged;

			Grid CodeRow = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star)
				},
				ColumnSpacing = 4
			};
			CodeRow.Add(Hash, 0, 0);
			CodeRow.Add(this.code, 1, 0);

			VerticalStackLayout CodeField = new()
			{
				Spacing = 4,
				Children =
				{
					CreateText(FormTexts.Get(nameof(AppResources.FormColorCode)), "FontSizeSm", true),
					new FormInputBox { Content = CodeRow }
				}
			};
			this.Add(CodeField);

			this.problem = CreateText(FormTexts.Get(HasAlpha ? nameof(AppResources.FormErrorColorAlpha) : nameof(AppResources.FormErrorColor)),
				"FontSizeSm", false);
			this.problem.SetDynamicResource(Label.TextColorProperty, "TnPDangerContentWL");
			this.problem.IsVisible = false;
			ScreenReader.SetAnnouncesChanges(this.problem, true);
			this.Add(this.problem);

			this.red = this.AddSlider(nameof(AppResources.FormColorRed));
			this.red.AutomationId = AutomationIds.InputFormsColorRed;

			this.green = this.AddSlider(nameof(AppResources.FormColorGreen));
			this.green.AutomationId = AutomationIds.InputFormsColorGreen;

			this.blue = this.AddSlider(nameof(AppResources.FormColorBlue));
			this.blue.AutomationId = AutomationIds.InputFormsColorBlue;

			if (HasAlpha)
			{
				this.alpha = this.AddSlider(nameof(AppResources.FormColorOpacity));
				this.alpha.AutomationId = AutomationIds.InputFormsColorOpacity;
			}

			TextButton Done = CreateButton(FormTexts.Get(nameof(AppResources.FormDone)), "FilledTextButton", new AsyncRelayCommand(this.DoneAsync));
			Done.HorizontalOptions = LayoutOptions.Fill;
			Done.AutomationId = AutomationIds.ButtonFormsColorDone;
			this.Add(Done);

			if (!FormColor.TryParse(Hex, HasAlpha, out FormColor Start))
				Start = new FormColor(128, 128, 128, 255);

			this.Show(Start, true);
		}

		/// <summary>
		/// Lets the user pick a colour.
		/// </summary>
		/// <param name="Title">The sheet's title: the question's label.</param>
		/// <param name="Hex">The colour code now, without a #, or an empty string.</param>
		/// <param name="HasAlpha">If the colour has opacity.</param>
		/// <returns>The colour code picked, upper case and without a #, or null when the sheet was closed without Done.</returns>
		public static async Task<string?> PickAsync(string Title, string Hex, bool HasAlpha)
		{
			FormColorSheet Sheet = new(Title, Hex, HasAlpha);
			await ShowSheetAsync(Sheet);
			return Sheet.picked;
		}

		private Slider AddSlider(string NameKey)
		{
			string Name = FormTexts.Get(NameKey);

			Slider Bar = new()
			{
				Minimum = 0,
				Maximum = 255,
				MinimumHeightRequest = 48
			};
			Bar.SetDynamicResource(Slider.MinimumTrackColorProperty, "ButtonAccessPrimarybgWL");
			Bar.SetDynamicResource(Slider.MaximumTrackColorProperty, "SurfaceDividerWL");
			Bar.SetDynamicResource(Slider.ThumbColorProperty, "ButtonAccessPrimarybgWL");
			SemanticProperties.SetDescription(Bar, Name);
			Bar.ValueChanged += this.Slider_ValueChanged;

			this.Add(new VerticalStackLayout
			{
				Spacing = 0,
				Children =
				{
					CreateText(Name, "FontSizeSm", true),
					Bar
				}
			});

			return Bar;
		}

		private void Show(FormColor Value, bool UpdateCode)
		{
			this.updating = true;

			try
			{
				this.red.Value = Value.Red;
				this.green.Value = Value.Green;
				this.blue.Value = Value.Blue;

				if (this.alpha is not null)
					this.alpha.Value = Value.Alpha;

				if (UpdateCode)
					this.code.Text = Value.ToHex(this.hasAlpha);

				this.swatch.BackgroundColor = Color.FromRgba(Value.Red, Value.Green, Value.Blue, this.hasAlpha ? Value.Alpha : 255);
				this.problem.IsVisible = false;
			}
			finally
			{
				this.updating = false;
			}
		}

		private FormColor FromSliders()
		{
			return new FormColor(ToByte(this.red.Value), ToByte(this.green.Value), ToByte(this.blue.Value),
				this.alpha is null ? (byte)255 : ToByte(this.alpha.Value));
		}

		private void Slider_ValueChanged(object? Sender, ValueChangedEventArgs Args)
		{
			if (!this.updating)
				this.Show(this.FromSliders(), true);
		}

		private void Code_TextChanged(object? Sender, TextChangedEventArgs Args)
		{
			if (this.updating)
				return;

			if (FormColor.TryParse(Args.NewTextValue, this.hasAlpha, out FormColor Typed))
				this.Show(Typed, false);
			else
				this.problem.IsVisible = !string.IsNullOrEmpty(Args.NewTextValue);
		}

		private async Task DoneAsync()
		{
			if (!FormColor.TryParse(this.code.Text, this.hasAlpha, out FormColor Typed))
			{
				this.problem.IsVisible = true;
				return;
			}

			this.picked = Typed.ToHex(this.hasAlpha);
			await this.CloseAsync();
		}

		private static byte ToByte(double Value)
		{
			return (byte)Math.Clamp((int)Math.Round(Value, MidpointRounding.AwayFromZero), 0, 255);
		}
	}
}
