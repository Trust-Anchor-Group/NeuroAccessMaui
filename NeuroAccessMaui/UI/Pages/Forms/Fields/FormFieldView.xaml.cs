namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// One answer on a form page: the label with its Required tag and changed dot, the description, the input, and its error.
	/// The input, and for a yes-or-no answer the switch beside the label, are given by the answer's template.
	/// </summary>
	public partial class FormFieldView : ContentView
	{
		/// <summary>
		/// See <see cref="Input"/>.
		/// </summary>
		public static readonly BindableProperty InputProperty = BindableProperty.Create(
			nameof(Input),
			typeof(View),
			typeof(FormFieldView),
			null,
			propertyChanged: OnInputChanged);

		/// <summary>
		/// See <see cref="Trailing"/>.
		/// </summary>
		public static readonly BindableProperty TrailingProperty = BindableProperty.Create(
			nameof(Trailing),
			typeof(View),
			typeof(FormFieldView),
			null,
			propertyChanged: OnTrailingChanged);

		/// <summary>
		/// Creates the view of one answer.
		/// </summary>
		public FormFieldView()
		{
			this.InitializeComponent();
		}

		/// <summary>
		/// The input, shown under the label and description, or null.
		/// </summary>
		public View? Input
		{
			get => (View?)this.GetValue(InputProperty);
			set => this.SetValue(InputProperty, value);
		}

		/// <summary>
		/// A control beside the label, such as the switch of a yes-or-no answer, or null.
		/// </summary>
		public View? Trailing
		{
			get => (View?)this.GetValue(TrailingProperty);
			set => this.SetValue(TrailingProperty, value);
		}

		private static void OnInputChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			FormFieldView Self = (FormFieldView)Bindable;
			Self.InputHost.Content = NewValue as View;
			Self.InputHost.IsVisible = NewValue is View;
		}

		private static void OnTrailingChanged(BindableObject Bindable, object OldValue, object NewValue)
		{
			FormFieldView Self = (FormFieldView)Bindable;
			Self.TrailingHost.Content = NewValue as View;
			Self.TrailingHost.IsVisible = NewValue is View;
		}
	}
}
