using System.ComponentModel;
using Microsoft.Maui.Controls.Shapes;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// An action of a card: a tinted tile with a line icon over a word, such as Add, Send or Request on the wallet's balance
	/// card. The tile is at least 72 high and grows with its text; the word wraps between words. It is dimmed while its
	/// command can't run. Its spoken name is its text.
	/// </summary>
	public class ActionTile : TemplatedButton
	{
		/// <summary>
		/// Identifies the <see cref="Icon"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IconProperty = BindableProperty.Create(
			nameof(Icon),
			typeof(Geometry),
			typeof(ActionTile),
			null,
			propertyChanged: OnIconChanged);

		/// <summary>
		/// Identifies the <see cref="Text"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TextProperty = BindableProperty.Create(
			nameof(Text),
			typeof(string),
			typeof(ActionTile),
			string.Empty,
			propertyChanged: OnTextChanged);

		private const double textPadding = 4;
		private readonly Microsoft.Maui.Controls.Shapes.Path iconPath;
		private readonly Label label;

		/// <summary>
		/// Creates an action tile.
		/// </summary>
		public ActionTile()
		{
			this.MinimumHeightRequest = 72;

			this.iconPath = new Microsoft.Maui.Controls.Shapes.Path();
			this.iconPath.SetDynamicResource(StyleProperty, "KitLineIcon");
			this.iconPath.SetDynamicResource(Shape.StrokeProperty, "ButtonAccessSecondaryContentWL");

			this.label = new Label
			{
				FontFamily = "HaasGroteskMedium",
				HorizontalTextAlignment = TextAlignment.Center,
				LineBreakMode = LineBreakMode.WordWrap
			};
			this.label.SetDynamicResource(Label.FontSizeProperty, "FontSizeSm");
			this.label.SetDynamicResource(Label.TextColorProperty, "ButtonAccessSecondaryContentWL");

			Border Tile = new()
			{
				Padding = new Thickness(textPadding, 12),
				MinimumHeightRequest = 72,
				StrokeThickness = 0,
				StrokeShape = KitShapes.Rounded("LargeCornerRadius"),
				InputTransparent = true,
				Content = new VerticalStackLayout
				{
					Spacing = 4,
					VerticalOptions = LayoutOptions.Center,
					Children = { this.iconPath, this.label }
				}
			};
			Tile.SetDynamicResource(BackgroundColorProperty, "ButtonAccessSecondarybgWL");

			this.Content = Tile;
		}

		/// <summary>
		/// The icon, in SVG path syntax on a 24 by 24 grid.
		/// </summary>
		[TypeConverter(typeof(PathGeometryConverter))]
		public Geometry? Icon
		{
			get => (Geometry?)this.GetValue(IconProperty);
			set => this.SetValue(IconProperty, value);
		}

		/// <summary>
		/// The action, in one or two words. It is also the tile's spoken name.
		/// </summary>
		public string Text
		{
			get => (string)this.GetValue(TextProperty);
			set => this.SetValue(TextProperty, value);
		}

		/// <inheritdoc/>
		protected override void OnPropertyChanged(string? PropertyName = null)
		{
			base.OnPropertyChanged(PropertyName);

			if (PropertyName == IsEnabledProperty.PropertyName)
				this.Opacity = this.IsEnabled ? 1 : 0.5;
		}

		private static void OnIconChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((ActionTile)Bindable).iconPath.Data = NewValue as Geometry;
		}

		private static void OnTextChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			ActionTile Tile = (ActionTile)Bindable;
			string? Text = NewValue as string;

			Tile.label.Text = Text;
			SemanticProperties.SetDescription(Tile, Text);
		}

		/// <summary>
		/// Arranges a fixed set of actions again when the grid changes width or a tile becomes visible or hidden.
		/// A tile may be wrapped in a layout to hold a badge.
		/// </summary>
		/// <param name="Host">The grid containing the actions and measurement label.</param>
		/// <param name="Probe">A hidden label using the action font.</param>
		/// <param name="MaxColumns">The page's column limit.</param>
		internal static void ArrangeGrid(Grid Host, Label Probe, int MaxColumns = int.MaxValue)
		{
			View[] Tiles = [.. Host.Children.OfType<View>().Where(Child => !ReferenceEquals(Child, Probe))];
			int CurrentColumns = 0;

			foreach (View Tile in Tiles)
				Tile.PropertyChanged += OnVisibilityChanged;

			Host.SizeChanged += (Sender, Args) => PlaceTiles(false);
			PlaceTiles(true);

			void OnVisibilityChanged(object? Sender, PropertyChangedEventArgs Args)
			{
				if (Args.PropertyName == IsVisibleProperty.PropertyName)
					PlaceTiles(true);
			}

			void PlaceTiles(bool VisibilityChanged)
			{
				int Count = Tiles.Count(Tile => Tile.IsVisible);
				int Columns = TileLayout.ColumnsFor(Count, WordsFit(Host, Probe, Tiles, Count), MaxColumns);
				if (!VisibilityChanged && CurrentColumns == Columns)
					return;

				CurrentColumns = Columns;
				Host.ColumnDefinitions.Clear();
				for (int i = 0; i < Columns; i++)
					Host.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

				int Rows = Math.Max(1, TileLayout.RowsFor(Count, Columns));
				Host.RowDefinitions.Clear();
				for (int i = 0; i < Rows; i++)
					Host.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

				int Index = 0;
				foreach (View Tile in Tiles)
				{
					(int Row, int Column, int Span) = Tile.IsVisible ? TileLayout.CellOf(Index++, Count, Columns) : (0, 0, 1);
					Grid.SetRow(Tile, Row);
					Grid.SetColumn(Tile, Column);
					Grid.SetColumnSpan(Tile, Span);
				}
			}
		}

		/// <summary>
		/// Measures individual words because labels can wrap at spaces.
		/// </summary>
		/// <param name="Host">The grid sharing its width among the actions.</param>
		/// <param name="Probe">The measurement label.</param>
		/// <param name="Tiles">The actions in display order.</param>
		/// <param name="Count">Number of visible actions.</param>
		/// <returns>Whether every word fits in a single row of actions.</returns>
		private static bool WordsFit(Grid Host, Label Probe, View[] Tiles, int Count)
		{
			if (Host.Width <= 0 || Count == 0)
				return true;

			double Width = (Host.Width - (Count - 1) * Host.ColumnSpacing) / Count - 2 * textPadding;
			double Longest = 0;
			foreach (View Tile in Tiles)
			{
				if (!Tile.IsVisible)
					continue;

				ActionTile? Action = Tile as ActionTile ?? (Tile as Layout)?.Children.OfType<ActionTile>().FirstOrDefault();
				if (string.IsNullOrEmpty(Action?.Text))
					continue;

				foreach (string Word in Action.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
				{
					Probe.Text = Word;
					Longest = Math.Max(Longest, Probe.Measure(double.PositiveInfinity, double.PositiveInfinity).Width);
				}
			}

			Probe.Text = string.Empty;
			return Longest <= Width;
		}
	}
}
