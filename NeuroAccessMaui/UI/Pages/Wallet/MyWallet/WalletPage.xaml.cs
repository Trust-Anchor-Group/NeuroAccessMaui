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
		/// Puts the action tiles in one row while their words fit, and in two rows of two at large text sizes, so no word
		/// is broken in the middle.
		/// </summary>
		private void ActionGrid_SizeChanged(object? Sender, EventArgs Args)
		{
			double Width = this.ActionGrid.Width;
			if (Width <= 0)
				return;

			double Spacing = this.ActionGrid.ColumnSpacing;
			double QuarterWidth = (Width - (tileCount - 1) * Spacing) / tileCount;
			bool Fits = true;

			foreach (IView Child in this.ActionGrid.Children)
			{
				if (Child is View Tile && Tile.Measure(double.PositiveInfinity, double.PositiveInfinity).Width > QuarterWidth)
				{
					Fits = false;
					break;
				}
			}

			int Columns = Fits ? tileCount : narrowColumns;
			if (Columns == this.tileColumns)
				return;

			this.tileColumns = Columns;
			this.PlaceTiles(Columns);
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
				if (Child is BindableObject Tile)
				{
					Grid.SetColumn(Tile, Index % Columns);
					Grid.SetRow(Tile, Index / Columns);
					Index++;
				}
			}
		}
	}
}
