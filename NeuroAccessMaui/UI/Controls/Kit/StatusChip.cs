using System.ComponentModel;
using Microsoft.Maui.Controls.Shapes;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// A small pill that says a status in words, such as "Verified" or "Being checked", on a tint. Status is never shown by
	/// colour alone, so the chip always has text.
	/// </summary>
	public class StatusChip : Border
	{
		/// <summary>
		/// Identifies the <see cref="Text"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TextProperty = BindableProperty.Create(
			nameof(Text),
			typeof(string),
			typeof(StatusChip),
			string.Empty,
			propertyChanged: OnTextChanged);

		/// <summary>
		/// Identifies the <see cref="Tint"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TintProperty = BindableProperty.Create(
			nameof(Tint),
			typeof(Tint),
			typeof(StatusChip),
			Tint.Teal,
			propertyChanged: OnTintChanged);

		/// <summary>
		/// Identifies the <see cref="Icon"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IconProperty = BindableProperty.Create(
			nameof(Icon),
			typeof(Geometry),
			typeof(StatusChip),
			null,
			propertyChanged: OnIconChanged);

		private readonly Label label;
		private readonly Microsoft.Maui.Controls.Shapes.Path iconPath;
		private readonly Grid layout;

		/// <summary>
		/// Creates a status chip.
		/// </summary>
		public StatusChip()
		{
			this.HorizontalOptions = LayoutOptions.Start;
			this.VerticalOptions = LayoutOptions.Center;
			this.MinimumHeightRequest = 24;
			this.Padding = new Thickness(10, 2);
			this.StrokeThickness = 0;
			this.StrokeShape = KitShapes.Rounded("TileCornerRadius");

			this.label = new Label
			{
				FontFamily = "HaasGroteskMedium",
				VerticalOptions = LayoutOptions.Center,
				LineBreakMode = LineBreakMode.WordWrap
			};
			this.label.SetDynamicResource(Label.FontSizeProperty, "FontSizeCaption");

			this.iconPath = new Microsoft.Maui.Controls.Shapes.Path
			{
				IsVisible = false
			};
			this.iconPath.SetDynamicResource(StyleProperty, "KitLineIcon");
			LineIcon.Apply(this.iconPath, 14);

			// A grid, unlike a horizontal stack, gives the text the width that is left, so a long state wraps with large text.
			// It does not fill, so its star column shrinks to the text and the chip stays as wide as its words.
			this.layout = new Grid
			{
				HorizontalOptions = LayoutOptions.Start,
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star)
				},
				ColumnSpacing = 0
			};
			this.layout.Add(this.iconPath, 0, 0);
			this.layout.Add(this.label, 1, 0);
			this.Content = this.layout;

			this.ApplyTint();
		}

		/// <summary>
		/// The status, in words.
		/// </summary>
		public string Text
		{
			get => (string)this.GetValue(TextProperty);
			set => this.SetValue(TextProperty, value);
		}

		/// <summary>
		/// The colour family: teal for verified, orange for being checked, blue for preview, grey for neutral and red for
		/// problems.
		/// </summary>
		public Tint Tint
		{
			get => (Tint)this.GetValue(TintProperty);
			set => this.SetValue(TintProperty, value);
		}

		/// <summary>
		/// An optional small icon before the text, in SVG path syntax on a 24 by 24 grid.
		/// </summary>
		[TypeConverter(typeof(PathGeometryConverter))]
		public Geometry? Icon
		{
			get => (Geometry?)this.GetValue(IconProperty);
			set => this.SetValue(IconProperty, value);
		}

		private static void OnTextChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((StatusChip)Bindable).label.Text = NewValue as string;
		}

		private static void OnTintChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((StatusChip)Bindable).ApplyTint();
		}

		private static void OnIconChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			StatusChip Chip = (StatusChip)Bindable;
			Chip.iconPath.Data = NewValue as Geometry;
			Chip.iconPath.IsVisible = NewValue is not null;
			Chip.layout.ColumnSpacing = NewValue is null ? 0 : 4;
		}

		/// <summary>
		/// Colours the chip from the theme, so it follows light and dark mode and operator branding.
		/// </summary>
		private void ApplyTint()
		{
			this.SetDynamicResource(BackgroundColorProperty, TintKeys.Background(this.Tint));
			this.label.SetDynamicResource(Label.TextColorProperty, TintKeys.Content(this.Tint));
			this.iconPath.SetDynamicResource(Shape.StrokeProperty, TintKeys.Content(this.Tint));
		}
	}
}
