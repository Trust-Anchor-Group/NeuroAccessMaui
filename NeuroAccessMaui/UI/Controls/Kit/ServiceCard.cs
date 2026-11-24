using System.ComponentModel;
using Microsoft.Maui.Controls.Shapes;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// A service the user can pick, as a card of its own: the service's logo in a strip across the top, fitted whole
	/// whatever its shape, and under it the title, an optional status, a line about the service and a chevron. The whole
	/// card is one button, and grows with the text.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The logo shows in a <see cref="LogoStrip"/>, which sizes it from <see cref="LogoWidth"/> and <see cref="LogoHeight"/>
	/// before it loads, and puts it on a dark or a light plate depending on its colours. A service without a logo, or with
	/// one that can't be loaded, has no strip: the card shows an icon tile beside the title instead, with
	/// <see cref="Icon"/>, or else the title's initials.
	/// </para>
	/// <para>
	/// Screen readers read the title and the status as the card's name, and the subtitle as a hint. The logo is not read.
	/// </para>
	/// </remarks>
	public class ServiceCard : TemplatedButton
	{
		/// <summary>
		/// The card's smallest height under the strip, when it shows the logo.
		/// </summary>
		private const double heightUnderLogo = 56;

		/// <summary>
		/// The card's smallest height without the strip, the same as a list row's.
		/// </summary>
		private const double heightWithoutLogo = 72;

		/// <summary>
		/// Identifies the <see cref="Title"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TitleProperty = BindableProperty.Create(
			nameof(Title),
			typeof(string),
			typeof(ServiceCard),
			string.Empty,
			propertyChanged: OnTitleChanged);

		/// <summary>
		/// Identifies the <see cref="Subtitle"/> bindable property.
		/// </summary>
		public static readonly BindableProperty SubtitleProperty = BindableProperty.Create(
			nameof(Subtitle),
			typeof(string),
			typeof(ServiceCard),
			null,
			propertyChanged: OnSubtitleChanged);

		/// <summary>
		/// Identifies the <see cref="LogoUrl"/> bindable property.
		/// </summary>
		public static readonly BindableProperty LogoUrlProperty = BindableProperty.Create(
			nameof(LogoUrl),
			typeof(string),
			typeof(ServiceCard),
			null,
			propertyChanged: OnLogoUrlChanged);

		/// <summary>
		/// Identifies the <see cref="LogoWidth"/> bindable property.
		/// </summary>
		public static readonly BindableProperty LogoWidthProperty = BindableProperty.Create(
			nameof(LogoWidth),
			typeof(int),
			typeof(ServiceCard),
			0,
			propertyChanged: OnLogoWidthChanged);

		/// <summary>
		/// Identifies the <see cref="LogoHeight"/> bindable property.
		/// </summary>
		public static readonly BindableProperty LogoHeightProperty = BindableProperty.Create(
			nameof(LogoHeight),
			typeof(int),
			typeof(ServiceCard),
			0,
			propertyChanged: OnLogoHeightChanged);

		/// <summary>
		/// Identifies the <see cref="ShowsChevron"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ShowsChevronProperty = BindableProperty.Create(
			nameof(ShowsChevron),
			typeof(bool),
			typeof(ServiceCard),
			true,
			propertyChanged: OnShowsChevronChanged);

		/// <summary>
		/// Identifies the <see cref="Badge"/> bindable property.
		/// </summary>
		public static readonly BindableProperty BadgeProperty = BindableProperty.Create(
			nameof(Badge),
			typeof(string),
			typeof(ServiceCard),
			null,
			propertyChanged: OnBadgeChanged);

		/// <summary>
		/// Identifies the <see cref="BadgeTint"/> bindable property.
		/// </summary>
		public static readonly BindableProperty BadgeTintProperty = BindableProperty.Create(
			nameof(BadgeTint),
			typeof(Tint),
			typeof(ServiceCard),
			Tint.Grey,
			propertyChanged: OnBadgeTintChanged);

		/// <summary>
		/// Identifies the <see cref="Icon"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IconProperty = BindableProperty.Create(
			nameof(Icon),
			typeof(Geometry),
			typeof(ServiceCard),
			null,
			propertyChanged: OnIconChanged);

		/// <summary>
		/// Identifies the <see cref="IconTint"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IconTintProperty = BindableProperty.Create(
			nameof(IconTint),
			typeof(Tint?),
			typeof(ServiceCard),
			null,
			propertyChanged: OnIconTintChanged);

		/// <summary>
		/// Identifies the <see cref="LogoAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty LogoAutomationIdProperty = BindableProperty.Create(
			nameof(LogoAutomationId),
			typeof(string),
			typeof(ServiceCard),
			null,
			propertyChanged: OnLogoAutomationIdChanged);

		private readonly LogoStrip strip;
		private readonly Grid body;
		private readonly Avatar tile;
		private readonly Label titleLabel;
		private readonly StatusChip badgeChip;
		private readonly Label subtitleLabel;
		private readonly Microsoft.Maui.Controls.Shapes.Path chevron;

		/// <summary>
		/// Creates a service card.
		/// </summary>
		public ServiceCard()
		{
			this.strip = new LogoStrip();
			this.strip.PropertyChanged += this.OnStripPropertyChanged;

			// The tile stands in for the logo when there is none. The margins, rather than the grid's column spacing, keep
			// the space beside the tile and the chevron, so a hidden one leaves no gap.
			this.tile = new Avatar
			{
				IsTile = true,
				Size = AvatarSize.Small,
				Margin = new Thickness(0, 0, 12, 0)
			};

			this.titleLabel = new Label
			{
				FontFamily = "HaasGroteskMedium",
				LineBreakMode = LineBreakMode.WordWrap
			};
			this.titleLabel.SetDynamicResource(Label.FontSizeProperty, "FontSizeLg");
			this.titleLabel.SetDynamicResource(Label.TextColorProperty, "ContentPrimaryWL");

			this.badgeChip = new StatusChip
			{
				VerticalOptions = LayoutOptions.Start,
				Margin = new Thickness(8, 0, 0, 0),
				Tint = Tint.Grey,
				IsVisible = false
			};

			// The title takes the room the status leaves, and wraps; the status stays at the end of the title's first line.
			Grid TitleRow = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Star),
					new ColumnDefinition(GridLength.Auto)
				},
				ColumnSpacing = 0
			};
			TitleRow.Add(this.titleLabel, 0, 0);
			TitleRow.Add(this.badgeChip, 1, 0);

			this.subtitleLabel = new Label
			{
				FontFamily = "HaasGroteskRegular",
				LineBreakMode = LineBreakMode.WordWrap,
				IsVisible = false
			};
			this.subtitleLabel.SetDynamicResource(Label.FontSizeProperty, "FontSizeSm");
			this.subtitleLabel.SetDynamicResource(Label.TextColorProperty, "ContentSecondaryWL");

			this.chevron = new Microsoft.Maui.Controls.Shapes.Path
			{
				VerticalOptions = LayoutOptions.Center,
				Margin = new Thickness(12, 0, 0, 0),
				Data = KitIcons.Chevron
			};
			this.chevron.SetDynamicResource(StyleProperty, "KitLineIcon");
			this.chevron.SetDynamicResource(Shape.StrokeProperty, "ContentSecondaryWL");
			LineIcon.Apply(this.chevron, 20);

			this.body = new Grid
			{
				Padding = new Thickness(16, 12),
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star),
					new ColumnDefinition(GridLength.Auto)
				},
				ColumnSpacing = 0
			};
			this.body.Add(this.tile, 0, 0);
			this.body.Add(new VerticalStackLayout
			{
				VerticalOptions = LayoutOptions.Center,
				Spacing = 4,
				Children = { TitleRow, this.subtitleLabel }
			}, 1, 0);
			this.body.Add(this.chevron, 2, 0);

			Border Card = new()
			{
				Padding = 0,
				StrokeShape = KitShapes.Rounded("CardCornerRadius"),
				InputTransparent = true,
				Content = new VerticalStackLayout
				{
					Spacing = 0,
					Children = { this.strip, this.body }
				}
			};
			Card.SetDynamicResource(BackgroundColorProperty, "SurfaceElevation1WL");
			Card.SetDynamicResource(Border.StrokeProperty, "SurfaceDividerWL");
			Card.SetDynamicResource(Border.StrokeThicknessProperty, "ThinStrokeThickness");

			this.Content = Card;
			this.ApplyLogoState();
		}

		/// <summary>
		/// The service's name.
		/// </summary>
		public string Title
		{
			get => (string)this.GetValue(TitleProperty);
			set => this.SetValue(TitleProperty, value);
		}

		/// <summary>
		/// A line about the service, under the title, or null or empty for none.
		/// </summary>
		public string? Subtitle
		{
			get => (string?)this.GetValue(SubtitleProperty);
			set => this.SetValue(SubtitleProperty, value);
		}

		/// <summary>
		/// The web address of the service's logo, or null when it has none. Only http and https addresses are loaded.
		/// </summary>
		public string? LogoUrl
		{
			get => (string?)this.GetValue(LogoUrlProperty);
			set => this.SetValue(LogoUrlProperty, value);
		}

		/// <summary>
		/// The logo's width, in pixels, as the service declares it, or 0 when it doesn't. With <see cref="LogoHeight"/>, it
		/// sizes the logo before it loads.
		/// </summary>
		public int LogoWidth
		{
			get => (int)this.GetValue(LogoWidthProperty);
			set => this.SetValue(LogoWidthProperty, value);
		}

		/// <summary>
		/// The logo's height, in pixels, as the service declares it, or 0 when it doesn't.
		/// </summary>
		public int LogoHeight
		{
			get => (int)this.GetValue(LogoHeightProperty);
			set => this.SetValue(LogoHeightProperty, value);
		}

		/// <summary>
		/// If the chevron shows at the end, as it does by default, for a card that opens another page.
		/// </summary>
		public bool ShowsChevron
		{
			get => (bool)this.GetValue(ShowsChevronProperty);
			set => this.SetValue(ShowsChevronProperty, value);
		}

		/// <summary>
		/// A short status at the end of the title's line, such as "In progress", or null or empty for none. It is read with
		/// the title.
		/// </summary>
		public string? Badge
		{
			get => (string?)this.GetValue(BadgeProperty);
			set => this.SetValue(BadgeProperty, value);
		}

		/// <summary>
		/// The colour family of the status, grey by default. The status's words say what it is, so it is never told by colour
		/// alone.
		/// </summary>
		public Tint BadgeTint
		{
			get => (Tint)this.GetValue(BadgeTintProperty);
			set => this.SetValue(BadgeTintProperty, value);
		}

		/// <summary>
		/// The icon of the tile shown instead of a logo, in SVG path syntax on a 24 by 24 grid. Without it, the tile shows the
		/// title's initials.
		/// </summary>
		[TypeConverter(typeof(PathGeometryConverter))]
		public Geometry? Icon
		{
			get => (Geometry?)this.GetValue(IconProperty);
			set => this.SetValue(IconProperty, value);
		}

		/// <summary>
		/// The tint of the tile shown instead of a logo, or null to pick one from the title.
		/// </summary>
		[TypeConverter(typeof(NullableEnumTypeConverter<Tint>))]
		public Tint? IconTint
		{
			get => (Tint?)this.GetValue(IconTintProperty);
			set => this.SetValue(IconTintProperty, value);
		}

		/// <summary>
		/// The automation id of the logo strip. The strip has it only while it shows, so a test can tell a card with a logo
		/// from one with the tile.
		/// </summary>
		public string? LogoAutomationId
		{
			get => (string?)this.GetValue(LogoAutomationIdProperty);
			set => this.SetValue(LogoAutomationIdProperty, value);
		}

		private static void OnTitleChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			ServiceCard Card = (ServiceCard)Bindable;
			string? Title = NewValue as string;

			Card.titleLabel.Text = Title;
			Card.tile.Name = Title;
			Card.strip.Name = Title;
			Card.UpdateSpokenText();
		}

		private static void OnSubtitleChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			ServiceCard Card = (ServiceCard)Bindable;
			string? Subtitle = NewValue as string;

			Card.subtitleLabel.Text = Subtitle;
			Card.subtitleLabel.IsVisible = !string.IsNullOrEmpty(Subtitle);
			Card.UpdateSpokenText();
		}

		private static void OnLogoUrlChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((ServiceCard)Bindable).strip.LogoUrl = NewValue as string;
		}

		private static void OnLogoWidthChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((ServiceCard)Bindable).strip.LogoWidth = (int)NewValue;
		}

		private static void OnLogoHeightChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((ServiceCard)Bindable).strip.LogoHeight = (int)NewValue;
		}

		private static void OnShowsChevronChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((ServiceCard)Bindable).chevron.IsVisible = (bool)NewValue;
		}

		private static void OnBadgeChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			ServiceCard Card = (ServiceCard)Bindable;
			string? Badge = NewValue as string;

			Card.badgeChip.Text = Badge ?? string.Empty;
			Card.badgeChip.IsVisible = !string.IsNullOrEmpty(Badge);
			Card.UpdateSpokenText();
		}

		private static void OnBadgeTintChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((ServiceCard)Bindable).badgeChip.Tint = (Tint)NewValue;
		}

		private static void OnIconChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((ServiceCard)Bindable).tile.Icon = NewValue as Geometry;
		}

		private static void OnIconTintChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((ServiceCard)Bindable).tile.Tint = (Tint?)NewValue;
		}

		private static void OnLogoAutomationIdChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			ServiceCard Card = (ServiceCard)Bindable;
			KitAutomation.Forward(Card.strip, NewValue as string);
		}

		private void OnStripPropertyChanged(object? Sender, PropertyChangedEventArgs Args)
		{
			if (Args.PropertyName == LogoStrip.ShowsLogoProperty.PropertyName)
				this.ApplyLogoState();
		}

		/// <summary>
		/// Shows the tile when the strip doesn't show, and gives the card the height that goes with each.
		/// </summary>
		private void ApplyLogoState()
		{
			bool ShowsLogo = this.strip.ShowsLogo;

			this.tile.IsVisible = !ShowsLogo;
			this.body.MinimumHeightRequest = ShowsLogo ? heightUnderLogo : heightWithoutLogo;
		}

		/// <summary>
		/// Tells screen readers the card's title and status as its name, and the subtitle as a hint.
		/// </summary>
		private void UpdateSpokenText()
		{
			string Description = string.IsNullOrEmpty(this.Badge) ? this.Title : this.Title + ", " + this.Badge;

			SemanticProperties.SetDescription(this, Description);
			SemanticProperties.SetHint(this, this.Subtitle ?? string.Empty);
		}
	}
}
