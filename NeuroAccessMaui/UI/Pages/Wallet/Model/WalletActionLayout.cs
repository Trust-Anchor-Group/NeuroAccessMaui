namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// Places the action tiles of the wallet's balance card, such as Add, Send and Request, in a grid. The tiles that show
	/// share one row while each of their words fits, and else use two columns. The rows are filled from the start, and the
	/// last tile spans the rest of its row, so the card has no empty cell, also when a tile is switched off.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class WalletActionLayout
	{
		/// <summary>
		/// The number of columns when a tile's word doesn't fit with all the tiles in one row.
		/// </summary>
		public const int NarrowColumns = 2;

		/// <summary>
		/// Gets the number of columns for the tiles.
		/// </summary>
		/// <param name="TileCount">The number of tiles that show.</param>
		/// <param name="WordsFitOneRow">If each word of the tiles fits in its tile when all the tiles share one row.</param>
		/// <returns>The number of tiles when their words fit in one row, else <see cref="NarrowColumns"/>. Never more columns
		/// than tiles, and at least one.</returns>
		public static int ColumnsFor(int TileCount, bool WordsFitOneRow)
		{
			if (TileCount <= 1)
				return 1;

			return WordsFitOneRow ? TileCount : Math.Min(NarrowColumns, TileCount);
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
