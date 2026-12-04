using System.ComponentModel;
using Microsoft.Maui.Controls.Shapes;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// A person's or a thing's picture: a photo, an icon, or initials on a tint picked from a stable key. It is round, or a
	/// rounded square when it is an icon tile, and can show an online dot.
	/// </summary>
	/// <remarks>
	/// The avatar is decorative and hidden from screen readers. The row or page it sits in says whose it is.
	/// </remarks>
	public class Avatar : ContentView
	{
		/// <summary>
		/// Identifies the <see cref="Name"/> bindable property.
		/// </summary>
		public static readonly BindableProperty NameProperty = BindableProperty.Create(
			nameof(Name),
			typeof(string),
			typeof(Avatar),
			null,
			propertyChanged: OnAppearanceChanged);

		/// <summary>
		/// Identifies the <see cref="Initials"/> bindable property.
		/// </summary>
		public static readonly BindableProperty InitialsProperty = BindableProperty.Create(
			nameof(Initials),
			typeof(string),
			typeof(Avatar),
			null,
			propertyChanged: OnAppearanceChanged);

		/// <summary>
		/// Identifies the <see cref="ColorKey"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ColorKeyProperty = BindableProperty.Create(
			nameof(ColorKey),
			typeof(string),
			typeof(Avatar),
			null,
			propertyChanged: OnAppearanceChanged);

		/// <summary>
		/// Identifies the <see cref="Tint"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TintProperty = BindableProperty.Create(
			nameof(Tint),
			typeof(Tint?),
			typeof(Avatar),
			null,
			propertyChanged: OnAppearanceChanged);

		/// <summary>
		/// Identifies the <see cref="Photo"/> bindable property.
		/// </summary>
		public static readonly BindableProperty PhotoProperty = BindableProperty.Create(
			nameof(Photo),
			typeof(ImageSource),
			typeof(Avatar),
			null,
			propertyChanged: OnAppearanceChanged);

		/// <summary>
		/// Identifies the <see cref="Icon"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IconProperty = BindableProperty.Create(
			nameof(Icon),
			typeof(Geometry),
			typeof(Avatar),
			null,
			propertyChanged: OnAppearanceChanged);

		/// <summary>
		/// Identifies the <see cref="Size"/> bindable property.
		/// </summary>
		public static readonly BindableProperty SizeProperty = BindableProperty.Create(
			nameof(Size),
			typeof(AvatarSize),
			typeof(Avatar),
			AvatarSize.Medium,
			propertyChanged: OnSizeChanged);

		/// <summary>
		/// Identifies the <see cref="IsTile"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IsTileProperty = BindableProperty.Create(
			nameof(IsTile),
			typeof(bool),
			typeof(Avatar),
			false,
			propertyChanged: OnSizeChanged);

		/// <summary>
		/// Identifies the <see cref="ShowsStatus"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ShowsStatusProperty = BindableProperty.Create(
			nameof(ShowsStatus),
			typeof(bool),
			typeof(Avatar),
			false,
			propertyChanged: OnStatusChanged);

		/// <summary>
		/// Identifies the <see cref="StatusColor"/> bindable property.
		/// </summary>
		public static readonly BindableProperty StatusColorProperty = BindableProperty.Create(
			nameof(StatusColor),
			typeof(Color),
			typeof(Avatar),
			null,
			propertyChanged: OnStatusChanged);

		/// <summary>
		/// Identifies the <see cref="StatusColorKey"/> bindable property.
		/// </summary>
		public static readonly BindableProperty StatusColorKeyProperty = BindableProperty.Create(
			nameof(StatusColorKey),
			typeof(string),
			typeof(Avatar),
			null,
			propertyChanged: OnStatusChanged);

		private readonly Grid root;
		private readonly Border shape;
		private readonly Label initialsLabel;
		private readonly Microsoft.Maui.Controls.Shapes.Path iconPath;
		private readonly Image photo;
		private readonly Border statusDot;

		/// <summary>
		/// Creates an avatar.
		/// </summary>
		public Avatar()
		{
			this.HorizontalOptions = LayoutOptions.Start;
			this.VerticalOptions = LayoutOptions.Center;
			this.InputTransparent = true;
			AutomationProperties.SetIsInAccessibleTree(this, false);

			// The initials are a picture of the name, sized to the avatar, so they don't grow with the phone's text size.
			this.initialsLabel = new Label
			{
				FontFamily = "SpaceGroteskSemiBold",
				FontAutoScalingEnabled = false,
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.Center,
				LineBreakMode = LineBreakMode.NoWrap
			};
			AutomationProperties.SetIsInAccessibleTree(this.initialsLabel, false);

			this.iconPath = new Microsoft.Maui.Controls.Shapes.Path();
			this.iconPath.SetDynamicResource(StyleProperty, "KitLineIcon");

			this.photo = new Image { Aspect = Aspect.AspectFill };
			AutomationProperties.SetIsInAccessibleTree(this.photo, false);

			this.shape = new Border
			{
				StrokeThickness = 0,
				Padding = 0,
				Content = new Grid { Children = { this.initialsLabel, this.iconPath, this.photo } }
			};

			this.statusDot = new Border
			{
				HorizontalOptions = LayoutOptions.End,
				VerticalOptions = LayoutOptions.End,
				StrokeThickness = 2,
				StrokeShape = new Ellipse(),
				IsVisible = false
			};
			this.statusDot.SetDynamicResource(Border.StrokeProperty, "SurfaceElevation1WL");

			this.root = new Grid { Children = { this.shape, this.statusDot } };
			this.Content = this.root;

			this.ApplySize();
			this.ApplyAppearance();
		}

		/// <summary>
		/// The name the initials are made from.
		/// </summary>
		public string? Name
		{
			get => (string?)this.GetValue(NameProperty);
			set => this.SetValue(NameProperty, value);
		}

		/// <summary>
		/// Text shown instead of initials made from <see cref="Name"/>, such as a localized "Me".
		/// </summary>
		public string? Initials
		{
			get => (string?)this.GetValue(InitialsProperty);
			set => this.SetValue(InitialsProperty, value);
		}

		/// <summary>
		/// A stable key the tint is picked from, such as the person's address. Without it the name is used.
		/// </summary>
		public string? ColorKey
		{
			get => (string?)this.GetValue(ColorKeyProperty);
			set => this.SetValue(ColorKeyProperty, value);
		}

		/// <summary>
		/// A tint to use instead of the one picked from <see cref="ColorKey"/>, or null to pick one.
		/// </summary>
		[TypeConverter(typeof(NullableEnumTypeConverter<Tint>))]
		public Tint? Tint
		{
			get => (Tint?)this.GetValue(TintProperty);
			set => this.SetValue(TintProperty, value);
		}

		/// <summary>
		/// A photo, shown instead of initials or an icon.
		/// </summary>
		public ImageSource? Photo
		{
			get => (ImageSource?)this.GetValue(PhotoProperty);
			set => this.SetValue(PhotoProperty, value);
		}

		/// <summary>
		/// An icon shown instead of initials, in SVG path syntax on a 24 by 24 grid.
		/// </summary>
		[TypeConverter(typeof(PathGeometryConverter))]
		public Geometry? Icon
		{
			get => (Geometry?)this.GetValue(IconProperty);
			set => this.SetValue(IconProperty, value);
		}

		/// <summary>
		/// How big the avatar is.
		/// </summary>
		public AvatarSize Size
		{
			get => (AvatarSize)this.GetValue(SizeProperty);
			set => this.SetValue(SizeProperty, value);
		}

		/// <summary>
		/// If the avatar is a rounded square, as for icon tiles and groups, instead of a circle.
		/// </summary>
		public bool IsTile
		{
			get => (bool)this.GetValue(IsTileProperty);
			set => this.SetValue(IsTileProperty, value);
		}

		/// <summary>
		/// If the online dot is shown.
		/// </summary>
		public bool ShowsStatus
		{
			get => (bool)this.GetValue(ShowsStatusProperty);
			set => this.SetValue(ShowsStatusProperty, value);
		}

		/// <summary>
		/// The colour of the online dot.
		/// </summary>
		/// <remarks>
		/// A colour value stays the same when the theme changes, unless it is set with a dynamic resource. A view model that
		/// picks the colour sets <see cref="StatusColorKey"/> instead.
		/// </remarks>
		public Color? StatusColor
		{
			get => (Color?)this.GetValue(StatusColorProperty);
			set => this.SetValue(StatusColorProperty, value);
		}

		/// <summary>
		/// The resource key of the online dot's colour, such as <c>TnPSuccessFigureWL</c>. The dot follows the theme when it
		/// changes. When set, it is used instead of <see cref="StatusColor"/>; set one or the other on an avatar, not both.
		/// </summary>
		public string? StatusColorKey
		{
			get => (string?)this.GetValue(StatusColorKeyProperty);
			set => this.SetValue(StatusColorKeyProperty, value);
		}

		/// <summary>
		/// The width and height of an avatar of a size.
		/// </summary>
		/// <param name="Value">The size.</param>
		/// <returns>The width and height, in device-independent units.</returns>
		public static double Dimension(AvatarSize Value)
		{
			return Value switch
			{
				AvatarSize.Small => 40,
				AvatarSize.Large => 48,
				AvatarSize.ExtraLarge => 56,
				AvatarSize.Hero => 88,
				AvatarSize.Portrait => 72,
				AvatarSize.PortraitLarge => 96,
				_ => 44
			};
		}

		/// <summary>
		/// The height of an avatar of a size. Only the portrait sizes are taller than wide.
		/// </summary>
		/// <param name="Value">The size.</param>
		/// <returns>The height, in device-independent units.</returns>
		public static double HeightOf(AvatarSize Value)
		{
			return Value switch
			{
				AvatarSize.Portrait => 90,
				AvatarSize.PortraitLarge => 120,
				_ => Dimension(Value)
			};
		}

		private static void OnAppearanceChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((Avatar)Bindable).ApplyAppearance();
		}

		private static void OnSizeChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((Avatar)Bindable).ApplySize();
		}

		private static void OnStatusChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			Avatar Avatar = (Avatar)Bindable;
			string? Key = Avatar.StatusColorKey;

			Avatar.statusDot.IsVisible = Avatar.ShowsStatus && (!string.IsNullOrEmpty(Key) || Avatar.StatusColor is not null);

			if (!string.IsNullOrEmpty(Key))
				Avatar.statusDot.SetDynamicResource(VisualElement.BackgroundColorProperty, Key);
			else
				Avatar.statusDot.BackgroundColor = Avatar.StatusColor;
		}

		/// <summary>
		/// Sizes the shape, the text and the online dot.
		/// </summary>
		private void ApplySize()
		{
			AvatarSize Size = this.Size;
			double Side = Dimension(Size);

			this.root.WidthRequest = Side;
			this.root.HeightRequest = HeightOf(Size);

			bool IsPortrait = Size is AvatarSize.Portrait or AvatarSize.PortraitLarge;
			this.shape.StrokeShape = this.IsTile || IsPortrait ? KitShapes.Rounded(TileRadiusKey(Size)) : new RoundRectangle { CornerRadius = Side / 2 };

			this.initialsLabel.SetDynamicResource(Label.FontSizeProperty, InitialsFontSizeKey(Size));

			double IconSide = Size is AvatarSize.Hero or AvatarSize.Portrait or AvatarSize.PortraitLarge ? 40 : Size is AvatarSize.ExtraLarge ? 28 : 22;
			LineIcon.Apply(this.iconPath, IconSide);

			double DotSide = Size >= AvatarSize.ExtraLarge ? 16 : 12;
			this.statusDot.WidthRequest = DotSide;
			this.statusDot.HeightRequest = DotSide;
		}

		/// <summary>
		/// Shows the photo, the icon or the initials, on the tint.
		/// </summary>
		private void ApplyAppearance()
		{
			Tint Tint = this.Tint ?? AvatarPalette.TintFor(this.ColorKey ?? this.Name);
			this.shape.SetDynamicResource(BackgroundColorProperty, TintKeys.Background(Tint));
			this.initialsLabel.SetDynamicResource(Label.TextColorProperty, TintKeys.Content(Tint));
			this.iconPath.SetDynamicResource(Shape.StrokeProperty, TintKeys.Content(Tint));

			string Text = string.IsNullOrEmpty(this.Initials) ? AvatarInitials.From(this.Name) : this.Initials;
			bool HasPhoto = this.Photo is not null;
			bool ShowsIcon = !HasPhoto && (this.Icon is not null || string.IsNullOrEmpty(Text));

			this.photo.Source = this.Photo;
			this.photo.IsVisible = HasPhoto;
			this.iconPath.Data = this.Icon ?? KitIcons.Person;
			this.iconPath.IsVisible = ShowsIcon;

			// A filled icon, such as the symbol of a kind of QR code, is painted in the tint's colour instead of drawn in lines.
			if (this.Icon is Geometry Shown && KitIcons.IsFilled(Shown))
			{
				this.iconPath.SetDynamicResource(Shape.FillProperty, TintKeys.Content(Tint));
				this.iconPath.StrokeThickness = 0;
			}
			else
			{
				this.iconPath.Fill = null;
				this.iconPath.ClearValue(Shape.StrokeThicknessProperty);
			}
			this.initialsLabel.Text = Text;
			this.initialsLabel.IsVisible = !HasPhoto && !ShowsIcon;
		}

		/// <summary>
		/// The radius token of an icon tile of a size.
		/// </summary>
		/// <param name="Value">The size.</param>
		/// <returns>The token.</returns>
		private static string TileRadiusKey(AvatarSize Value)
		{
			return Value switch
			{
				AvatarSize.Large => "ButtonCornerRadius",
				AvatarSize.ExtraLarge => "LargeCornerRadius",
				AvatarSize.Hero => "CardCornerRadius",
				AvatarSize.PortraitLarge => "ButtonCornerRadius",
				_ => "TileCornerRadius"
			};
		}

		/// <summary>
		/// The type scale key of the initials of an avatar of a size.
		/// </summary>
		/// <param name="Value">The size.</param>
		/// <returns>The key.</returns>
		private static string InitialsFontSizeKey(AvatarSize Value)
		{
			return Value switch
			{
				AvatarSize.Large => "FontSizeLg",
				AvatarSize.ExtraLarge => "FontSize2xl",
				AvatarSize.Hero => "FontSize7xl",
				AvatarSize.Portrait => "FontSize5xl",
				AvatarSize.PortraitLarge => "FontSize7xl",
				_ => "FontSizeMd"
			};
		}
	}
}
