using System.ComponentModel;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Controls.Tabs;

namespace NeuroAccessMaui.UI.Pages.Things.ViewThing
{
	/// <summary>
	/// A thing's page: what it is and where, whether it is online, its latest readings, and what the user can do with it.
	/// </summary>
	[XamlCompilation(XamlCompilationOptions.Compile)]
	public partial class ViewThingPage
	{
		/// <summary>
		/// The space a tile keeps on each side of its text, as <see cref="ActionTile"/> draws it.
		/// </summary>
		private const double tileTextPadding = 4;

		/// <summary>
		/// The phone's text size, as a multiple of the normal size, read when the page is made.
		/// </summary>
		private readonly double textScale;

		/// <summary>
		/// The number of columns the tiles are placed in, or 0 before they are placed.
		/// </summary>
		private int tileColumns;

		/// <summary>
		/// Creates the page for the thing in the latest navigation arguments.
		/// </summary>
		public ViewThingPage()
		{
			this.ContentPageModel = new ViewThingViewModel(ServiceRef.NavigationService.PopLatestArgs<ViewThingNavigationArgs>());
			this.InitializeComponent();

			this.textScale = TabTextScale.SystemScale();

			foreach (View Tile in this.TileViews())
				Tile.PropertyChanged += this.Tile_PropertyChanged;

			this.Tiles.SizeChanged += this.Tiles_SizeChanged;
			this.PlaceTiles(true);
		}

		/// <summary>
		/// Places the tiles again when one is shown or hidden, so the ones that show share the row.
		/// </summary>
		private void Tile_PropertyChanged(object? Sender, PropertyChangedEventArgs Args)
		{
			if (Args.PropertyName == VisualElement.IsVisibleProperty.PropertyName)
				this.PlaceTiles(true);
		}

		/// <summary>
		/// Places the tiles again when the row's width is known or changes, as that decides whether their words fit.
		/// </summary>
		private void Tiles_SizeChanged(object? Sender, EventArgs Args)
		{
			this.PlaceTiles(false);
		}

		/// <summary>
		/// Places the tiles that show: all of them in one row while each word fits in its tile and the phone's text is normal,
		/// else two in a row, so no word is cut off or broken in the middle. A tile's text may wrap between words, and the
		/// tile grows with it. The last tile takes the rest of its row.
		/// </summary>
		/// <param name="Always">If the tiles are placed even when the number of columns stays the same, as after a tile was
		/// shown or hidden.</param>
		private void PlaceTiles(bool Always)
		{
			List<View> Shown = this.TileViews().Where(Tile => Tile.IsVisible).ToList();
			int Columns = ThingTileLayout.ColumnsFor(Shown.Count, this.textScale, this.WordsFitOneRow(Shown));

			if (!Always && Columns == this.tileColumns)
				return;

			this.tileColumns = Columns;

			this.Tiles.ColumnDefinitions.Clear();
			for (int i = 0; i < Columns; i++)
				this.Tiles.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

			int Rows = Math.Max(1, (Shown.Count + Columns - 1) / Columns);
			this.Tiles.RowDefinitions.Clear();
			for (int i = 0; i < Rows; i++)
				this.Tiles.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

			int Index = 0;

			foreach (View Tile in this.TileViews())
			{
				int Column = Tile.IsVisible ? Index % Columns : 0;
				bool IsLast = Tile.IsVisible && Index == Shown.Count - 1;

				Grid.SetRow(Tile, Tile.IsVisible ? Index / Columns : 0);
				Grid.SetColumn(Tile, Column);
				Grid.SetColumnSpan(Tile, IsLast ? Columns - Column : 1);

				if (Tile.IsVisible)
					Index++;
			}
		}

		/// <summary>
		/// Gets if each word of the tiles that show fits in its tile when all of them share one row. Before the row's width is
		/// known, the words are taken to fit.
		/// </summary>
		/// <param name="Shown">The tiles that show.</param>
		/// <returns>If the words fit.</returns>
		private bool WordsFitOneRow(List<View> Shown)
		{
			double Width = this.Tiles.Width;
			if (Width <= 0 || Shown.Count == 0)
				return true;

			double TileWidth = (Width - (Shown.Count - 1) * this.Tiles.ColumnSpacing) / Shown.Count;
			return this.LongestWordWidth(Shown) <= TileWidth - 2 * tileTextPadding;
		}

		/// <summary>
		/// Measures the longest word of the tiles' texts, in the tiles' font, with a label that is never seen.
		/// </summary>
		/// <param name="Shown">The tiles that show.</param>
		/// <returns>The width of the longest word.</returns>
		private double LongestWordWidth(List<View> Shown)
		{
			double Longest = 0;

			foreach (View Tile in Shown)
			{
				string? Text = TextOf(Tile);
				if (string.IsNullOrEmpty(Text))
					continue;

				foreach (string Word in Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
				{
					this.WordProbe.Text = Word;
					Longest = Math.Max(Longest, this.WordProbe.Measure(double.PositiveInfinity, double.PositiveInfinity).Width);
				}
			}

			this.WordProbe.Text = string.Empty;
			return Longest;
		}

		/// <summary>
		/// Gets the tiles in the row, in order, without the label that measures their words.
		/// </summary>
		/// <returns>The tiles.</returns>
		private IEnumerable<View> TileViews()
		{
			return this.Tiles.Children.OfType<View>().Where(Child => !ReferenceEquals(Child, this.WordProbe));
		}

		/// <summary>
		/// Gets the text of a tile, which is an <see cref="ActionTile"/> or a layout that holds one, such as the Chat tile with
		/// its badge.
		/// </summary>
		/// <param name="Tile">The tile.</param>
		/// <returns>The text, or null if the tile has none.</returns>
		private static string? TextOf(View Tile)
		{
			if (Tile is ActionTile Action)
				return Action.Text;

			if (Tile is Layout Host)
				return Host.Children.OfType<ActionTile>().FirstOrDefault()?.Text;

			return null;
		}
	}
}
