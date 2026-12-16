using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UI.Pages.Wallet.MyWallet
{
	/// <summary>
	/// The Wallet tab: the balance and what can be done with it, the tokens, and the latest payments. It can also be
	/// opened as a page of its own, with a back button.
	/// </summary>
	public partial class WalletPage
	{
		/// <summary>
		/// The space a tile keeps on each side of its text, as <see cref="ActionTile"/> draws it.
		/// </summary>
		private const double tileTextPadding = 4;

		/// <summary>
		/// The number of columns the action tiles are placed in.
		/// </summary>
		private int tileColumns;

		/// <summary>
		/// Creates the Wallet page.
		/// </summary>
		/// <param name="ViewModel">The page's view model.</param>
		public WalletPage(WalletViewModel ViewModel)
		{
			this.BindingContext = ViewModel;
			this.InitializeComponent();

			// A tile that is switched off, such as Cash out, leaves no gap: the tiles that show share one row from the start.
			List<ActionTile> Tiles = this.ShownTiles();
			this.PlaceTiles(Tiles, WalletActionLayout.ColumnsFor(Tiles.Count, true));

			this.ActionGrid.SizeChanged += this.ActionGrid_SizeChanged;
		}

		/// <summary>
		/// Puts the action tiles that show in one row while each of their words fits in its share of the card, and in two
		/// columns at large text sizes, so no word is broken in the middle. A tile's text may wrap between words.
		/// </summary>
		private void ActionGrid_SizeChanged(object? Sender, EventArgs Args)
		{
			double Width = this.ActionGrid.Width;
			if (Width <= 0)
				return;

			List<ActionTile> Tiles = this.ShownTiles();
			if (Tiles.Count == 0)
				return;

			double Spacing = this.ActionGrid.ColumnSpacing;
			double ShareWidth = (Width - (Tiles.Count - 1) * Spacing) / Tiles.Count;
			bool Fits = this.LongestWordWidth(Tiles) <= ShareWidth - 2 * tileTextPadding;

			int Columns = WalletActionLayout.ColumnsFor(Tiles.Count, Fits);
			if (Columns == this.tileColumns)
				return;

			this.PlaceTiles(Tiles, Columns);
		}

		/// <summary>
		/// Gets the action tiles that show, in their order on the card. Tiles that are switched off are left out.
		/// </summary>
		/// <returns>The tiles.</returns>
		private List<ActionTile> ShownTiles()
		{
			List<ActionTile> Tiles = [];

			foreach (IView Child in this.ActionGrid.Children)
			{
				if (Child is ActionTile Tile && Tile.IsVisible)
					Tiles.Add(Tile);
			}

			return Tiles;
		}

		/// <summary>
		/// Measures the longest word of the tiles' texts, in the tiles' font, with a label that is never seen.
		/// </summary>
		/// <param name="Tiles">The tiles that show.</param>
		/// <returns>The width of the longest word.</returns>
		private double LongestWordWidth(List<ActionTile> Tiles)
		{
			double Longest = 0;

			foreach (ActionTile Tile in Tiles)
			{
				if (string.IsNullOrEmpty(Tile.Text))
					continue;

				foreach (string Word in Tile.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
				{
					this.WordProbe.Text = Word;
					Longest = Math.Max(Longest, this.WordProbe.Measure(double.PositiveInfinity, double.PositiveInfinity).Width);
				}
			}

			this.WordProbe.Text = string.Empty;
			return Longest;
		}

		/// <summary>
		/// Places the action tiles that show in a number of columns, filling the rows from the start. The last tile spans
		/// the rest of its row, so no cell is left empty.
		/// </summary>
		/// <param name="Tiles">The tiles that show.</param>
		/// <param name="Columns">The number of columns.</param>
		private void PlaceTiles(List<ActionTile> Tiles, int Columns)
		{
			this.tileColumns = Columns;

			this.ActionGrid.ColumnDefinitions.Clear();
			this.ActionGrid.RowDefinitions.Clear();

			for (int i = 0; i < Columns; i++)
				this.ActionGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

			int Rows = WalletActionLayout.RowsFor(Tiles.Count, Columns);
			for (int i = 0; i < Rows; i++)
				this.ActionGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

			for (int i = 0; i < Tiles.Count; i++)
			{
				(int Row, int Column, int ColumnSpan) = WalletActionLayout.CellOf(i, Tiles.Count, Columns);

				Grid.SetRow(Tiles[i], Row);
				Grid.SetColumn(Tiles[i], Column);
				Grid.SetColumnSpan(Tiles[i], ColumnSpan);
			}
		}
	}
}
