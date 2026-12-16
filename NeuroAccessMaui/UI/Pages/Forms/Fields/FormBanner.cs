using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// A banner on a form page, in the tone of what it says: an icon, a bold first line and a text. Its tone shows in its
	/// icon and words as well as its colour.
	/// </summary>
	public class FormBanner : Border
	{
		/// <summary>
		/// See <see cref="Tone"/>.
		/// </summary>
		public static readonly BindableProperty ToneProperty = BindableProperty.Create(
			nameof(Tone),
			typeof(FormBannerTone),
			typeof(FormBanner),
			FormBannerTone.Info,
			propertyChanged: OnToneChanged);

		/// <summary>
		/// See <see cref="Title"/>.
		/// </summary>
		public static readonly BindableProperty TitleProperty = BindableProperty.Create(
			nameof(Title),
			typeof(string),
			typeof(FormBanner),
			null,
			propertyChanged: OnTextsChanged);

		/// <summary>
		/// See <see cref="Text"/>.
		/// </summary>
		public static readonly BindableProperty TextProperty = BindableProperty.Create(
			nameof(Text),
			typeof(string),
			typeof(FormBanner),
			null,
			propertyChanged: OnTextsChanged);

		/// <summary>
		/// See <see cref="AnnouncesChanges"/>.
		/// </summary>
		public static readonly BindableProperty AnnouncesChangesProperty = BindableProperty.Create(
			nameof(AnnouncesChanges),
			typeof(bool),
			typeof(FormBanner),
			false);

		private readonly Microsoft.Maui.Controls.Shapes.Path iconPath;
		private readonly Label titleLabel;
		private readonly Label textLabel;
		private bool announcePending;

		/// <summary>
		/// Creates a banner.
		/// </summary>
		public FormBanner()
		{
			this.Padding = new Thickness(12);
			this.StrokeThickness = 0;
			this.StrokeShape = KitShapes.Rounded("ButtonCornerRadius");

			this.iconPath = new Microsoft.Maui.Controls.Shapes.Path
			{
				VerticalOptions = LayoutOptions.Start
			};
			this.iconPath.SetDynamicResource(StyleProperty, "KitLineIcon");
			LineIcon.Apply(this.iconPath, 20);

			this.titleLabel = new Label
			{
				FontFamily = "HaasGroteskBold",
				LineBreakMode = LineBreakMode.WordWrap,
				IsVisible = false
			};
			this.titleLabel.SetDynamicResource(Label.FontSizeProperty, "FontSizeSm");

			this.textLabel = new Label
			{
				FontFamily = "HaasGroteskRegular",
				LineBreakMode = LineBreakMode.WordWrap,
				IsVisible = false
			};
			this.textLabel.SetDynamicResource(Label.FontSizeProperty, "FontSizeSm");

			VerticalStackLayout Texts = new()
			{
				Spacing = 4,
				VerticalOptions = LayoutOptions.Center,
				Children = { this.titleLabel, this.textLabel }
			};

			Grid Layout = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star)
				},
				ColumnSpacing = 12
			};

			Layout.Add(this.iconPath, 0, 0);
			Layout.Add(Texts, 1, 0);

			this.Content = Layout;
			this.ApplyTone();
		}

		/// <summary>
		/// The banner's tone.
		/// </summary>
		public FormBannerTone Tone
		{
			get => (FormBannerTone)this.GetValue(ToneProperty);
			set => this.SetValue(ToneProperty, value);
		}

		/// <summary>
		/// The bold first line, or null.
		/// </summary>
		public string? Title
		{
			get => (string?)this.GetValue(TitleProperty);
			set => this.SetValue(TitleProperty, value);
		}

		/// <summary>
		/// The text, or null.
		/// </summary>
		public string? Text
		{
			get => (string?)this.GetValue(TextProperty);
			set => this.SetValue(TextProperty, value);
		}

		/// <summary>
		/// If a screen reader says the banner's words when they change while it shows.
		/// </summary>
		public bool AnnouncesChanges
		{
			get => (bool)this.GetValue(AnnouncesChangesProperty);
			set => this.SetValue(AnnouncesChangesProperty, value);
		}

		private static void OnToneChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((FormBanner)Bindable).ApplyTone();
		}

		private static void OnTextsChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			FormBanner Banner = (FormBanner)Bindable;

			Banner.titleLabel.Text = Banner.Title;
			Banner.titleLabel.IsVisible = !string.IsNullOrEmpty(Banner.Title);
			Banner.textLabel.Text = Banner.Text;
			Banner.textLabel.IsVisible = !string.IsNullOrEmpty(Banner.Text);

			Banner.ScheduleAnnouncement();
		}

		/// <summary>
		/// Says the banner's words once, after the title and text have both been set.
		/// </summary>
		private void ScheduleAnnouncement()
		{
			if (!this.AnnouncesChanges || this.announcePending || this.Handler is null)
				return;

			this.announcePending = true;

			this.Dispatcher.Dispatch(() =>
			{
				this.announcePending = false;

				if (!this.IsVisible)
					return;

				string Words = string.Join(". ", new[] { this.Title, this.Text }.Where(Part => !string.IsNullOrWhiteSpace(Part)));
				ScreenReader.Announce(Words);
			});
		}

		private void ApplyTone()
		{
			Tint BannerTint = this.Tone switch
			{
				FormBannerTone.Warning => Tint.Orange,
				FormBannerTone.Error => Tint.Red,
				FormBannerTone.Success => Tint.Teal,
				_ => Tint.Blue
			};

			this.iconPath.Data = this.Tone switch
			{
				FormBannerTone.Warning => KitIcons.Warning,
				FormBannerTone.Error => KitIcons.Alert,
				FormBannerTone.Success => KitIcons.Check,
				_ => KitIcons.Info
			};

			string ContentKey = TintKeys.Content(BannerTint);

			this.SetDynamicResource(BackgroundColorProperty, TintKeys.Background(BannerTint));
			this.titleLabel.SetDynamicResource(Label.TextColorProperty, ContentKey);
			this.textLabel.SetDynamicResource(Label.TextColorProperty, ContentKey);
			this.iconPath.SetDynamicResource(Shape.StrokeProperty, ContentKey);
		}
	}
}
