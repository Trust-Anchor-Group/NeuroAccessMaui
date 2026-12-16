using System.Globalization;
using NeuroAccessMaui.UI.Pages.Forms.Rules;

namespace NeuroAccessMaui.UI.Popups
{
	/// <summary>
	/// Matches countries by name, ISO code or calling code.
	/// </summary>
	public static class PhoneCountrySearch
	{
		/// <summary>
		/// Checks whether a country should appear in the search results.
		/// </summary>
		/// <param name="Name">The country name.</param>
		/// <param name="Alpha2">The two-letter country code.</param>
		/// <param name="Alpha3">The three-letter country code.</param>
		/// <param name="DialCode">The calling code without a plus sign.</param>
		/// <param name="Query">The trimmed search text.</param>
		/// <param name="Culture">The app's culture.</param>
		/// <returns>Whether the country matches.</returns>
		public static bool Matches(string Name, string Alpha2, string Alpha3, string DialCode, string Query, CultureInfo Culture)
		{
			if (Query.StartsWith('+'))
				return DialCode.StartsWith(Query[1..].TrimStart(), StringComparison.Ordinal);

			return DialCode.Contains(Query, StringComparison.Ordinal) ||
				Alpha2.Equals(Query, StringComparison.OrdinalIgnoreCase) ||
				Alpha3.Equals(Query, StringComparison.OrdinalIgnoreCase) ||
				FormListDisplay.MatchesLabel(Name, Query, Culture);
		}
	}
}
