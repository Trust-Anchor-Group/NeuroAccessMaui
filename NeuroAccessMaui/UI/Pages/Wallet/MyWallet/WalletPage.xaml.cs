using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Wallet.MyWallet
{
	/// <summary>
	/// The Wallet tab: the balance and what can be done with it, the tokens, and the latest payments. It can also be
	/// opened as a page of its own, with a back button.
	/// </summary>
	public partial class WalletPage
	{
		/// <summary>
		/// How many action tiles the balance card has.
		/// </summary>
		private const int tileCount = 4;

		/// <summary>
		/// How many tiles a row holds when a tile's word doesn't fit in a quarter of the card.
		/// </summary>
		private const int narrowColumns = 2;

		/// <summary>
		/// The space a tile keeps on each side of its text, as <see cref="ActionTile"/> draws it.
		/// </summary>
		private const double tileTextPadding = 4;

		private int tileColumns = tileCount;

		/// <summary>
		/// Creates the Wallet page.
		/// </summary>
		/// <param name="ViewModel">The page's view model.</param>
		public WalletPage(WalletViewModel ViewModel)
		{
			this.BindingContext = ViewModel;
			this.InitializeComponent();

			this.ActionGrid.SizeChanged += this.ActionGrid_SizeChanged;
		}

		/// <summary>
		/// Puts the action tiles in one row while each of their words fits in a quarter of the card, and in two rows of two
		/// at large text sizes, so no word is broken in the middle. A tile's text may wrap between words.
		/// </summary>
		private void ActionGrid_SizeChanged(object? Sender, EventArgs Args)
		{
			double Width = this.ActionGrid.Width;
			if (Width <= 0)
				return;

			double Spacing = this.ActionGrid.ColumnSpacing;
			double QuarterWidth = (Width - (tileCount - 1) * Spacing) / tileCount;
			bool Fits = this.LongestWordWidth() <= QuarterWidth - 2 * tileTextPadding;

			int Columns = Fits ? tileCount : narrowColumns;
			if (Columns == this.tileColumns)
				return;

			this.tileColumns = Columns;
			this.PlaceTiles(Columns);
		}

		/// <summary>
		/// Measures the longest word of the tiles' texts, in the tiles' font, with a label that is never seen.
		/// </summary>
		/// <returns>The width of the longest word.</returns>
		private double LongestWordWidth()
		{
			double Longest = 0;

			foreach (IView Child in this.ActionGrid.Children)
			{
				if (Child is not ActionTile Tile || string.IsNullOrEmpty(Tile.Text))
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
		/// Places the action tiles in a number of columns, filling the rows from the start.
		/// </summary>
		/// <param name="Columns">The number of columns.</param>
		private void PlaceTiles(int Columns)
		{
			this.ActionGrid.ColumnDefinitions.Clear();
			this.ActionGrid.RowDefinitions.Clear();

			for (int i = 0; i < Columns; i++)
				this.ActionGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

			int Rows = (tileCount + Columns - 1) / Columns;
			for (int i = 0; i < Rows; i++)
				this.ActionGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

			int Index = 0;

			foreach (IView Child in this.ActionGrid.Children)
			{
				if (Child is ActionTile Tile)
				{
					Grid.SetColumn(Tile, Index % Columns);
					Grid.SetRow(Tile, Index / Columns);
					Index++;
				}
			}
		}
	}
}
