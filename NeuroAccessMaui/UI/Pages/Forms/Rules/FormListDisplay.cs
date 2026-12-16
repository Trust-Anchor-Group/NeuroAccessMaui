using System.Globalization;

namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// Decides how a list of options shows: in the page, as a list in a box, or behind a field that opens a searchable sheet.
	/// </summary>
	public static class FormListDisplay
	{
		/// <summary>
		/// The most options a single choice shows as a list of radio buttons in the page.
		/// </summary>
		public const int MaxSingleInPage = 5;

		/// <summary>
		/// The most options a multiple choice shows as a list of check boxes in the page.
		/// </summary>
		public const int MaxMultipleInPage = 8;

		/// <summary>
		/// Tells if a single choice opens a searchable sheet rather than showing its options in the page.
		/// </summary>
		/// <param name="OptionCount">The number of options.</param>
		/// <returns>If the choice opens a sheet.</returns>
		public static bool SingleUsesSheet(int OptionCount)
		{
			return OptionCount > MaxSingleInPage;
		}

		/// <summary>
		/// Tells if a multiple choice opens a searchable sheet rather than showing its options in the page.
		/// </summary>
		/// <param name="OptionCount">The number of options.</param>
		/// <returns>If the choice opens a sheet.</returns>
		public static bool MultipleUsesSheet(int OptionCount)
		{
			return OptionCount > MaxMultipleInPage;
		}

		/// <summary>
		/// Tells if an option's label matches what the user searched for: anywhere in the label, ignoring case and accents.
		/// </summary>
		/// <param name="Label">The option's label.</param>
		/// <param name="Query">Search text. Empty text shows every option.</param>
		/// <param name="Culture">The app's culture.</param>
		/// <returns>If the option shows.</returns>
		public static bool MatchesLabel(string Label, string? Query, CultureInfo Culture)
		{
			if (string.IsNullOrWhiteSpace(Query))
				return true;

			return Culture.CompareInfo.IndexOf(Label, Query.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
		}
	}
}
