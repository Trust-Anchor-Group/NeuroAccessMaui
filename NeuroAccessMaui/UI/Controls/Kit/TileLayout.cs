namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// Computes the grid for shortcuts and action tiles as text grows or actions are hidden.
	/// </summary>
	public static class TileLayout
	{
		/// <summary>
		/// Text scale at which shortcuts and scale-sensitive actions use fewer columns.
		/// </summary>
		public const double LargeTextScale = 1.2;

		/// <summary>
		/// Gets the number of columns for the shortcuts on Home.
		/// </summary>
		/// <param name="TextScale">The system text scale.</param>
		/// <returns>One column for large text and two otherwise.</returns>
		public static int ShortcutColumns(double TextScale)
		{
			return double.IsFinite(TextScale) && TextScale >= LargeTextScale ? 1 : 2;
		}

		/// <summary>
		/// Gets the maximum number of actions in a row when the page adjusts for system text size.
		/// </summary>
		/// <param name="TextScale">The system text scale.</param>
		/// <returns>Two columns for large text and four otherwise.</returns>
		public static int ActionLimit(double TextScale)
		{
			return double.IsFinite(TextScale) && TextScale >= LargeTextScale ? 2 : 4;
		}

		/// <summary>
		/// Fits actions into one row when the labels and the page's column limit allow it.
		/// </summary>
		/// <param name="TileCount">Number of visible tiles.</param>
		/// <param name="WordsFitOneRow">Whether every word fits in its share of a single row.</param>
		/// <param name="MaxColumns">The page's column limit, or no limit when only word width matters.</param>
		/// <returns>The number of columns, with at least one even when all tiles are hidden.</returns>
		public static int ColumnsFor(int TileCount, bool WordsFitOneRow, int MaxColumns = int.MaxValue)
		{
			if (TileCount <= 1)
				return 1;

			return WordsFitOneRow && TileCount <= MaxColumns ? TileCount : Math.Clamp(MaxColumns, 1, 2);
		}

		/// <summary>
		/// Gets the number of rows the tiles fill.
		/// </summary>
		/// <param name="TileCount">The number of tiles that show.</param>
		/// <param name="Columns">The number of columns. Less than one counts as one.</param>
		/// <returns>The number of rows.</returns>
		public static int RowsFor(int TileCount, int Columns)
		{
			if (TileCount <= 0)
				return 0;

			int PerRow = Math.Max(1, Columns);
			return (TileCount + PerRow - 1) / PerRow;
		}

		/// <summary>
		/// Gets the cell of a tile.
		/// </summary>
		/// <param name="Index">The tile's place among the tiles that show, from 0.</param>
		/// <param name="TileCount">The number of tiles that show.</param>
		/// <param name="Columns">The number of columns. Less than one counts as one.</param>
		/// <returns>The tile's row and column, and the number of columns it spans: one, or the rest of its row for the last
		/// tile.</returns>
		public static (int Row, int Column, int ColumnSpan) CellOf(int Index, int TileCount, int Columns)
		{
			int PerRow = Math.Max(1, Columns);
			int Row = Index / PerRow;
			int Column = Index % PerRow;
			int ColumnSpan = Index == TileCount - 1 ? PerRow - Column : 1;

			return (Row, Column, ColumnSpan);
		}
	}
}
