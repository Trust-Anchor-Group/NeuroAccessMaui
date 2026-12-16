namespace NeuroAccessMaui.UI.Controls.Geo
{
	/// <summary>
	/// How the app names itself to OpenStreetMap's tile servers.
	/// </summary>
	/// <remarks>
	/// OpenStreetMap's tile usage policy asks every app to send a User-Agent that identifies it, and its servers answer a
	/// request with a phone's own default, such as "Dalvik/2.1.0 (Linux; ...)", with an "Access blocked" tile instead of
	/// the map. The name carries no personal or device details. Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class MapTileRules
	{
		/// <summary>
		/// The app's name in the User-Agent.
		/// </summary>
		public const string ProductName = "NeuroAccess";

		/// <summary>
		/// Where OpenStreetMap's operators can find out about the app and contact its makers.
		/// </summary>
		public const string ContactUrl = "https://github.com/Trust-Anchor-Group/NeuroAccessMaui";

		/// <summary>
		/// Makes the User-Agent for map tile requests, such as "NeuroAccess/2.10.2 (+https://github.com/...)".
		/// </summary>
		/// <param name="Version">The app's version. Characters a product version can't hold are left out.</param>
		/// <returns>The User-Agent.</returns>
		public static string UserAgentFor(string? Version)
		{
			string Product = ProductName;
			string Cleaned = CleanVersion(Version);

			if (Cleaned.Length > 0)
				Product += "/" + Cleaned;

			return Product + " (+" + ContactUrl + ")";
		}

		/// <summary>
		/// Takes the version's first word and keeps the characters an HTTP product version can hold: letters, digits, dots,
		/// hyphens and underscores.
		/// </summary>
		/// <param name="Version">The version, or null.</param>
		/// <returns>The cleaned version, or an empty string.</returns>
		private static string CleanVersion(string? Version)
		{
			if (string.IsNullOrWhiteSpace(Version))
				return string.Empty;

			string FirstWord = Version.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[0];
			char[] Kept = FirstWord.Where(Character => char.IsAsciiLetterOrDigit(Character) || Character is '.' or '-' or '_').ToArray();
			return new string(Kept);
		}
	}
}
