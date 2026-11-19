namespace NeuroAccessMaui.UI.Pages.Main.Home
{
	/// <summary>
	/// Decides how many columns the shortcuts on Home use for the phone's text size. Two columns leave each name about a
	/// hundred points, which fits the longest words, such as "Solicitar", only at normal text sizes. With larger text, one
	/// column lets the names wrap between words and never inside one.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class HomeShortcutLayout
	{
		/// <summary>
		/// The text size, as a multiple of the normal size, from which the shortcuts use one column.
		/// </summary>
		public const double OneColumnFromScale = 1.2;

		/// <summary>
		/// Gets the number of columns for a text size.
		/// </summary>
		/// <param name="TextScale">The phone's text size, as a multiple of the normal size.</param>
		/// <returns>2, or 1 from <see cref="OneColumnFromScale"/>. An unknown size counts as normal.</returns>
		public static int ColumnsFor(double TextScale)
		{
			return double.IsFinite(TextScale) && TextScale >= OneColumnFromScale ? 1 : 2;
		}
	}
}
