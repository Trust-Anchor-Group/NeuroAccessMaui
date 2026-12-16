using System.Windows.Input;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The heading of a part of a page, marked as a second-level heading, with an optional count and an optional action at
	/// the end, such as "See all".
	/// </summary>
	public partial class SectionHeader : ContentView
	{
		/// <summary>
		/// Identifies the <see cref="Title"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TitleProperty = BindableProperty.Create(
			nameof(Title),
			typeof(string),
			typeof(SectionHeader),
			string.Empty);

		/// <summary>
		/// Identifies the <see cref="Count"/> bindable property.
		/// </summary>
		public static readonly BindableProperty CountProperty = BindableProperty.Create(
			nameof(Count),
			typeof(string),
			typeof(SectionHeader),
			null,
			propertyChanged: OnCountChanged);

		/// <summary>
		/// Identifies the <see cref="ActionText"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ActionTextProperty = BindableProperty.Create(
			nameof(ActionText),
			typeof(string),
			typeof(SectionHeader),
			null,
			propertyChanged: OnActionChanged);

		/// <summary>
		/// Identifies the <see cref="ActionCommand"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ActionCommandProperty = BindableProperty.Create(
			nameof(ActionCommand),
			typeof(ICommand),
			typeof(SectionHeader),
			null,
			propertyChanged: OnActionChanged);

		/// <summary>
		/// Identifies the <see cref="ActionAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ActionAutomationIdProperty = BindableProperty.Create(
			nameof(ActionAutomationId),
			typeof(string),
			typeof(SectionHeader),
			null,
			propertyChanged: OnActionAutomationIdChanged);

		/// <summary>
		/// Creates a section header.
		/// </summary>
		public SectionHeader()
		{
			this.InitializeComponent();
		}

		/// <summary>
		/// The heading.
		/// </summary>
		public string Title
		{
			get => (string)this.GetValue(TitleProperty);
			set => this.SetValue(TitleProperty, value);
		}

		/// <summary>
		/// A number shown after the heading, such as how many items the section has.
		/// </summary>
		public string? Count
		{
			get => (string?)this.GetValue(CountProperty);
			set => this.SetValue(CountProperty, value);
		}

		/// <summary>
		/// The text of the action at the end, such as "See all".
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
		/// If the count is shown.
		/// </summary>
		public bool HasCount => !string.IsNullOrEmpty(this.Count);

		/// <summary>
		/// If the action is shown.
		/// </summary>
		public bool HasAction => this.ActionCommand is not null && !string.IsNullOrEmpty(this.ActionText);

		private static void OnCountChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((SectionHeader)Bindable).OnPropertyChanged(nameof(HasCount));
		}

		private static void OnActionChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((SectionHeader)Bindable).OnPropertyChanged(nameof(HasAction));
		}

		private static void OnActionAutomationIdChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			KitAutomation.Forward(((SectionHeader)Bindable).ActionButton, NewValue as string);
		}
	}
}
