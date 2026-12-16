using Mapsui.Tiling;
using Mapsui.Tiling.Layers;

namespace NeuroAccessMaui.UI.Controls.Geo
{
	/// <summary>
	/// Makes the OpenStreetMap tile layer every map in the app uses, sending the app's own User-Agent with each tile
	/// request, as OpenStreetMap's tile usage policy requires.
	/// </summary>
	/// <remarks>
	/// Mapsui's default User-Agent doesn't reach the server on Android, where the phone's own default is sent instead and
	/// OpenStreetMap answers with an "Access blocked" tile. A User-Agent passed in explicitly does reach it. The layer's own
	/// credit, which Mapsui would draw in the map's corner, is hidden: every map shows <see cref="MapCredit"/> instead, so
	/// it has exactly one.
	/// </remarks>
	public static class MapTiles
	{
		private static string? userAgent;

		/// <summary>
		/// The User-Agent sent with map tile requests, from <see cref="MapTileRules.UserAgentFor"/>.
		/// </summary>
		public static string UserAgent => userAgent ??= MapTileRules.UserAgentFor(AppInfo.VersionString);

		/// <summary>
		/// Makes a new OpenStreetMap tile layer for a map, without Mapsui's credit. The map must show a
		/// <see cref="MapCredit"/>.
		/// </summary>
		/// <returns>The layer.</returns>
		public static TileLayer CreateLayer()
		{
			TileLayer Layer = OpenStreetMap.CreateTileLayer(UserAgent);
			Layer.Attribution.Enabled = false;

			return Layer;
		}
	}
}
