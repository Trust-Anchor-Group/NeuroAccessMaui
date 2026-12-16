using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Controls.Geo
{
	/// <summary>
	/// The "© OpenStreetMap contributors" credit in the bottom right corner of a map, as OpenStreetMap's licence requires.
	/// It is the map's only credit: <see cref="MapTiles"/> hides the one Mapsui would draw, which can't follow the app's
	/// language or theme.
	/// </summary>
	public class MapCredit : Label
	{
		/// <summary>
		/// Creates the credit.
		/// </summary>
		public MapCredit()
		{
			this.Text = ServiceRef.Localizer[nameof(AppResources.ThingMapAttribution)];
			this.FontFamily = "HaasGroteskRegular";
			this.Margin = new Thickness(8, 4);
			this.Padding = new Thickness(4, 0);
			this.HorizontalOptions = LayoutOptions.End;
			this.VerticalOptions = LayoutOptions.End;
			this.InputTransparent = true;
			this.SetDynamicResource(FontSizeProperty, "FontSize2xs");
			this.SetDynamicResource(TextColorProperty, "ContentSecondaryWL");
			this.SetDynamicResource(BackgroundColorProperty, "SurfaceElevation1WL");
		}
	}
}
