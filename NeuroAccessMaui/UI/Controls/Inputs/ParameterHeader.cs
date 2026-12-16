using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls.Kit;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace NeuroAccessMaui.UI.Controls
{
	/// <summary>
	/// The label above a contract value that is being filled in. A private value gets a small tag under it: "Only people
	/// in the contract see this" with a lock, on purple, for an encrypted value, or "Not saved in the contract" with an eye
	/// struck through, on grey, for a value that isn't kept in the contract. The tints are those of the marks on the
	/// contract's text.
	/// </summary>
	public class ParameterHeader : ContentView
	{
		/// <summary>
		/// The size of the tag's icon.
		/// </summary>
		private const double tagIconSize = 14;

		/// <summary>
		/// The least height of the tag.
		/// </summary>
		private const double tagMinimumHeight = 22;

		/// <summary>
		/// The room between the label and the info mark.
		/// </summary>
		private const double gap = 8;

		/// <summary>
		/// The room between the label and the tag under it.
		/// </summary>
		private const double tagGap = 4;

		/// <summary>
		/// How far the info mark's tap area reaches past the mark on each side, so the area is 48 by 48.
		/// </summary>
		private const double infoReach = 14;

		/// <summary>
		/// The label text.
		/// </summary>
		public static readonly BindableProperty TextProperty =
			BindableProperty.Create(nameof(Text), typeof(string), typeof(ParameterHeader), string.Empty);

		/// <summary>
		/// If the value is encrypted, so only the contract's parties can read it.
		/// </summary>
		public static readonly BindableProperty IsEncryptedProperty =
			BindableProperty.Create(nameof(IsEncrypted), typeof(bool), typeof(ParameterHeader), false,
				propertyChanged: (Bindable, OldValue, NewValue) => ((ParameterHeader)Bindable).UpdateTag());

		/// <summary>
		/// If the value isn't saved in the contract.
		/// </summary>
		public static readonly BindableProperty IsTransientProperty =
			BindableProperty.Create(nameof(IsTransient), typeof(bool), typeof(ParameterHeader), false,
				propertyChanged: (Bindable, OldValue, NewValue) => ((ParameterHeader)Bindable).UpdateTag());

		/// <summary>
		/// The label's colour, when it should differ from the usual dimmed label colour.
		/// </summary>
		public static readonly BindableProperty TextColorProperty =
			BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(ParameterHeader), null,
				propertyChanged: (Bindable, OldValue, NewValue) =>
				{
					if (NewValue is Color Color)
						((ParameterHeader)Bindable).textLabel.TextColor = Color;
				});

		/// <summary>
		/// What tapping the info mark does: shows the whole description. The mark is shown while this is set.
		/// </summary>
		public static readonly BindableProperty InfoCommandProperty =
			BindableProperty.Create(nameof(InfoCommand), typeof(System.Windows.Input.ICommand), typeof(ParameterHeader), null,
				propertyChanged: (Bindable, OldValue, NewValue) => ((ParameterHeader)Bindable).UpdateInfo());

		/// <summary>
		/// If the info mark is shown, because the label is shorter than the description.
		/// </summary>
		public static readonly BindableProperty ShowsInfoProperty =
			BindableProperty.Create(nameof(ShowsInfo), typeof(bool), typeof(ParameterHeader), false,
				propertyChanged: (Bindable, OldValue, NewValue) => ((ParameterHeader)Bindable).UpdateInfo());

		private readonly Label textLabel;
		private readonly Grid info;
		private readonly Border tag;
		private readonly Path tagIcon;
		private readonly Label tagLabel;

		/// <summary>
		/// Creates the label and its tag.
		/// </summary>
		public ParameterHeader()
		{
			this.textLabel = new Label();
			this.textLabel.SetDynamicResource(StyleProperty, "ParameterItemTitleLabel");
			this.textLabel.SetBinding(Label.TextProperty, new Binding(nameof(this.Text), source: this));

			this.tagIcon = new Path();
			this.tagIcon.SetDynamicResource(StyleProperty, "KitLineIcon");
			LineIcon.Apply(this.tagIcon, tagIconSize);
			AutomationProperties.SetIsInAccessibleTree(this.tagIcon, false);

			this.tagLabel = new Label
			{
				FontFamily = "HaasGroteskMedium",
				LineBreakMode = LineBreakMode.WordWrap,
				VerticalOptions = LayoutOptions.Center
			};
			this.tagLabel.SetDynamicResource(Label.FontSizeProperty, "FontSizeXs");

			// A grid, unlike a horizontal stack, lets the tag's text wrap with large text. It does not fill, so the tag stays
			// as wide as its words.
			Grid TagLayout = new()
			{
				HorizontalOptions = LayoutOptions.Start,
				ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)],
				ColumnSpacing = 4
			};
			TagLayout.Add(this.tagIcon, 0, 0);
			TagLayout.Add(this.tagLabel, 1, 0);

			this.tag = new Border
			{
				StrokeShape = KitShapes.Rounded("SmallCornerRadius"),
				StrokeThickness = 0,
				Padding = new Thickness(8, 0),
				MinimumHeightRequest = tagMinimumHeight,
				HorizontalOptions = LayoutOptions.Start,
				VerticalOptions = LayoutOptions.Center,
				IsVisible = false,
				Content = TagLayout
			};

			// The info mark is small, but the area that can be tapped is 48 by 48.
			Path InfoIcon = new()
			{
				Data = Geometries.InfoCirclePath,
				Aspect = Stretch.Uniform,
				WidthRequest = 16,
				HeightRequest = 16,
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.Center
			};
			InfoIcon.SetDynamicResource(Shape.FillProperty, "ContentSecondaryWL");

			this.info = new Grid
			{
				WidthRequest = 48,
				HeightRequest = 48,
				Margin = new Thickness(gap - infoReach, -infoReach, -infoReach, -infoReach),
				IsVisible = false,
				Children = { InfoIcon }
			};
			TapGestureRecognizer InfoTap = new();
			InfoTap.Tapped += (Sender, Args) =>
			{
				if (this.InfoCommand?.CanExecute(null) == true)
					this.InfoCommand.Execute(null);
			};
			this.info.GestureRecognizers.Add(InfoTap);
			SemanticProperties.SetDescription(this.info, ServiceRef.Localizer[nameof(AppResources.ParameterMoreAbout)]);

			// The label wraps beside its info mark, which keeps its own gap so a hidden mark leaves none. The title does not
			// fill, so it is as wide as the label.
			Grid Title = new()
			{
				HorizontalOptions = LayoutOptions.Start,
				ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)]
			};
			Title.Add(this.textLabel, 0, 0);
			Title.Add(this.info, 1, 0);

			// The tag goes under the title, so a long label and a long tag each keep the whole width.
			VerticalStackLayout Layout = new()
			{
				Spacing = tagGap,
				Children = { Title, this.tag }
			};

			this.Content = Layout;
		}

		/// <summary>
		/// What tapping the info mark does: shows the whole description. The mark is shown while this is set.
		/// </summary>
		public System.Windows.Input.ICommand? InfoCommand
		{
			get => (System.Windows.Input.ICommand?)this.GetValue(InfoCommandProperty);
			set => this.SetValue(InfoCommandProperty, value);
		}

		/// <summary>
		/// If the info mark is shown, because the label is shorter than the description.
		/// </summary>
		public bool ShowsInfo
		{
			get => (bool)this.GetValue(ShowsInfoProperty);
			set => this.SetValue(ShowsInfoProperty, value);
		}

		/// <summary>
		/// Shows the info mark when there is more to read and a way to show it.
		/// </summary>
		private void UpdateInfo()
		{
			this.info.IsVisible = this.ShowsInfo && this.InfoCommand is not null;
		}

		/// <summary>
		/// The label text.
		/// </summary>
		public string Text
		{
			get => (string)this.GetValue(TextProperty);
			set => this.SetValue(TextProperty, value);
		}

		/// <summary>
		/// The label's colour, when it should differ from the usual dimmed label colour.
		/// </summary>
		public Color? TextColor
		{
			get => (Color?)this.GetValue(TextColorProperty);
			set => this.SetValue(TextColorProperty, value);
		}

		/// <summary>
		/// If the value is encrypted, so only the contract's parties can read it.
		/// </summary>
		public bool IsEncrypted
		{
			get => (bool)this.GetValue(IsEncryptedProperty);
			set => this.SetValue(IsEncryptedProperty, value);
		}

		/// <summary>
		/// If the value isn't saved in the contract.
		/// </summary>
		public bool IsTransient
		{
			get => (bool)this.GetValue(IsTransientProperty);
			set => this.SetValue(IsTransientProperty, value);
		}

		/// <summary>
		/// Shows the tag that fits how the value is protected, or hides it.
		/// </summary>
		private void UpdateTag()
		{
			if (this.IsEncrypted)
				this.ShowTag(KitIcons.Lock, nameof(AppResources.ParameterOnlyPeopleInContract), Tint.Purple);
			else if (this.IsTransient)
				this.ShowTag(KitIcons.EyeOff, nameof(AppResources.ParameterNotSavedInContract), Tint.Grey);
			else
				this.tag.IsVisible = false;
		}

		/// <summary>
		/// Shows the tag with an icon and a text, on a tint.
		/// </summary>
		/// <param name="Icon">The icon, a geometry of this tag's own.</param>
		/// <param name="TextKey">The key of the tag's text.</param>
		/// <param name="Tint">The tint.</param>
		private void ShowTag(Geometry Icon, string TextKey, Tint Tint)
		{
			this.tagIcon.Data = Icon;
			this.tagIcon.SetDynamicResource(Shape.StrokeProperty, TintKeys.Content(Tint));
			this.tagLabel.Text = ServiceRef.Localizer[TextKey];
			this.tagLabel.SetDynamicResource(Label.TextColorProperty, TintKeys.Content(Tint));
			this.tag.SetDynamicResource(BackgroundColorProperty, TintKeys.Background(Tint));
			this.tag.IsVisible = true;
		}
	}
}
