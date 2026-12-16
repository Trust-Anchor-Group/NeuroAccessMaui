using System.Globalization;

namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// Decides which options a search in an option sheet shows.
	/// </summary>
	public static class FormOptionSearch
	{
		/// <summary>
		/// Tells if an option's label matches what the user searched for: anywhere in the label, ignoring case and accents.
		/// </summary>
		/// <param name="Label">The option's label.</param>
		/// <param name="Query">What the user typed; empty shows every option.</param>
		/// <param name="Culture">The app's culture.</param>
		/// <returns>If the option shows.</returns>
		public static bool Matches(string Label, string? Query, CultureInfo Culture)
		{
			if (string.IsNullOrWhiteSpace(Query))
				return true;

			return Culture.CompareInfo.IndexOf(Label, Query.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
		}
	}
}
