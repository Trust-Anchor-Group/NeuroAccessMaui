using Microsoft.Maui.Controls.Shapes;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// Makes the rounded shapes of the shared controls, with corner radii from the theme's radius tokens in Styles.xaml,
	/// such as <c>CardCornerRadius</c>.
	/// </summary>
	public static class KitShapes
	{
		/// <summary>
		/// A rounded rectangle whose corner radius follows a radius token.
		/// </summary>
		/// <param name="RadiusKey">The token, such as <c>ButtonCornerRadius</c>.</param>
		/// <returns>The shape.</returns>
		public static RoundRectangle Rounded(string RadiusKey)
		{
			RoundRectangle Shape = new();
			Shape.SetDynamicResource(RoundRectangle.CornerRadiusProperty, RadiusKey);
			return Shape;
		}

		/// <summary>
		/// The value of a radius token.
		/// </summary>
		/// <param name="RadiusKey">The token, such as <c>SheetCornerRadius</c>.</param>
		/// <returns>The radius, or zero if the token is missing.</returns>
		public static double Radius(string RadiusKey)
		{
			return AppStyles.TryGetResource<double>(RadiusKey);
		}
	}
}
