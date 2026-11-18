using Microsoft.Maui.Controls.Shapes;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// Draws a line icon from the app's design at another size than its 24 by 24 grid. Set <c>kit:LineIcon.Size</c> on a
	/// <see cref="Microsoft.Maui.Controls.Shapes.Path"/> that uses the <c>KitLineIcon</c> style.
	/// </summary>
	/// <remarks>
	/// The icon is scaled as a whole, so its position on the grid and the stroke width are kept. Stretching the path to its
	/// box instead would scale each icon by its own outline, and a chevron would be drawn larger than a plus.
	/// </remarks>
	public static class LineIcon
	{
		/// <summary>
		/// The size of the grid the icons are drawn on.
		/// </summary>
		public const double GridSize = 24;

		/// <summary>
		/// Identifies the attached property with the size an icon is drawn at.
		/// </summary>
		public static readonly BindableProperty SizeProperty = BindableProperty.CreateAttached(
			"Size",
			typeof(double),
			typeof(LineIcon),
			GridSize,
			propertyChanged: OnSizeChanged);

		/// <summary>
		/// Gets the size an icon is drawn at.
		/// </summary>
		/// <param name="View">The icon.</param>
		/// <returns>The width and height.</returns>
		public static double GetSize(BindableObject View)
		{
			return (double)View.GetValue(SizeProperty);
		}

		/// <summary>
		/// Sets the size an icon is drawn at.
		/// </summary>
		/// <param name="View">The icon.</param>
		/// <param name="Value">The width and height.</param>
		public static void SetSize(BindableObject View, double Value)
		{
			View.SetValue(SizeProperty, Value);
		}

		/// <summary>
		/// Sizes an icon and scales its drawing to match.
		/// </summary>
		/// <param name="Icon">The icon.</param>
		/// <param name="Size">The width and height.</param>
		public static void Apply(Microsoft.Maui.Controls.Shapes.Path Icon, double Size)
		{
			double Scale = Size / GridSize;

			Icon.WidthRequest = Size;
			Icon.HeightRequest = Size;
			Icon.RenderTransform = Scale == 1 ? null : new ScaleTransform(Scale, Scale);
		}

		private static void OnSizeChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			if (Bindable is Microsoft.Maui.Controls.Shapes.Path Icon)
				Apply(Icon, (double)NewValue);
		}
	}
}
