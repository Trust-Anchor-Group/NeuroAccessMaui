using System.ComponentModel;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Controls.Tabs;
using NeuroAccessMaui.UI.Controls.Xml.Model;

namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// Draws an <see cref="XmlValueItem"/>, its binding context: the label on the left and the value on the right, or the
	/// value under the label, aligned to the start, when it doesn't fit beside it, when it is long, or with large text. The
	/// lines under the value follow it. A long value shows two lines and "Show all". Binary data is a chip with its size, a
	/// value taken from the contract has a teal mark, and a person who signed is underlined in blue. A value that holds a
	/// picture shows a small picture under its label, on the plate it stands out best on, or binary data when the picture
	/// can't be shown.
	/// </summary>
	public class XmlValueRow : ContentView
	{
		/// <summary>
		/// The text size, as a multiple of the normal size, from which values always go under their labels.
		/// </summary>
		private const double stackFromScale = 1.3;

		/// <summary>
		/// The share of the row the value takes beside its label.
		/// </summary>
		private const double valueShare = 0.6;

		/// <summary>
		/// A space that doesn't break, around a tinted mark, so its tint reaches past the text.
		/// </summary>
		private const string pad = " ";

		/// <summary>
		/// The key of the width of the box a small picture is drawn in.
		/// </summary>
		private const string pictureWidthKey = "XmlPictureWidth";

		/// <summary>
		/// The key of the height of the box a small picture is drawn in.
		/// </summary>
		private const string pictureHeightKey = "XmlPictureHeight";

		private readonly Label titleLabel;
		private readonly Label valueLabel;
		private readonly Border chip;
		private readonly Label chipLabel;
		private readonly Label captionsLabel;
		private readonly Label showAllLabel;
		private readonly Border pictureFrame;
		private readonly Image pictureImage;
		private readonly Grid line;
		private XmlValueItem? item;
		private bool stacked;

		/// <summary>
		/// Creates the view of a value.
		/// </summary>
		public XmlValueRow()
		{
			this.titleLabel = new Label
			{
				FontFamily = "HaasGroteskRegular",
				VerticalOptions = LayoutOptions.Center,
				LineBreakMode = LineBreakMode.WordWrap
			};
			this.titleLabel.SetDynamicResource(Label.FontSizeProperty, "FontSizeSm");
			this.titleLabel.SetDynamicResource(Label.TextColorProperty, "ContentSecondaryWL");

			this.valueLabel = new Label
			{
				VerticalOptions = LayoutOptions.Center,
				LineBreakMode = LineBreakMode.WordWrap
			};
			this.valueLabel.SetDynamicResource(Label.FontSizeProperty, "FontSizeMd");

			this.chipLabel = new Label
			{
				FontFamily = "HaasGroteskMedium",
				LineBreakMode = LineBreakMode.WordWrap
			};
			this.chipLabel.SetDynamicResource(Label.FontSizeProperty, "FontSizeCaption");
			this.chipLabel.SetDynamicResource(Label.TextColorProperty, TintKeys.Content(Tint.Grey));

			this.chip = new Border
			{
				Padding = new Thickness(8, 4),
				StrokeThickness = 0,
				VerticalOptions = LayoutOptions.Center,
				Content = this.chipLabel,
				IsVisible = false
			};
			this.chip.StrokeShape = KitShapes.Rounded("MediumCornerRadius");
			this.chip.SetDynamicResource(BackgroundColorProperty, TintKeys.Background(Tint.Grey));

			this.captionsLabel = new Label
			{
				FontFamily = "HaasGroteskRegular",
				LineBreakMode = LineBreakMode.WordWrap,
				IsVisible = false
			};
			this.captionsLabel.SetDynamicResource(Label.FontSizeProperty, "FontSizeXs");
			this.captionsLabel.SetDynamicResource(Label.TextColorProperty, "ContentSecondaryWL");

			this.showAllLabel = new Label
			{
				FontFamily = "SpaceGroteskSemiBold",
				MinimumHeightRequest = TemplatedButton.MinimumTouchSize,
				VerticalTextAlignment = TextAlignment.Center,
				HorizontalOptions = LayoutOptions.Start,
				IsVisible = false
			};
			this.showAllLabel.SetDynamicResource(Label.FontSizeProperty, "FontSizeSm");
			this.showAllLabel.SetDynamicResource(Label.TextColorProperty, "ContentAccessWL");
			this.pictureImage = new Image { Aspect = Aspect.AspectFit };

			this.pictureFrame = new Border
			{
				Padding = 0,
				StrokeThickness = 0,
				HorizontalOptions = LayoutOptions.Start,
				Content = this.pictureImage,
				IsVisible = false
			};
			this.pictureFrame.StrokeShape = KitShapes.Rounded("MediumCornerRadius");
			AutomationProperties.SetIsInAccessibleTree(this.pictureFrame, false);

			AutomationProperties.SetIsInAccessibleTree(this.showAllLabel, false);
			AutomationProperties.SetIsInAccessibleTree(this.titleLabel, false);
			AutomationProperties.SetIsInAccessibleTree(this.valueLabel, false);
			AutomationProperties.SetIsInAccessibleTree(this.chip, false);
			AutomationProperties.SetIsInAccessibleTree(this.captionsLabel, false);

			this.line = new Grid
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(new GridLength(1 - valueShare, GridUnitType.Star)),
					new ColumnDefinition(new GridLength(valueShare, GridUnitType.Star))
				},
				RowDefinitions =
				{
					new RowDefinition(GridLength.Auto),
					new RowDefinition(GridLength.Auto),
					new RowDefinition(GridLength.Auto),
					new RowDefinition(GridLength.Auto)
				},
				ColumnSpacing = 12,
				RowSpacing = 2,
				Padding = new Thickness(16, 12),
				MinimumHeightRequest = TemplatedButton.MinimumTouchSize,
				InputTransparent = true,
				CascadeInputTransparent = true
			};

			this.line.Add(this.titleLabel, 0, 0);
			this.line.Add(this.valueLabel, 1, 0);
			this.line.Add(this.chip, 1, 0);
			this.line.Add(this.pictureFrame, 1, 0);
			this.line.Add(this.captionsLabel, 1, 1);
			this.line.Add(this.showAllLabel, 0, 3);
			Grid.SetColumnSpan(this.showAllLabel, 2);

			this.Content = this.line;
			this.ApplyPlacement();
		}

		/// <inheritdoc/>
		protected override void OnBindingContextChanged()
		{
			base.OnBindingContextChanged();

			if (this.item is not null)
				this.item.PropertyChanged -= this.Item_PropertyChanged;

			this.item = this.BindingContext as XmlValueItem;

			if (this.item is not null)
				this.item.PropertyChanged += this.Item_PropertyChanged;

			this.ShowItem();
		}

		/// <inheritdoc/>
		protected override Size MeasureOverride(double WidthConstraint, double HeightConstraint)
		{
			// The value's place is decided before the row is measured, so the row measures the value at the width it gets.
			this.PlaceValue(WidthConstraint, false);
			return base.MeasureOverride(WidthConstraint, HeightConstraint);
		}

		/// <summary>
		/// Shows all of a long value, or two lines of it, when the row's value changes.
		/// </summary>
		private void Item_PropertyChanged(object? Sender, PropertyChangedEventArgs e)
		{
			if (e.PropertyName == nameof(XmlValueItem.IsExpanded))
			{
				this.ShowExpansion();
				this.InvalidateMeasure();
			}
			else if (e.PropertyName is nameof(XmlValueItem.Picture) or nameof(XmlValueItem.PictureFailed))
				this.ShowItem();
		}

		/// <summary>
		/// Shows the row's value: its label, the value drawn for its kind, the lines under it and "Show all".
		/// </summary>
		private void ShowItem()
		{
			XmlValueItem? Item = this.item;

			this.titleLabel.Text = Item?.Label;
			this.valueLabel.FormattedText = null;
			this.valueLabel.Text = null;
			this.valueLabel.TextDecorations = TextDecorations.None;
			this.valueLabel.FontFamily = "SpaceGroteskSemiBold";
			this.valueLabel.SetDynamicResource(Label.TextColorProperty, "ContentPrimaryWL");
			this.chip.IsVisible = false;
			this.pictureFrame.IsVisible = false;
			this.pictureImage.Source = null;
			this.valueLabel.IsVisible = true;

			if (Item is not null)
			{
				switch (Item.Kind)
				{
					case XmlValueKind.Binary:
						this.chipLabel.Text = Item.Text;
						this.chip.IsVisible = true;
						this.valueLabel.IsVisible = false;
						break;

					case XmlValueKind.Picture:
						this.ShowPicture(Item);
						break;

					case XmlValueKind.Parameter:
						Span Mark = new() { Text = pad + Item.Text + pad };
						Mark.SetDynamicResource(Span.BackgroundColorProperty, TintKeys.Background(Tint.Teal));
						Mark.SetDynamicResource(Span.TextColorProperty, TintKeys.Content(Tint.Teal));
						this.valueLabel.FormattedText = new FormattedString { Spans = { Mark } };
						break;

					case XmlValueKind.Role:
						this.valueLabel.Text = Item.Text;
						this.valueLabel.TextDecorations = TextDecorations.Underline;
						this.valueLabel.SetDynamicResource(Label.TextColorProperty, TintKeys.Content(Tint.Blue));
						break;

					case XmlValueKind.Link:
						this.valueLabel.Text = Item.Text;
						this.valueLabel.FontFamily = "HaasGroteskMedium";
						this.valueLabel.TextDecorations = TextDecorations.Underline;
						this.valueLabel.SetDynamicResource(Label.TextColorProperty, "ContentAccessWL");
						break;

					case XmlValueKind.RoleWaiting:
						this.valueLabel.Text = Item.Text;
						this.valueLabel.FontFamily = "HaasGroteskMedium";
						this.valueLabel.SetDynamicResource(Label.TextColorProperty, "ContentSecondaryWL");
						break;

					default:
						this.valueLabel.Text = Item.Text;
						break;
				}
			}

			this.captionsLabel.Text = Item?.CaptionsText;
			this.captionsLabel.IsVisible = Item?.HasCaptions ?? false;
			this.showAllLabel.IsVisible = Item?.CanExpand ?? false;
			this.ShowExpansion();

			// The place is decided again for the new value, and once more when the row is measured.
			this.PlaceValue(this.Width, true);
			this.InvalidateMeasure();
		}

		/// <summary>
		/// Shows the small picture of a value that holds a picture, fitted in its box on its plate; a grey box of the box's
		/// height while the picture is read, which starts the reading; or binary data when the picture can't be shown.
		/// </summary>
		/// <param name="Item">The value's row.</param>
		private void ShowPicture(XmlValueItem Item)
		{
			this.valueLabel.IsVisible = false;

			if (Item.PictureFailed)
			{
				this.chipLabel.Text = Item.Text;
				this.chip.IsVisible = true;
				return;
			}

			int BoxWidth = (int)ResourceSize(pictureWidthKey);
			int BoxHeight = (int)ResourceSize(pictureHeightKey);

			if (Item.Picture is XmlPicture Picture)
			{
				(int Width, int Height) = XmlPictures.Fit(Picture.Width, Picture.Height, BoxWidth, BoxHeight);

				this.pictureImage.Source = Picture.Source;
				this.pictureFrame.WidthRequest = Width;
				this.pictureFrame.HeightRequest = Height;
				this.pictureFrame.SetDynamicResource(BackgroundColorProperty, PlateKey(Picture.Plate));
			}
			else
			{
				this.pictureFrame.WidthRequest = BoxHeight;
				this.pictureFrame.HeightRequest = BoxHeight;
				this.pictureFrame.SetDynamicResource(BackgroundColorProperty, TintKeys.Background(Tint.Grey));
				_ = Item.Owner.LoadPictureAsync(Item, BoxWidth, BoxHeight);
			}

			this.pictureFrame.IsVisible = true;
		}

		/// <summary>
		/// Gets the theme key of the colour of the plate a picture stands out best on.
		/// </summary>
		/// <param name="Plate">The plate.</param>
		/// <returns>The key.</returns>
		private static string PlateKey(LogoPlate Plate)
		{
			return Plate switch
			{
				LogoPlate.Dark => "LogoPlateDarkWL",
				LogoPlate.Light => "LogoPlateLightWL",
				_ => TintKeys.Background(Tint.Grey)
			};
		}

		/// <summary>
		/// Gets a size from the app's resources.
		/// </summary>
		/// <param name="Key">The size's key.</param>
		/// <returns>The size, or 0 when the app has no such size.</returns>
		private static double ResourceSize(string Key)
		{
			return Application.Current?.Resources.TryGetValue(Key, out object? Value) == true && Value is double Size ? Size : 0;
		}

		/// <summary>
		/// Shows two lines of a long value and "Show all", or all of it and "Show less".
		/// </summary>
		private void ShowExpansion()
		{
			bool Clamped = this.item is not null && this.item.CanExpand && !this.item.IsExpanded;

			this.valueLabel.MaxLines = Clamped ? 2 : -1;
			this.valueLabel.LineBreakMode = Clamped ? LineBreakMode.TailTruncation : LineBreakMode.WordWrap;
			this.showAllLabel.Text = this.item?.ShowAllText;
		}

		/// <summary>
		/// Decides if the value goes beside its label or under it: under it with large text, for a long value, and when the
		/// value on one line is wider than its share of the row.
		/// </summary>
		/// <param name="RowWidth">The width the row gets.</param>
		/// <param name="Always">If the place is applied even when it hasn't changed, for a new value.</param>
		private void PlaceValue(double RowWidth, bool Always)
		{
			bool Stacked;

			if (this.item is null)
				Stacked = false;
			else if (this.item.CanExpand || this.item.Kind == XmlValueKind.Picture || TabTextScale.SystemScale() >= stackFromScale)
				Stacked = true;
			else if (double.IsInfinity(RowWidth) || RowWidth <= 0 || this.valueLabel.Handler is null)
				Stacked = !Always && this.stacked;
			else
			{
				View Shown = this.chip.IsVisible ? this.chip : this.valueLabel;
				double OneLine = Shown.Measure(double.PositiveInfinity, double.PositiveInfinity).Width;
				double Room = (RowWidth - this.line.Padding.HorizontalThickness - this.line.ColumnSpacing) * valueShare;
				Stacked = OneLine > Room;
			}

			if (Stacked == this.stacked && !Always)
				return;

			this.stacked = Stacked;
			this.ApplyPlacement();
		}

		/// <summary>
		/// Puts the value and the lines under it beside the label, aligned to the end, or under it across the row, aligned to
		/// the start.
		/// </summary>
		private void ApplyPlacement()
		{
			bool Stacked = this.stacked;
			TextAlignment Alignment = Stacked ? TextAlignment.Start : TextAlignment.End;
			LayoutOptions Options = Stacked ? LayoutOptions.Start : LayoutOptions.End;

			Grid.SetColumnSpan(this.titleLabel, Stacked ? 2 : 1);

			foreach (View Value in new View[] { this.valueLabel, this.chip, this.pictureFrame })
			{
				Grid.SetRow(Value, Stacked ? 1 : 0);
				Grid.SetColumn(Value, Stacked ? 0 : 1);
				Grid.SetColumnSpan(Value, Stacked ? 2 : 1);
				Value.HorizontalOptions = Options;
			}

			Grid.SetRow(this.captionsLabel, Stacked ? 2 : 1);
			Grid.SetColumn(this.captionsLabel, Stacked ? 0 : 1);
			Grid.SetColumnSpan(this.captionsLabel, Stacked ? 2 : 1);

			this.valueLabel.HorizontalTextAlignment = Alignment;
			this.captionsLabel.HorizontalTextAlignment = Alignment;
			this.captionsLabel.HorizontalOptions = LayoutOptions.Fill;
		}
	}
}
