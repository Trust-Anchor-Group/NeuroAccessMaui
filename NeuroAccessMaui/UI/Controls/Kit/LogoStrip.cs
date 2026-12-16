using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// A strip that shows a logo of any shape whole, on a plate it stands out on: dark for a mostly light logo, such as a
	/// white one, and light for a mostly dark one. It is as wide as its parent and as high as the <c>LogoStripHeight</c>
	/// token, and sits at the top of a card.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The logo is fitted inside the strip's padding without being cropped or stretched, and sits at the start: a wide logo
	/// fills the width up to the strip's height, and a square one sits at the strip's height. The width and height a
	/// service declares for its logo size its box before it loads; once loaded, the logo is sized by its real shape.
	/// </para>
	/// <para>
	/// Until the logo has loaded, the strip shows the initials of <see cref="Name"/> on a neutral plate. The logo is then
	/// read into a small picture and its plate picked from its pixels by <see cref="ILogoImageService"/>, off the main
	/// thread; only that small picture is shown. Without a web address, or when the logo can't be loaded, is refused by
	/// <see cref="ImageLimits"/> or <see cref="LogoLimits"/> or can't be read, the strip hides itself and
	/// <see cref="ShowsLogo"/> turns false, so the parent can show something else instead. The strip shows and hides
	/// itself, so don't set its visibility.
	/// </para>
	/// <para>
	/// The strip is decorative and hidden from screen readers, and lets taps through: the card or page it sits in says what
	/// the logo is.
	/// </para>
	/// </remarks>
	public class LogoStrip : ContentView
	{
		/// <summary>
		/// The space between the strip's sides and the logo.
		/// </summary>
		private const double sideInset = 16;

		/// <summary>
		/// The space between the strip's top and bottom and the logo.
		/// </summary>
		private const double endInset = 12;

		/// <summary>
		/// Identifies the <see cref="LogoUrl"/> bindable property.
		/// </summary>
		public static readonly BindableProperty LogoUrlProperty = BindableProperty.Create(
			nameof(LogoUrl),
			typeof(string),
			typeof(LogoStrip),
			null,
			propertyChanged: OnLogoUrlChanged);

		/// <summary>
		/// Identifies the <see cref="LogoWidth"/> bindable property.
		/// </summary>
		public static readonly BindableProperty LogoWidthProperty = BindableProperty.Create(
			nameof(LogoWidth),
			typeof(int),
			typeof(LogoStrip),
			0,
			propertyChanged: OnLogoSizeChanged);

		/// <summary>
		/// Identifies the <see cref="LogoHeight"/> bindable property.
		/// </summary>
		public static readonly BindableProperty LogoHeightProperty = BindableProperty.Create(
			nameof(LogoHeight),
			typeof(int),
			typeof(LogoStrip),
			0,
			propertyChanged: OnLogoSizeChanged);

		/// <summary>
		/// Identifies the <see cref="Name"/> bindable property.
		/// </summary>
		public static readonly BindableProperty NameProperty = BindableProperty.Create(
			nameof(Name),
			typeof(string),
			typeof(LogoStrip),
			null,
			propertyChanged: OnNameChanged);

		/// <summary>
		/// Identifies the read-only <see cref="ShowsLogo"/> bindable property's key.
		/// </summary>
		private static readonly BindablePropertyKey showsLogoPropertyKey = BindableProperty.CreateReadOnly(
			nameof(ShowsLogo),
			typeof(bool),
			typeof(LogoStrip),
			false);

		/// <summary>
		/// Identifies the read-only <see cref="ShowsLogo"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ShowsLogoProperty = showsLogoPropertyKey.BindableProperty;

		private readonly Label initialsLabel;
		private readonly Image image;

		/// <summary>
		/// The logo that has loaded for the current address, or null while it loads or when there is none.
		/// </summary>
		private LogoImage? logo;

		/// <summary>
		/// Counts the addresses the strip has been given, so a logo that finishes loading after the address changed is
		/// dropped.
		/// </summary>
		private int loadVersion;

		/// <summary>
		/// Creates a logo strip.
		/// </summary>
		public LogoStrip()
		{
			this.IsVisible = false;
			this.InputTransparent = true;
			this.SetDynamicResource(HeightRequestProperty, "LogoStripHeight");
			AutomationProperties.SetIsInAccessibleTree(this, false);

			// The initials stand in for the logo while it loads. They are a picture of the name, sized to the strip, so they
			// don't grow with the phone's text size.
			this.initialsLabel = new Label
			{
				FontFamily = "SpaceGroteskSemiBold",
				FontAutoScalingEnabled = false,
				HorizontalOptions = LayoutOptions.Start,
				VerticalOptions = LayoutOptions.Center,
				LineBreakMode = LineBreakMode.NoWrap
			};
			this.initialsLabel.SetDynamicResource(Label.FontSizeProperty, "FontSize2xl");
			this.initialsLabel.SetDynamicResource(Label.TextColorProperty, TintKeys.Content(Tint.Grey));
			AutomationProperties.SetIsInAccessibleTree(this.initialsLabel, false);

			this.image = new Image
			{
				Aspect = Aspect.AspectFit,
				HorizontalOptions = LayoutOptions.Start,
				VerticalOptions = LayoutOptions.Center,
				IsVisible = false
			};
			AutomationProperties.SetIsInAccessibleTree(this.image, false);

			this.Content = new Grid
			{
				Padding = new Thickness(sideInset, endInset),
				Children = { this.initialsLabel, this.image }
			};

			this.SizeChanged += this.OnStripSizeChanged;
			this.ApplyPlate(LogoPlate.Neutral);
		}

		/// <summary>
		/// The logo's web address, or null when there is no logo. Only http and https addresses are loaded.
		/// </summary>
		public string? LogoUrl
		{
			get => (string?)this.GetValue(LogoUrlProperty);
			set => this.SetValue(LogoUrlProperty, value);
		}

		/// <summary>
		/// The logo's width, in pixels, as its owner declares it, or 0 when it is not known. With <see cref="LogoHeight"/>,
		/// it sizes the logo before it loads.
		/// </summary>
		public int LogoWidth
		{
			get => (int)this.GetValue(LogoWidthProperty);
			set => this.SetValue(LogoWidthProperty, value);
		}

		/// <summary>
		/// The logo's height, in pixels, as its owner declares it, or 0 when it is not known.
		/// </summary>
		public int LogoHeight
		{
			get => (int)this.GetValue(LogoHeightProperty);
			set => this.SetValue(LogoHeightProperty, value);
		}

		/// <summary>
		/// The name of what the logo stands for. Its initials show while the logo loads.
		/// </summary>
		public string? Name
		{
			get => (string?)this.GetValue(NameProperty);
			set => this.SetValue(NameProperty, value);
		}

		/// <summary>
		/// If the strip shows: it has a web address whose logo is loading or has loaded. It turns false when there is no
		/// address, or the logo can't be loaded or read.
		/// </summary>
		public bool ShowsLogo
		{
			get => (bool)this.GetValue(ShowsLogoProperty);
			private set => this.SetValue(showsLogoPropertyKey, value);
		}

		private static void OnLogoUrlChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((LogoStrip)Bindable).Reload();
		}

		private static void OnLogoSizeChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((LogoStrip)Bindable).PlaceLogo();
		}

		private static void OnNameChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((LogoStrip)Bindable).initialsLabel.Text = AvatarInitials.From(NewValue as string);
		}

		private void OnStripSizeChanged(object? Sender, EventArgs Args)
		{
			this.PlaceLogo();
		}

		/// <summary>
		/// Starts over with the current address: shows the strip with the initials on the neutral plate, and loads the logo,
		/// or hides the strip when there is no web address.
		/// </summary>
		private void Reload()
		{
			int Version = ++this.loadVersion;
			string? Url = this.LogoUrl;
			bool HasAddress = LogoRules.IsWebAddress(Url);

			this.logo = null;
			this.image.Source = null;
			this.ShowsLogo = HasAddress;
			this.IsVisible = HasAddress;
			this.PlaceLogo();

			if (HasAddress && Url is not null)
				_ = this.LoadAsync(Url, Version);
		}

		/// <summary>
		/// Loads the logo, and shows it, or hides the strip when it can't be loaded. A logo whose address has changed
		/// meanwhile is dropped.
		/// </summary>
		/// <param name="Url">The logo's web address.</param>
		/// <param name="Version">The address's number, from <see cref="loadVersion"/>.</param>
		private async Task LoadAsync(string Url, int Version)
		{
			try
			{
				ILogoImageService Logos = ServiceRef.Provider.GetRequiredService<ILogoImageService>();
				LogoImage? Loaded = await Logos.LoadAsync(Url);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (Version == this.loadVersion)
						this.ShowLoaded(Loaded);
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Shows a logo that has loaded, or hides the strip when there is none.
		/// </summary>
		/// <param name="Loaded">The logo, or null when it couldn't be loaded or read.</param>
		private void ShowLoaded(LogoImage? Loaded)
		{
			this.logo = Loaded;

			if (Loaded is null)
			{
				this.image.Source = null;
				this.ShowsLogo = false;
				this.IsVisible = false;
				return;
			}

			byte[] Data = Loaded.Data;
			this.image.Source = ImageSource.FromStream(() => new MemoryStream(Data));
			this.PlaceLogo();
		}

		/// <summary>
		/// Sizes the logo to fit the strip, and shows it on its plate once it has loaded and the strip has a size. Until then
		/// the initials show on the neutral plate.
		/// </summary>
		/// <remarks>
		/// A loaded logo is sized by its real shape. The declared size only sizes the logo's box before it loads, so a wrong
		/// declaration can't shrink, move or hide the logo.
		/// </remarks>
		private void PlaceLogo()
		{
			(double Width, double Height) Box = (0, 0);

			if (this.Width > 0 && this.Height > 0)
			{
				double MaxWidth = this.Width - 2 * sideInset;
				double MaxHeight = this.Height - 2 * endInset;

				if (this.logo is not null)
					Box = LogoRules.Fit(this.logo.PixelWidth, this.logo.PixelHeight, MaxWidth, MaxHeight);
				else if (LogoRules.HasSize(this.LogoWidth, this.LogoHeight))
					Box = LogoRules.Fit(this.LogoWidth, this.LogoHeight, MaxWidth, MaxHeight);
			}

			bool HasBox = Box.Width > 0 && Box.Height > 0;
			if (HasBox)
			{
				this.image.WidthRequest = Box.Width;
				this.image.HeightRequest = Box.Height;
			}

			bool ShowsImage = HasBox && this.logo is not null;
			this.image.IsVisible = ShowsImage;
			this.initialsLabel.IsVisible = !ShowsImage;
			this.ApplyPlate(ShowsImage && this.logo is not null ? this.logo.Plate : LogoPlate.Neutral);
		}

		/// <summary>
		/// Colours the strip with a plate's theme colour, so it follows light and dark mode.
		/// </summary>
		/// <param name="Plate">The plate.</param>
		private void ApplyPlate(LogoPlate Plate)
		{
			string Key = Plate switch
			{
				LogoPlate.Dark => "LogoPlateDarkWL",
				LogoPlate.Light => "LogoPlateLightWL",
				_ => TintKeys.Background(Tint.Grey)
			};

			this.SetDynamicResource(BackgroundColorProperty, Key);
		}
	}
}
