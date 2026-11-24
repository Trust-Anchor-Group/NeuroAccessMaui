namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// Picks the template for each thing in a group on a form page: the input for the kind of answer, the locked box for a
	/// read-only answer, or a paragraph, fixed text or an image.
	/// </summary>
	public class FormFieldTemplateSelector : DataTemplateSelector
	{
		private static readonly DataTemplate nothing = new(() => new ContentView());

		/// <summary>
		/// The template of a one-line text answer.
		/// </summary>
		public DataTemplate? TextTemplate { get; set; }

		/// <summary>
		/// The template of a number answer.
		/// </summary>
		public DataTemplate? NumberTemplate { get; set; }

		/// <summary>
		/// The template of a yes-or-no answer.
		/// </summary>
		public DataTemplate? SwitchTemplate { get; set; }

		/// <summary>
		/// The template of a date or time answer.
		/// </summary>
		public DataTemplate? DateTemplate { get; set; }

		/// <summary>
		/// The template of a duration answer.
		/// </summary>
		public DataTemplate? DurationTemplate { get; set; }

		/// <summary>
		/// The template of a colour answer.
		/// </summary>
		public DataTemplate? ColorTemplate { get; set; }

		/// <summary>
		/// The template of a longer text answer.
		/// </summary>
		public DataTemplate? MultilineTemplate { get; set; }

		/// <summary>
		/// The template of a choice of one option.
		/// </summary>
		public DataTemplate? ChoiceTemplate { get; set; }

		/// <summary>
		/// The template of a choice of several options.
		/// </summary>
		public DataTemplate? MultiChoiceTemplate { get; set; }

		/// <summary>
		/// The template of a read-only answer of any kind.
		/// </summary>
		public DataTemplate? ReadOnlyTemplate { get; set; }

		/// <summary>
		/// The template of fixed text.
		/// </summary>
		public DataTemplate? FixedTemplate { get; set; }

		/// <summary>
		/// The template of an image.
		/// </summary>
		public DataTemplate? MediaTemplate { get; set; }

		/// <summary>
		/// The template of a paragraph from the form's layout.
		/// </summary>
		public DataTemplate? ParagraphTemplate { get; set; }

		/// <inheritdoc/>
		protected override DataTemplate OnSelectTemplate(object Item, BindableObject Container)
		{
			DataTemplate? Template = Item switch
			{
				FormFieldItem { IsReadOnly: true } => this.ReadOnlyTemplate,
				TextFieldItem => this.TextTemplate,
				NumberFieldItem => this.NumberTemplate,
				BooleanFieldItem => this.SwitchTemplate,
				DateFieldItem => this.DateTemplate,
				DurationFieldItem => this.DurationTemplate,
				ColorFieldItem => this.ColorTemplate,
				MultiTextFieldItem => this.MultilineTemplate,
				ChoiceFieldItem => this.ChoiceTemplate,
				MultiChoiceFieldItem => this.MultiChoiceTemplate,
				FormFixedItem => this.FixedTemplate,
				FormMediaItem => this.MediaTemplate,
				FormTextItem => this.ParagraphTemplate,
				_ => null
			};

			return Template ?? nothing;
		}
	}
}
