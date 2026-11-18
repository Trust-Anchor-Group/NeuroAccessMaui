using System.Globalization;

namespace NeuroAccessMaui.UI.Controls.Tabs
{
	/// <summary>
	/// Builds the name screen readers say for a tab: its title, then how many new things it has, then whether it is the
	/// tab that is shown.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class TabSpokenName
	{
		/// <summary>
		/// Builds the spoken name of a tab.
		/// </summary>
		/// <param name="Title">The tab's title.</param>
		/// <param name="Count">How many new things the tab has, or null. Zero or less is not said.</param>
		/// <param name="IsSelected">If the tab is the one shown.</param>
		/// <param name="CountFormat">The format that adds the count, with the title as {0} and the count as {1}, such as
		/// "{0}, {1} new".</param>
		/// <param name="SelectedFormat">The format that adds the selected state, with the name so far as {0}, such as
		/// "{0}, selected".</param>
		/// <returns>The spoken name.</returns>
		public static string Compose(string Title, int? Count, bool IsSelected, string CountFormat, string SelectedFormat)
		{
			string Name = Title;

			if (Count is int Value && Value > 0)
				Name = string.Format(CultureInfo.CurrentCulture, CountFormat, Name, Value);

			if (IsSelected)
				Name = string.Format(CultureInfo.CurrentCulture, SelectedFormat, Name);

			return Name;
		}
	}
}
