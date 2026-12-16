using System.Globalization;

namespace NeuroAccessMaui.UI.Pages.Things
{
	/// <summary>
	/// Where a thing is, built from the thing's own tags: an address in two lines, a short line for under its name, and its
	/// position on a map when the tags give one.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The tag names are those of the thing registry.
	/// </remarks>
	public sealed class ThingPlace
	{
		private const string streetTag = "STREET";
		private const string streetNumberTag = "STREETNR";
		private const string buildingTag = "BLD";
		private const string apartmentTag = "APT";
		private const string roomTag = "ROOM";
		private const string areaTag = "AREA";
		private const string cityTag = "CITY";
		private const string regionTag = "REGION";
		private const string countryTag = "COUNTRY";
		private const string latitudeTag = "LAT";
		private const string longitudeTag = "LON";
		private const string altitudeTag = "ALT";

		private static readonly HashSet<string> placeTags = new(StringComparer.OrdinalIgnoreCase)
		{
			streetTag, streetNumberTag, buildingTag, apartmentTag, roomTag, areaTag, cityTag, regionTag, countryTag,
			latitudeTag, longitudeTag, altitudeTag
		};

		/// <summary>
		/// Creates a place.
		/// </summary>
		/// <param name="AddressLine">The street, building, apartment and room, or empty.</param>
		/// <param name="AreaLine">The area, city, region and country, or empty.</param>
		/// <param name="ShortLine">The room and street, for under the thing's name, or empty.</param>
		/// <param name="Latitude">The latitude, if the tags give a valid position.</param>
		/// <param name="Longitude">The longitude, if the tags give a valid position.</param>
		private ThingPlace(string AddressLine, string AreaLine, string ShortLine, double? Latitude, double? Longitude)
		{
			this.AddressLine = AddressLine;
			this.AreaLine = AreaLine;
			this.ShortLine = ShortLine;
			this.Latitude = Latitude;
			this.Longitude = Longitude;
		}

		/// <summary>
		/// The street, building, apartment and room, such as "Storgatan 4, Floor 3, Living room", or empty.
		/// </summary>
		public string AddressLine { get; }

		/// <summary>
		/// The area, city, region and country, such as "Stockholm, Sweden", or empty.
		/// </summary>
		public string AreaLine { get; }

		/// <summary>
		/// The room and street, such as "Living room, Storgatan 4", for under the thing's name, or empty.
		/// </summary>
		public string ShortLine { get; }

		/// <summary>
		/// The latitude, in degrees, if the tags give a valid position.
		/// </summary>
		public double? Latitude { get; }

		/// <summary>
		/// The longitude, in degrees, if the tags give a valid position.
		/// </summary>
		public double? Longitude { get; }

		/// <summary>
		/// If the tags give a valid position, so the place can be shown on a map.
		/// </summary>
		public bool HasPosition => this.Latitude.HasValue && this.Longitude.HasValue;

		/// <summary>
		/// If the tags tell anything about where the thing is.
		/// </summary>
		public bool HasPlace => this.HasPosition || this.AddressLine.Length > 0 || this.AreaLine.Length > 0;

		/// <summary>
		/// Gets if a tag tells where the thing is, so the place shows it rather than the list of details.
		/// </summary>
		/// <param name="Name">The tag's name.</param>
		/// <returns>If it is a place tag.</returns>
		public static bool IsPlaceTag(string Name)
		{
			return placeTags.Contains(Name);
		}

		/// <summary>
		/// Builds the place from a thing's tags.
		/// </summary>
		/// <param name="Tags">The tags, as names and values. Names are compared ignoring case; the first value of a name counts.</param>
		/// <returns>The place.</returns>
		public static ThingPlace From(IEnumerable<KeyValuePair<string, string>> Tags)
		{
			Dictionary<string, string> Values = new(StringComparer.OrdinalIgnoreCase);

			foreach (KeyValuePair<string, string> Tag in Tags)
			{
				string Value = Tag.Value?.Trim() ?? string.Empty;
				if (Value.Length > 0 && !Values.ContainsKey(Tag.Key))
					Values[Tag.Key] = Value;
			}

			string Street = Join(" ", ValueOf(Values, streetTag), ValueOf(Values, streetNumberTag));
			string AddressLine = Join(", ", Street, ValueOf(Values, buildingTag), ValueOf(Values, apartmentTag), ValueOf(Values, roomTag));
			string AreaLine = Join(", ", ValueOf(Values, areaTag), ValueOf(Values, cityTag), ValueOf(Values, regionTag), ValueOf(Values, countryTag));
			string ShortLine = Join(", ", ValueOf(Values, roomTag), Street);

			if (ShortLine.Length == 0)
				ShortLine = Join(", ", ValueOf(Values, buildingTag), ValueOf(Values, cityTag));

			double? Latitude = CoordinateOf(ValueOf(Values, latitudeTag), 90);
			double? Longitude = CoordinateOf(ValueOf(Values, longitudeTag), 180);

			if (!Latitude.HasValue || !Longitude.HasValue)
			{
				Latitude = null;
				Longitude = null;
			}

			return new ThingPlace(AddressLine, AreaLine, ShortLine, Latitude, Longitude);
		}

		/// <summary>
		/// Reads a coordinate, written with the invariant culture as the registry stores it.
		/// </summary>
		/// <param name="Text">The coordinate, or null.</param>
		/// <param name="Limit">The largest value it can have, either way.</param>
		/// <returns>The coordinate, or null if it is missing or not valid.</returns>
		private static double? CoordinateOf(string? Text, double Limit)
		{
			if (Text is null ||
				!double.TryParse(Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double Value) ||
				double.IsNaN(Value) || double.IsInfinity(Value) || Value < -Limit || Value > Limit)
			{
				return null;
			}

			return Value;
		}

		/// <summary>
		/// Gets a tag's value.
		/// </summary>
		/// <param name="Values">The tags' values by name.</param>
		/// <param name="Name">The tag's name.</param>
		/// <returns>The value, or null if the tag is missing.</returns>
		private static string? ValueOf(Dictionary<string, string> Values, string Name)
		{
			return Values.TryGetValue(Name, out string? Value) ? Value : null;
		}

		/// <summary>
		/// Joins the parts that are not empty.
		/// </summary>
		/// <param name="Separator">What goes between two parts.</param>
		/// <param name="Parts">The parts.</param>
		/// <returns>The joined text, or empty if all parts are empty.</returns>
		private static string Join(string Separator, params string?[] Parts)
		{
			return string.Join(Separator, Parts.Where(Part => !string.IsNullOrEmpty(Part)));
		}
	}
}
