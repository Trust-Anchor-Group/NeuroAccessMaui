using System.ComponentModel;
using System.Windows.Input;
using Microsoft.Maui.Controls.Shapes;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// What a list shows when it has nothing in it: an icon, a title saying so, a line on why or what to do, and an optional
	/// action, inside a dashed outline where the list would be.
	/// </summary>
	public partial class EmptyState : ContentView
	{
		/// <summary>
		/// Identifies the <see cref="Icon"/> bindable property.
		/// </summary>
		public static readonly BindableProperty IconProperty = BindableProperty.Create(
			nameof(Icon),
			typeof(Geometry),
			typeof(EmptyState),
			defaultValueCreator: _ => KitIcons.Info);

		/// <summary>
		/// Identifies the <see cref="Title"/> bindable property.
		/// </summary>
		public static readonly BindableProperty TitleProperty = BindableProperty.Create(
			nameof(Title),
			typeof(string),
			typeof(EmptyState),
			string.Empty);

		/// <summary>
		/// Identifies the <see cref="Body"/> bindable property.
		/// </summary>
		public static readonly BindableProperty BodyProperty = BindableProperty.Create(
			nameof(Body),
			typeof(string),
			typeof(EmptyState),
			null,
			propertyChanged: OnBodyChanged);

		/// <summary>
		/// Identifies the <see cref="ActionText"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ActionTextProperty = BindableProperty.Create(
			nameof(ActionText),
			typeof(string),
			typeof(EmptyState),
			null,
			propertyChanged: OnActionChanged);

		/// <summary>
		/// Identifies the <see cref="ActionCommand"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ActionCommandProperty = BindableProperty.Create(
			nameof(ActionCommand),
			typeof(ICommand),
			typeof(EmptyState),
			null,
			propertyChanged: OnActionChanged);

		/// <summary>
		/// Identifies the <see cref="ActionAutomationId"/> bindable property.
		/// </summary>
		public static readonly BindableProperty ActionAutomationIdProperty = BindableProperty.Create(
			nameof(ActionAutomationId),
			typeof(string),
			typeof(EmptyState),
			null,
			propertyChanged: OnActionAutomationIdChanged);

		/// <summary>
		/// Creates an empty state.
		/// </summary>
		public EmptyState()
		{
			this.InitializeComponent();
		}

		/// <summary>
		/// The icon, in SVG path syntax on a 24 by 24 grid. It is an "i" unless set.
		/// </summary>
		[TypeConverter(typeof(PathGeometryConverter))]
		public Geometry? Icon
		{
			get => (Geometry?)this.GetValue(IconProperty);
			set => this.SetValue(IconProperty, value);
		}

		/// <summary>
		/// What is empty, such as "No contacts yet".
		/// </summary>
		public string Title
		{
			get => (string)this.GetValue(TitleProperty);
			set => this.SetValue(TitleProperty, value);
		}

		/// <summary>
		/// Why the list is empty, or what to do about it.
		/// </summary>
		public string? Body
		{
			get => (string?)this.GetValue(BodyProperty);
			set => this.SetValue(BodyProperty, value);
		}

		/// <summary>
		/// The text of the action, such as "Add a contact".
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
		/// If the line under the title is shown.
		/// </summary>
		public bool HasBody => !string.IsNullOrEmpty(this.Body);

		/// <summary>
		/// If the action is shown.
		/// </summary>
		public bool HasAction => this.ActionCommand is not null && !string.IsNullOrEmpty(this.ActionText);

		private static void OnBodyChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((EmptyState)Bindable).OnPropertyChanged(nameof(HasBody));
		}

		private static void OnActionChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			((EmptyState)Bindable).OnPropertyChanged(nameof(HasAction));
		}

		private static void OnActionAutomationIdChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			KitAutomation.Forward(((EmptyState)Bindable).ActionButton, NewValue as string);
		}
	}
}
