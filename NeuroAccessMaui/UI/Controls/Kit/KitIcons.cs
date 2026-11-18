using Microsoft.Maui.Controls.Shapes;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The line icons the shared controls draw themselves. Each is drawn on a 24 by 24 grid with a 2 unit stroke and round
	/// ends, as in the app's design.
	/// </summary>
	public static class KitIcons
	{
		private static readonly PathGeometryConverter converter = new();

		/// <summary>
		/// An arrow pointing back.
		/// </summary>
		public static readonly Geometry Back = Parse("M15 5l-7 7 7 7");

		/// <summary>
		/// A chevron pointing to the next page.
		/// </summary>
		public static readonly Geometry Chevron = Parse("M9 6l6 6-6 6");

		/// <summary>
		/// A person's head and shoulders, for an avatar without initials or a photo.
		/// </summary>
		public static readonly Geometry Person = Parse("M12 4a4 4 0 1 1 0 8a4 4 0 1 1 0-8z M4.5 20a7.5 7.5 0 0 1 15 0");

		/// <summary>
		/// A shield with a check mark, for a verified identity.
		/// </summary>
		public static readonly Geometry Verified = Parse("M12 2l8 3v6.5c0 5-3.4 8.7-8 10.5-4.6-1.8-8-5.5-8-10.5V5l8-3z M8 12l3 3 5-6");

		/// <summary>
		/// A circle with an "i", for information.
		/// </summary>
		public static readonly Geometry Info = Parse("M12 3a9 9 0 1 1 0 18a9 9 0 1 1 0-18z M12 11v5 M12 7.5h.01");

		/// <summary>
		/// A triangle with an exclamation mark, for a warning.
		/// </summary>
		public static readonly Geometry Warning = Parse("M12 3l9 16H3z M12 10v4 M12 17h.01");

		/// <summary>
		/// Wi-Fi waves struck through, for no internet.
		/// </summary>
		public static readonly Geometry Offline = Parse("M3 3l18 18 M8.5 16.5a5 5 0 0 1 7 0 M5 13a10 10 0 0 1 5.2-2.8 M19 13a10 10 0 0 0-2.5-1.8 M2 9.5a15 15 0 0 1 4.6-3 M22 9.5A15 15 0 0 0 11 5.1 M12 20h.01");

		/// <summary>
		/// Parses icon path data.
		/// </summary>
		/// <param name="Data">The path data, in SVG path syntax.</param>
		/// <returns>The geometry.</returns>
		private static Geometry Parse(string Data)
		{
			return (Geometry)converter.ConvertFromInvariantString(Data)!;
		}
	}
}
