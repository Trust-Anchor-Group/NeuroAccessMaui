using System.Windows.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The header at the top of a page: an optional Back button, the page title, marked as the page's heading, and optional
	/// actions at the end, such as <see cref="HeaderButton"/>s.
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
			string.Empty);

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
		/// Identifies the <see cref="BackAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty BackAutomationIdProperty = BindableProperty.Create(
			nameof(BackAutomationId),
			typeof(string),
			typeof(PageHeader),
			null,
			propertyChanged: OnBackAutomationIdChanged);

		/// <summary>
		/// Identifies the <see cref="TrailingContent"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TrailingContentProperty = BindableProperty.Create(
			nameof(TrailingContent),
			typeof(View),
			typeof(PageHeader),
			null);

		/// <summary>
		/// Creates a page header.
		/// </summary>
		public PageHeader()
		{
			this.InitializeComponent();
			this.BackDescription = ServiceRef.Localizer[nameof(AppResources.Back)];
		}

		/// <summary>
		/// The page title.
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
		/// What the Back button does, usually the view model's <c>GoBackCommand</c>. The button shows only when this is set.
		/// </summary>
		public ICommand? BackCommand
		{
			get => (ICommand?)this.GetValue(BackCommandProperty);
			set => this.SetValue(BackCommandProperty, value);
		}

		/// <summary>
		/// The spoken name of the Back button. It is "Back" unless a page says where back leads, such as "Back to Contacts".
		/// </summary>
		public string? BackDescription
		{
			get => (string?)this.GetValue(BackDescriptionProperty);
			set => this.SetValue(BackDescriptionProperty, value);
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
		/// The page's own actions, shown at the end of the header.
		/// </summary>
		public View? TrailingContent
		{
			get => (View?)this.GetValue(TrailingContentProperty);
			set => this.SetValue(TrailingContentProperty, value);
		}

		/// <summary>
		/// If the Back button is shown.
		/// </summary>
		public bool HasBack => this.BackCommand is not null;

		private static void OnBackCommandChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((PageHeader)Bindable).OnPropertyChanged(nameof(HasBack));
		}

		private static void OnIsCompactChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			PageHeader Header = (PageHeader)Bindable;
			Header.TitleLabel.SetDynamicResource(Label.FontSizeProperty, (bool)NewValue ? "FontSize3xl" : "FontSize6xl");
		}

		private static void OnBackAutomationIdChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			KitAutomation.Forward(((PageHeader)Bindable).BackButton, NewValue as string);
		}
	}
}
