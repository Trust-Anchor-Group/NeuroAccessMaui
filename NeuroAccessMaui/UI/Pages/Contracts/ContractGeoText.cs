using System.Globalization;

namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// Writes and reads the coordinates of a place in a contract, as the map sheet shows them, copies them and shares them:
	/// degrees with a full stop for decimals, latitude first, such as "59.3326, 18.0649". The same in every language, so
	/// other apps can read what is copied or shared.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class ContractGeoText
	{
		/// <summary>
		/// How many decimals the coordinates keep: six, which is about ten centimetres.
		/// </summary>
		private const int decimals = 6;

		/// <summary>
		/// The format of one coordinate: up to six decimals, without zeros at the end.
		/// </summary>
		private const string degreesFormat = "0.######";

		/// <summary>
		/// What separates the latitude from the longitude.
		/// </summary>
		private const string separator = ", ";

		/// <summary>
		/// How far in the OpenStreetMap link zooms.
		/// </summary>
		private const int linkZoom = 16;

		/// <summary>
		/// Writes the coordinates of a place, such as "59.3326, 18.0649".
		/// </summary>
		/// <param name="Latitude">Degrees north, or south when negative.</param>
		/// <param name="Longitude">Degrees east, or west when negative.</param>
		/// <returns>The coordinates.</returns>
		public static string FormatCoordinates(double Latitude, double Longitude)
		{
			return FormatDegrees(Latitude) + separator + FormatDegrees(Longitude);
		}

		/// <summary>
		/// Reads coordinates written by <see cref="FormatCoordinates"/>.
		/// </summary>
		/// <param name="Text">The coordinates, or null.</param>
		/// <param name="Latitude">Degrees north, or south when negative.</param>
		/// <param name="Longitude">Degrees east, or west when negative.</param>
		/// <returns>If the text is a latitude and a longitude within their ranges.</returns>
		public static bool TryParseCoordinates(string? Text, out double Latitude, out double Longitude)
		{
			Latitude = 0;
			Longitude = 0;

			if (string.IsNullOrWhiteSpace(Text))
				return false;

			string[] Parts = Text.Split(',');
			if (Parts.Length != 2)
				return false;

			if (!double.TryParse(Parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double ParsedLatitude) ||
				!double.TryParse(Parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double ParsedLongitude))
			{
				return false;
			}

			if (ParsedLatitude is < -90 or > 90 || ParsedLongitude is < -180 or > 180)
				return false;

			Latitude = ParsedLatitude;
			Longitude = ParsedLongitude;
			return true;
		}

		/// <summary>
		/// Makes the link that shows a place on OpenStreetMap, with a marker on it, for sharing.
		/// </summary>
		/// <param name="Latitude">Degrees north, or south when negative.</param>
		/// <param name="Longitude">Degrees east, or west when negative.</param>
		/// <returns>The link.</returns>
		public static string OpenStreetMapLink(double Latitude, double Longitude)
		{
			string Lat = FormatDegrees(Latitude);
			string Lon = FormatDegrees(Longitude);
			string Zoom = linkZoom.ToString(CultureInfo.InvariantCulture);

			return "https://www.openstreetmap.org/?mlat=" + Lat + "&mlon=" + Lon + "#map=" + Zoom + "/" + Lat + "/" + Lon;
		}

		/// <summary>
		/// Writes one coordinate with up to six decimals. A value that rounds to zero is written as "0", never "-0".
		/// </summary>
		/// <param name="Degrees">The coordinate.</param>
		/// <returns>The text.</returns>
		private static string FormatDegrees(double Degrees)
		{
			double Rounded = Math.Round(Degrees, decimals, MidpointRounding.AwayFromZero);
			if (Rounded == 0)
				Rounded = 0;

			return Rounded.ToString(degreesFormat, CultureInfo.InvariantCulture);
		}
	}
}
