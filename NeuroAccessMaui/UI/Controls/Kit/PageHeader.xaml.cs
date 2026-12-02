using System.Windows.Input;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The header at the top of a page: an optional Back or Close button, the page title, marked as the page's heading,
	/// and optional actions at the end, such as <see cref="HeaderButton"/>s. A page in a flow of steps can show the steps
	/// as a segmented bar and a line under the title, such as "Step 2 of 4".
	/// </summary>
	public partial class PageHeader : ContentView
	{
		/// <summary>
		/// Identifies the <see cref="Title"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TitleProperty = BindableProperty.Create(
			nameof(Title),
			typeof(string),
			typeof(PageHeader),
			string.Empty,
			propertyChanged: OnTitleChanged);

		/// <summary>
		/// Identifies the <see cref="IsCompact"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IsCompactProperty = BindableProperty.Create(
			nameof(IsCompact),
			typeof(bool),
			typeof(PageHeader),
			false,
			propertyChanged: OnIsCompactChanged);

		/// <summary>
		/// Identifies the <see cref="IsQuiet"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IsQuietProperty = BindableProperty.Create(
			nameof(IsQuiet),
			typeof(bool),
			typeof(PageHeader),
			false,
			propertyChanged: OnIsCompactChanged);

		/// <summary>
		/// Identifies the <see cref="BackCommand"/> bindable property.
		/// </summary>
		public static readonly BindableProperty BackCommandProperty = BindableProperty.Create(
			nameof(BackCommand),
			typeof(ICommand),
			typeof(PageHeader),
			null,
			propertyChanged: OnBackCommandChanged);

		/// <summary>
		/// Identifies the <see cref="BackDescription"/> bindable property.
		/// </summary>
		public static readonly BindableProperty BackDescriptionProperty = BindableProperty.Create(
			nameof(BackDescription),
			typeof(string),
			typeof(PageHeader),
			null);

		/// <summary>
		/// Identifies the <see cref="BackIcon"/> bindable property.
		/// </summary>
		public static readonly BindableProperty BackIconProperty = BindableProperty.Create(
			nameof(BackIcon),
			typeof(Geometry),
			typeof(PageHeader),
			defaultValueCreator: _ => KitIcons.Back);

		/// <summary>
		/// Identifies the <see cref="BackAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty BackAutomationIdProperty = BindableProperty.Create(
			nameof(BackAutomationId),
			typeof(string),
			typeof(PageHeader),
			null,
			propertyChanged: OnBackAutomationIdChanged);

		/// <summary>
		/// Identifies the <see cref="Caption"/> bindable property.
		/// </summary>
		public static readonly BindableProperty CaptionProperty = BindableProperty.Create(
			nameof(Caption),
			typeof(string),
			typeof(PageHeader),
			null,
			propertyChanged: OnCaptionChanged);

		/// <summary>
		/// Identifies the <see cref="StepCount"/> bindable property.
		/// </summary>
		public static readonly BindableProperty StepCountProperty = BindableProperty.Create(
			nameof(StepCount),
			typeof(int),
			typeof(PageHeader),
			0,
			propertyChanged: OnStepCountChanged);

		/// <summary>
		/// Identifies the <see cref="StepDescription"/> bindable property.
		/// </summary>
		public static readonly BindableProperty StepDescriptionProperty = BindableProperty.Create(
			nameof(StepDescription),
			typeof(string),
			typeof(PageHeader),
			null,
			propertyChanged: OnStepDescriptionChanged);

		/// <summary>
		/// Identifies the <see cref="StepIndex"/> bindable property.
		/// </summary>
		public static readonly BindableProperty StepIndexProperty = BindableProperty.Create(
			nameof(StepIndex),
			typeof(double),
			typeof(PageHeader),
			0.0);

		/// <summary>
		/// Identifies the <see cref="TrailingContent"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TrailingContentProperty = BindableProperty.Create(
			nameof(TrailingContent),
			typeof(View),
			typeof(PageHeader),
			null);

		/// <summary>
		/// Identifies the <see cref="LeadingContent"/> bindable property.
		/// </summary>
		public static readonly BindableProperty LeadingContentProperty = BindableProperty.Create(
			nameof(LeadingContent),
			typeof(View),
			typeof(PageHeader),
			null,
			propertyChanged: OnLeadingContentChanged);

		/// <summary>
		/// Identifies the <see cref="TitleAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TitleAutomationIdProperty = BindableProperty.Create(
			nameof(TitleAutomationId),
			typeof(string),
			typeof(PageHeader),
			null,
			propertyChanged: OnTitleAutomationIdChanged);

		/// <summary>
		/// Creates a page header.
		/// </summary>
		public PageHeader()
		{
			this.InitializeComponent();
			this.BackDescription = ServiceRef.Localizer[nameof(AppResources.Back)];
		}

		/// <summary>
		/// The page title. Without one, the header shows only its buttons, the steps and the caption.
		/// </summary>
		public string Title
		{
			get => (string)this.GetValue(TitleProperty);
			set => this.SetValue(TitleProperty, value);
		}

		/// <summary>
		/// If the title is drawn smaller, for pages a level or more below a tab.
		/// </summary>
		public bool IsCompact
		{
			get => (bool)this.GetValue(IsCompactProperty);
			set => this.SetValue(IsCompactProperty, value);
		}

		/// <summary>
		/// If the title is drawn as a quiet line, 16 in the body font's semibold, for a page shown over the others for a short
		/// while, such as Show my ID. It stays the page's heading. Wins over <see cref="IsCompact"/>.
		/// </summary>
		public bool IsQuiet
		{
			get => (bool)this.GetValue(IsQuietProperty);
			set => this.SetValue(IsQuietProperty, value);
		}

		/// <summary>
		/// What the Back button does, usually the view model's <c>GoBackCommand</c>. The button shows only when this is set.
		/// </summary>
		public ICommand? BackCommand
		{
			get => (ICommand?)this.GetValue(BackCommandProperty);
			set => this.SetValue(BackCommandProperty, value);
		}

		/// <summary>
		/// The spoken name of the Back button. It is "Back" unless a page says where back leads, such as "Back to Contacts",
		/// or that the button closes the page, such as "Close".
		/// </summary>
		public string? BackDescription
		{
			get => (string?)this.GetValue(BackDescriptionProperty);
			set => this.SetValue(BackDescriptionProperty, value);
		}

		/// <summary>
		/// The icon of the Back button: <see cref="KitIcons.Back"/> by default, or <see cref="KitIcons.Close"/> for a page that
		/// is closed rather than left, such as the first step of a flow.
		/// </summary>
		public Geometry BackIcon
		{
			get => (Geometry)this.GetValue(BackIconProperty);
			set => this.SetValue(BackIconProperty, value);
		}

		/// <summary>
		/// The automation id of the Back button, from <c>AutomationIds</c>.
		/// </summary>
		public string? BackAutomationId
		{
			get => (string?)this.GetValue(BackAutomationIdProperty);
			set => this.SetValue(BackAutomationIdProperty, value);
		}

		/// <summary>
		/// A quiet line under the title, such as "Step 2 of 4". It is hidden while empty.
		/// </summary>
		public string? Caption
		{
			get => (string?)this.GetValue(CaptionProperty);
			set => this.SetValue(CaptionProperty, value);
		}

		/// <summary>
		/// The number of steps in a flow, drawn as a segmented bar above the title. The bar is hidden while this is 0.
		/// </summary>
		public int StepCount
		{
			get => (int)this.GetValue(StepCountProperty);
			set => this.SetValue(StepCountProperty, value);
		}

		/// <summary>
		/// How many steps of the bar are filled, usually the number of the step shown.
		/// </summary>
		public double StepIndex
		{
			get => (double)this.GetValue(StepIndexProperty);
			set => this.SetValue(StepIndexProperty, value);
		}

		/// <summary>
		/// The page's own actions, shown at the end of the header.
		/// </summary>
		public View? TrailingContent
		{
			get => (View?)this.GetValue(TrailingContentProperty);
			set => this.SetValue(TrailingContentProperty, value);
		}

		/// <summary>
		/// Something at the start of the header, such as a Help button, shown only when the header has no Back button.
		/// </summary>
		public View? LeadingContent
		{
			get => (View?)this.GetValue(LeadingContentProperty);
			set => this.SetValue(LeadingContentProperty, value);
		}

		/// <summary>
		/// The automation id of the title, so a test can find the page's title in the header.
		/// </summary>
		public string? TitleAutomationId
		{
			get => (string?)this.GetValue(TitleAutomationIdProperty);
			set => this.SetValue(TitleAutomationIdProperty, value);
		}

		/// <summary>
		/// If the content at the start is shown: it is set, and there is no Back button in its place.
		/// </summary>
		public bool HasLeading => this.LeadingContent is not null && !this.HasBack;

		/// <summary>
		/// If the Back button is shown.
		/// </summary>
		public bool HasBack => this.BackCommand is not null;

		/// <summary>
		/// If the title is shown.
		/// </summary>
		public bool HasTitle => !string.IsNullOrEmpty(this.Title);

		/// <summary>
		/// If the line under the title is shown.
		/// </summary>
		public bool HasCaption => !string.IsNullOrWhiteSpace(this.Caption);

		/// <summary>
		/// If the bar of steps is shown.
		/// </summary>
		public bool HasSteps => this.StepCount > 0;

		/// <summary>
		/// What screen readers say for the bar of steps, such as "Step 2 of 5", or null when they skip it. It is never shown as
		/// text, so a flow can tell where the user is without a counting caption.
		/// </summary>
		public string? StepDescription
		{
			get => (string?)this.GetValue(StepDescriptionProperty);
			set => this.SetValue(StepDescriptionProperty, value);
		}

		/// <summary>
		/// If screen readers read the bar of steps, which they do when it shows and has a <see cref="StepDescription"/>.
		/// </summary>
		public bool HasStepDescription => this.HasSteps && !string.IsNullOrWhiteSpace(this.StepDescription);

		private static void OnTitleChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((PageHeader)Bindable).OnPropertyChanged(nameof(HasTitle));
		}

		private static void OnBackCommandChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			PageHeader Header = (PageHeader)Bindable;
			Header.OnPropertyChanged(nameof(HasBack));
			Header.OnPropertyChanged(nameof(HasLeading));
		}

		private static void OnLeadingContentChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((PageHeader)Bindable).OnPropertyChanged(nameof(HasLeading));
		}

		private static void OnTitleAutomationIdChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			KitAutomation.Forward(((PageHeader)Bindable).TitleLabel, NewValue as string);
		}

		private static void OnCaptionChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((PageHeader)Bindable).OnPropertyChanged(nameof(HasCaption));
		}

		private static void OnStepCountChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((PageHeader)Bindable).OnPropertyChanged(nameof(HasSteps));
			((PageHeader)Bindable).OnPropertyChanged(nameof(HasStepDescription));
		}

		private static void OnStepDescriptionChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((PageHeader)Bindable).OnPropertyChanged(nameof(HasStepDescription));
		}

		private static void OnIsCompactChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((PageHeader)Bindable).ApplyTitleStyle();
		}

		/// <summary>
		/// Sizes the title: quiet, compact or full.
		/// </summary>
		private void ApplyTitleStyle()
		{
			if (this.IsQuiet)
			{
				this.TitleLabel.FontFamily = "HaasGroteskMedium";
				this.TitleLabel.SetDynamicResource(Label.FontSizeProperty, "FontSizeLg");
			}
			else
			{
				this.TitleLabel.FontFamily = "SpaceGroteskBold";
				this.TitleLabel.SetDynamicResource(Label.FontSizeProperty, this.IsCompact ? "FontSize3xl" : "FontSize6xl");
			}
		}

		private static void OnBackAutomationIdChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			KitAutomation.Forward(((PageHeader)Bindable).BackButton, NewValue as string);
		}
	}
}
