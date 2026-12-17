using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Maui.Controls.Shapes;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// A shortcut: an icon tile and a name on a small card, the whole card one button, such as Send money on Home. The name
	/// wraps between words, so the tile grows with large text. A shortcut that can't be used now, because its command can't
	/// run, is dimmed.
	/// </summary>
	public class ShortcutTile : TemplatedButton
	{
		/// <summary>
		/// Identifies the <see cref="Text"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TextProperty = BindableProperty.Create(
			nameof(Text),
			typeof(string),
			typeof(ShortcutTile),
			string.Empty,
			propertyChanged: OnTextChanged);

		/// <summary>
		/// Identifies the <see cref="Icon"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IconProperty = BindableProperty.Create(
			nameof(Icon),
			typeof(Geometry),
			typeof(ShortcutTile),
			null,
			propertyChanged: OnIconChanged);

		/// <summary>
		/// Identifies the <see cref="Tint"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TintProperty = BindableProperty.Create(
			nameof(Tint),
			typeof(Tint),
			typeof(ShortcutTile),
			Tint.Brand,
			propertyChanged: OnTintChanged);

		/// <summary>
		/// How much a shortcut that can't be used now is dimmed.
		/// </summary>
		private const double disabledOpacity = 0.45;

		private readonly Border card;
		private readonly Avatar tile;
		private readonly Label label;

		/// <summary>
		/// Creates a shortcut tile.
		/// </summary>
		public ShortcutTile()
		{
			this.tile = new Avatar
			{
				VerticalOptions = LayoutOptions.Center,
				Size = AvatarSize.Small,
				IsTile = true,
				Tint = this.Tint
			};

			this.label = new Label
			{
				VerticalOptions = LayoutOptions.Center,
				FontFamily = "HaasGroteskMedium",
				LineBreakMode = LineBreakMode.WordWrap
			};
			this.label.SetDynamicResource(Label.FontSizeProperty, "FontSizeMd");
			this.label.SetDynamicResource(Label.TextColorProperty, "ContentPrimaryWL");

			Grid Layout = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star)
				},
				ColumnSpacing = 12
			};
			Layout.Add(this.tile, 0, 0);
			Layout.Add(this.label, 1, 0);

			this.card = new Border
			{
				Padding = new Thickness(12, 8),
				MinimumHeightRequest = 56,
				StrokeShape = KitShapes.Rounded("LargeCornerRadius"),
				InputTransparent = true,
				Content = Layout
			};
			this.card.SetDynamicResource(BackgroundColorProperty, "SurfaceElevation1WL");
			this.card.SetDynamicResource(Border.StrokeProperty, "SurfaceDividerWL");
			this.card.SetDynamicResource(Border.StrokeThicknessProperty, "ThinStrokeThickness");

			this.Content = this.card;
		}

		/// <summary>
		/// The shortcut's name. It is also the button's spoken name.
		/// </summary>
		public string Text
		{
			get => (string)this.GetValue(TextProperty);
			set => this.SetValue(TextProperty, value);
		}

		/// <summary>
		/// The icon on the tile, in SVG path syntax on a 24 by 24 grid.
		/// </summary>
		[TypeConverter(typeof(PathGeometryConverter))]
		public Geometry? Icon
		{
			get => (Geometry?)this.GetValue(IconProperty);
			set => this.SetValue(IconProperty, value);
		}

		/// <summary>
		/// The colour family of the icon tile. Defaults to the active brand.
		/// </summary>
		public Tint Tint
		{
			get => (Tint)this.GetValue(TintProperty);
			set => this.SetValue(TintProperty, value);
		}

		/// <inheritdoc/>
		protected override void OnPropertyChanged([CallerMemberName] string? PropertyName = null)
		{
			base.OnPropertyChanged(PropertyName);

			// The card is dimmed while the command can't run, for example while the app is offline.
			if (PropertyName == IsEnabledProperty.PropertyName && this.card is not null)
				this.card.Opacity = this.IsEnabled ? 1 : disabledOpacity;
		}

		private static void OnTextChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			ShortcutTile Shortcut = (ShortcutTile)Bindable;
			string? Text = NewValue as string;

			Shortcut.label.Text = Text;
			SemanticProperties.SetDescription(Shortcut, Text);
		}

		private static void OnIconChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((ShortcutTile)Bindable).tile.Icon = NewValue as Geometry;
		}

		private static void OnTintChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((ShortcutTile)Bindable).tile.Tint = (Tint)NewValue;
		}
	}
}
