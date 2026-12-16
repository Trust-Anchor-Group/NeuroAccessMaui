using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui.Controls.Shapes;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// A tinted box with an icon and a short text that explains something on a page, with an optional action at the end,
	/// such as "Try again". The text wraps, so the banner grows with large text.
	/// </summary>
	public class InfoBanner : Border
	{
		/// <summary>
		/// Identifies the <see cref="Text"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TextProperty = BindableProperty.Create(
			nameof(Text),
			typeof(string),
			typeof(InfoBanner),
			string.Empty,
			propertyChanged: OnTextChanged);

		/// <summary>
		/// Identifies the <see cref="Title"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TitleProperty = BindableProperty.Create(
			nameof(Title),
			typeof(string),
			typeof(InfoBanner),
			null,
			propertyChanged: OnTitleChanged);

		/// <summary>
		/// Identifies the <see cref="Tint"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TintProperty = BindableProperty.Create(
			nameof(Tint),
			typeof(Tint),
			typeof(InfoBanner),
			Tint.Grey,
			propertyChanged: OnTintChanged);

		/// <summary>
		/// Identifies the <see cref="Icon"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IconProperty = BindableProperty.Create(
			nameof(Icon),
			typeof(Geometry),
			typeof(InfoBanner),
			propertyChanged: OnIconChanged,
			defaultValueCreator: _ => KitIcons.Info);

		/// <summary>
		/// Identifies the <see cref="ShowsProgress"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ShowsProgressProperty = BindableProperty.Create(
			nameof(ShowsProgress),
			typeof(bool),
			typeof(InfoBanner),
			false,
			propertyChanged: OnShowsProgressChanged);

		/// <summary>
		/// Identifies the <see cref="ActionText"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ActionTextProperty = BindableProperty.Create(
			nameof(ActionText),
			typeof(string),
			typeof(InfoBanner),
			null,
			propertyChanged: OnActionChanged);

		/// <summary>
		/// Identifies the <see cref="ActionCommand"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ActionCommandProperty = BindableProperty.Create(
			nameof(ActionCommand),
			typeof(ICommand),
			typeof(InfoBanner),
			null,
			propertyChanged: OnActionChanged);

		/// <summary>
		/// Identifies the <see cref="ActionAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ActionAutomationIdProperty = BindableProperty.Create(
			nameof(ActionAutomationId),
			typeof(string),
			typeof(InfoBanner),
			null,
			propertyChanged: OnActionAutomationIdChanged);

		/// <summary>
		/// Identifies the <see cref="AnnouncesChanges"/> bindable property.
		/// </summary>
		public static readonly BindableProperty AnnouncesChangesProperty = BindableProperty.Create(
			nameof(AnnouncesChanges),
			typeof(bool),
			typeof(InfoBanner),
			false,
			propertyChanged: OnAnnouncesChangesChanged);

		private readonly Microsoft.Maui.Controls.Shapes.Path iconPath;
		private readonly ActivityIndicator progress;
		private readonly Label titleLabel;
		private readonly Label label;
		private readonly Label actionLabel;
		private readonly TemplatedButton actionButton;

		/// <summary>
		/// Creates an info banner.
		/// </summary>
		public InfoBanner()
		{
			this.Padding = new Thickness(14, 12);
			this.StrokeThickness = 0;
			this.StrokeShape = KitShapes.Rounded("LargeCornerRadius");

			this.iconPath = new Microsoft.Maui.Controls.Shapes.Path
			{
				VerticalOptions = LayoutOptions.Start,
				Data = KitIcons.Info
			};
			this.iconPath.SetDynamicResource(StyleProperty, "KitLineIcon");
			LineIcon.Apply(this.iconPath, 20);

			this.progress = new ActivityIndicator
			{
				WidthRequest = 20,
				HeightRequest = 20,
				VerticalOptions = LayoutOptions.Center,
				IsRunning = false,
				IsVisible = false
			};
			AutomationProperties.SetIsInAccessibleTree(this.progress, false);

			this.titleLabel = new Label
			{
				FontFamily = "HaasGroteskBold",
				VerticalOptions = LayoutOptions.Center,
				LineBreakMode = LineBreakMode.WordWrap,
				IsVisible = false
			};
			this.titleLabel.SetDynamicResource(Label.FontSizeProperty, "FontSizeMd");

			this.label = new Label
			{
				FontFamily = "HaasGroteskRegular",
				VerticalOptions = LayoutOptions.Center,
				LineBreakMode = LineBreakMode.WordWrap
			};
			this.label.SetDynamicResource(Label.FontSizeProperty, "FontSizeSm");

			this.actionLabel = new Label
			{
				FontFamily = "HaasGroteskMedium",
				VerticalOptions = LayoutOptions.Center,
				Padding = new Thickness(8, 0),
				InputTransparent = true
			};
			this.actionLabel.SetDynamicResource(Label.FontSizeProperty, "FontSizeMd");

			// The action keeps a full 48 by 48 tap area, reaching into the banner's padding instead of making it taller. Its
			// margin follows the padding; see UpdateActionMargin.
			this.actionButton = new TemplatedButton
			{
				VerticalOptions = LayoutOptions.Center,
				Content = this.actionLabel,
				IsVisible = false
			};

			Grid Layout = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star),
					new ColumnDefinition(GridLength.Auto)
				},
				ColumnSpacing = 10
			};
			VerticalStackLayout Texts = new()
			{
				VerticalOptions = LayoutOptions.Center,
				Spacing = 2
			};
			Texts.Add(this.titleLabel);
			Texts.Add(this.label);

			Layout.Add(this.iconPath, 0, 0);
			Layout.Add(this.progress, 0, 0);
			Layout.Add(Texts, 1, 0);
			Layout.Add(this.actionButton, 2, 0);

			this.Content = Layout;
			this.ApplyTint();
			this.UpdateActionMargin();
		}

		/// <summary>
		/// A short first line in bold above <see cref="Text"/>, such as "1 field needs a fix". Hidden when empty.
		/// </summary>
		public string? Title
		{
			get => (string?)this.GetValue(TitleProperty);
			set => this.SetValue(TitleProperty, value);
		}

		/// <summary>
		/// The text.
		/// </summary>
		public string Text
		{
			get => (string)this.GetValue(TextProperty);
			set => this.SetValue(TextProperty, value);
		}

		/// <summary>
		/// The colour family: grey for neutral information, blue for things in progress, orange for warnings, red for
		/// errors and teal for good news.
		/// </summary>
		public Tint Tint
		{
			get => (Tint)this.GetValue(TintProperty);
			set => this.SetValue(TintProperty, value);
		}

		/// <summary>
		/// The icon at the start, in SVG path syntax on a 24 by 24 grid. It is an "i" unless set.
		/// </summary>
		[TypeConverter(typeof(PathGeometryConverter))]
		public Geometry? Icon
		{
			get => (Geometry?)this.GetValue(IconProperty);
			set => this.SetValue(IconProperty, value);
		}

		/// <summary>
		/// If a spinning progress indicator is shown instead of the icon.
		/// </summary>
		public bool ShowsProgress
		{
			get => (bool)this.GetValue(ShowsProgressProperty);
			set => this.SetValue(ShowsProgressProperty, value);
		}

		/// <summary>
		/// The text of the action at the end, such as "Try again".
		/// </summary>
		public string? ActionText
		{
			get => (string?)this.GetValue(ActionTextProperty);
			set => this.SetValue(ActionTextProperty, value);
		}

		/// <summary>
		/// What the action does. The action shows when both this and <see cref="ActionText"/> are set.
		/// </summary>
		public ICommand? ActionCommand
		{
			get => (ICommand?)this.GetValue(ActionCommandProperty);
			set => this.SetValue(ActionCommandProperty, value);
		}

		/// <summary>
		/// The automation id of the action, from <c>AutomationIds</c>.
		/// </summary>
		public string? ActionAutomationId
		{
			get => (string?)this.GetValue(ActionAutomationIdProperty);
			set => this.SetValue(ActionAutomationIdProperty, value);
		}

		/// <summary>
		/// If screen readers read the text out when it changes or the banner appears, for banners that report a changing
		/// state.
		/// </summary>
		public bool AnnouncesChanges
		{
			get => (bool)this.GetValue(AnnouncesChangesProperty);
			set => this.SetValue(AnnouncesChangesProperty, value);
		}

		/// <inheritdoc/>
		protected override void OnPropertyChanged([CallerMemberName] string? PropertyName = null)
		{
			base.OnPropertyChanged(PropertyName);

			if (PropertyName == PaddingProperty.PropertyName)
				this.UpdateActionMargin();
		}

		/// <summary>
		/// Lets the action reach over the banner's padding, so its tap area stays 48 high without making the banner taller.
		/// The banner is at least 48 high when the action shows.
		/// </summary>
		private void UpdateActionMargin()
		{
			// The constructor sets the padding before the action exists, and calls this again once it does.
			if (this.actionButton is null)
				return;

			Thickness Padding = this.Padding;
			this.actionButton.Margin = new Thickness(0, -Padding.Top, -Padding.Right / 2, -Padding.Bottom);
		}

		private static void OnTextChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((InfoBanner)Bindable).label.Text = NewValue as string;
		}

		private static void OnTitleChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			InfoBanner Banner = (InfoBanner)Bindable;
			string? Title = NewValue as string;

			Banner.titleLabel.Text = Title;
			Banner.titleLabel.IsVisible = !string.IsNullOrEmpty(Title);
			Banner.ApplyAnnouncement();
		}

		private static void OnTintChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((InfoBanner)Bindable).ApplyTint();
		}

		private static void OnIconChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((InfoBanner)Bindable).iconPath.Data = NewValue as Geometry;
		}

		private static void OnShowsProgressChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			InfoBanner Banner = (InfoBanner)Bindable;
			bool ShowsProgress = (bool)NewValue;

			Banner.progress.IsVisible = ShowsProgress;
			Banner.progress.IsRunning = ShowsProgress;
			Banner.iconPath.IsVisible = !ShowsProgress;
		}

		private static void OnActionChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			InfoBanner Banner = (InfoBanner)Bindable;
			string? Text = Banner.ActionText;

			Banner.actionLabel.Text = Text;
			Banner.actionButton.Command = Banner.ActionCommand;
			Banner.actionButton.IsVisible = Banner.ActionCommand is not null && !string.IsNullOrEmpty(Text);
			SemanticProperties.SetDescription(Banner.actionButton, Text);
		}

		private static void OnActionAutomationIdChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			KitAutomation.Forward(((InfoBanner)Bindable).actionButton, NewValue as string);
		}

		private static void OnAnnouncesChangesChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((InfoBanner)Bindable).ApplyAnnouncement();
		}

		/// <summary>
		/// Lets screen readers read out the title when there is one, and the text otherwise, when they change.
		/// </summary>
		private void ApplyAnnouncement()
		{
			bool HasTitle = !string.IsNullOrEmpty(this.Title);

			ScreenReader.SetAnnouncesChanges(this.titleLabel, this.AnnouncesChanges && HasTitle);
			ScreenReader.SetAnnouncesChanges(this.label, this.AnnouncesChanges && !HasTitle);
		}

		/// <summary>
		/// Colours the banner from the theme, so it follows light and dark mode and operator branding.
		/// </summary>
		private void ApplyTint()
		{
			string ContentKey = TintKeys.Content(this.Tint);

			this.SetDynamicResource(BackgroundColorProperty, TintKeys.Background(this.Tint));
			this.titleLabel.SetDynamicResource(Label.TextColorProperty, ContentKey);
			this.label.SetDynamicResource(Label.TextColorProperty, ContentKey);
			this.actionLabel.SetDynamicResource(Label.TextColorProperty, ContentKey);
			this.iconPath.SetDynamicResource(Shape.StrokeProperty, ContentKey);
			this.progress.SetDynamicResource(ActivityIndicator.ColorProperty, ContentKey);
		}
	}
}
