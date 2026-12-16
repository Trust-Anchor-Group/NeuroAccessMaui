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
				Padding = new Thickness(4, 12),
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
	}
}
