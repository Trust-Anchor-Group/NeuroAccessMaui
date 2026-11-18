using System.ComponentModel;
using Microsoft.Maui.Controls.Shapes;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// A square icon button for a <see cref="PageHeader"/>, such as Back, Add or a menu. Give it a spoken name with
	/// <c>SemanticProperties.Description</c>, since it shows no text.
	/// </summary>
	public class HeaderButton : TemplatedButton
	{
		/// <summary>
		/// Identifies the <see cref="Icon"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IconProperty = BindableProperty.Create(
			nameof(Icon),
			typeof(Geometry),
			typeof(HeaderButton),
			null,
			propertyChanged: OnIconChanged);

		/// <summary>
		/// Identifies the <see cref="IsPrimary"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IsPrimaryProperty = BindableProperty.Create(
			nameof(IsPrimary),
			typeof(bool),
			typeof(HeaderButton),
			false,
			propertyChanged: OnIsPrimaryChanged);

		private readonly Border tile;
		private readonly Microsoft.Maui.Controls.Shapes.Path iconPath;

		/// <summary>
		/// Creates a header button.
		/// </summary>
		public HeaderButton()
		{
			this.VerticalOptions = LayoutOptions.Center;

			this.iconPath = new Microsoft.Maui.Controls.Shapes.Path();
			this.iconPath.SetDynamicResource(StyleProperty, "KitLineIcon");

			this.tile = new Border
			{
				MinimumHeightRequest = MinimumTouchSize,
				MinimumWidthRequest = MinimumTouchSize,
				StrokeThickness = 1,
				StrokeShape = new RoundRectangle { CornerRadius = 14 },
				InputTransparent = true,
				Content = this.iconPath
			};

			this.Content = this.tile;
			this.ApplyColors();
		}

		/// <summary>
		/// The icon, in SVG path syntax on a 24 by 24 grid, such as <c>M12 5v14M5 12h14</c> for a plus.
		/// </summary>
		[TypeConverter(typeof(PathGeometryConverter))]
		public Geometry? Icon
		{
			get => (Geometry?)this.GetValue(IconProperty);
			set => this.SetValue(IconProperty, value);
		}

		/// <summary>
		/// If the button is the page's main action, drawn in the app's main colour. A header has at most one.
		/// </summary>
		public bool IsPrimary
		{
			get => (bool)this.GetValue(IsPrimaryProperty);
			set => this.SetValue(IsPrimaryProperty, value);
		}

		private static void OnIconChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((HeaderButton)Bindable).iconPath.Data = NewValue as Geometry;
		}

		private static void OnIsPrimaryChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((HeaderButton)Bindable).ApplyColors();
		}

		/// <summary>
		/// Colours the tile and icon from the theme, so they follow light and dark mode and operator branding.
		/// </summary>
		private void ApplyColors()
		{
			if (this.IsPrimary)
			{
				this.tile.SetDynamicResource(BackgroundColorProperty, "ButtonAccessPrimarybgWL");
				this.tile.SetDynamicResource(Border.StrokeProperty, "ButtonAccessPrimarybgWL");
				this.iconPath.SetDynamicResource(Shape.StrokeProperty, "ButtonAccessPrimaryContentWL");
			}
			else
			{
				this.tile.SetDynamicResource(BackgroundColorProperty, "SurfaceElevation1WL");
				this.tile.SetDynamicResource(Border.StrokeProperty, "SurfaceDividerWL");
				this.iconPath.SetDynamicResource(Shape.StrokeProperty, "ContentPrimaryWL");
			}
		}
	}
}
