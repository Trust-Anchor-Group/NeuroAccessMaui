namespace NeuroAccessMaui.UI.Pages.Things.ViewThing
{
	/// <summary>
	/// Decides how the action tiles of a thing's page share the width: all of them in one row, or two in a row when the
	/// phone's text is large or a tile's word would not fit, so the tiles' words fit.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class ThingTileLayout
	{
		/// <summary>
		/// The phone's text size, as a multiple of the normal size, from which the tiles go two in a row.
		/// </summary>
		public const double TwoPerRowFromScale = 1.2;

		/// <summary>
		/// How many tiles go in a row when they don't all fit in one.
		/// </summary>
		public const int NarrowColumns = 2;

		/// <summary>
		/// Gets how many tiles go in a row.
		/// </summary>
		/// <param name="TextScale">The phone's text size, as a multiple of the normal size.</param>
		/// <returns>4, or 2 with large text.</returns>
		public static int PerRowFor(double TextScale)
		{
			return double.IsFinite(TextScale) && TextScale >= TwoPerRowFromScale ? NarrowColumns : 4;
		}

		/// <summary>
		/// Gets how many columns the tiles that show are put in: all of them in one row while the phone's text is normal and
		/// each word fits in its tile, else two in a row.
		/// </summary>
		/// <param name="TileCount">How many tiles show.</param>
		/// <param name="TextScale">The phone's text size, as a multiple of the normal size.</param>
		/// <param name="WordsFitOneRow">If the longest word of the tiles fits in a tile when all of them share one row.</param>
		/// <returns>The number of columns, at least 1.</returns>
		public static int ColumnsFor(int TileCount, double TextScale, bool WordsFitOneRow)
		{
			if (TileCount <= 1)
				return 1;

			if (WordsFitOneRow && TileCount <= PerRowFor(TextScale))
				return TileCount;

			return Math.Min(TileCount, NarrowColumns);
		}
	}
}
