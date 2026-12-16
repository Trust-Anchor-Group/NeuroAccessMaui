using NeuroAccessMaui.Services.Kyc.ViewModels;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Picks the template that draws a field of the KYC form, from the field's type.
	/// </summary>
	/// <remarks>
	/// A field that was read from the document's chip is read-only. When <see cref="ReadOnlyFieldTemplate"/> is set, such a
	/// field is drawn with it instead, so the page can show the verified details together, apart from the inputs.
	/// </remarks>
	public class KycFieldTemplateSelector : DataTemplateSelector
	{
		/// <summary>
		/// The template for text, email and phone fields, and for types without a template of their own.
		/// </summary>
		public DataTemplate? TextFieldTemplate { get; set; }

		/// <summary>
		/// The template for date fields.
		/// </summary>
		public DataTemplate? DateFieldTemplate { get; set; }

		/// <summary>
		/// The template for picker, country and gender fields.
		/// </summary>
		public DataTemplate? PickerFieldTemplate { get; set; }

		/// <summary>
		/// The template for boolean fields, drawn as a switch.
		/// </summary>
		public DataTemplate? BooleanFieldTemplate { get; set; }

		/// <summary>
		/// The template for integer fields.
		/// </summary>
		public DataTemplate? IntegerFieldTemplate { get; set; }

		/// <summary>
		/// The template for decimal fields.
		/// </summary>
		public DataTemplate? DecimalFieldTemplate { get; set; }

		/// <summary>
		/// The template for radio fields.
		/// </summary>
		public DataTemplate? RadioFieldTemplate { get; set; }

		/// <summary>
		/// The template for country fields. Country fields use <see cref="PickerFieldTemplate"/> today.
		/// </summary>
		public DataTemplate? CountryFieldTemplate { get; set; }

		/// <summary>
		/// The template for check box fields.
		/// </summary>
		public DataTemplate? CheckboxFieldTemplate { get; set; }

		/// <summary>
		/// The template for file fields.
		/// </summary>
		public DataTemplate? FileUploadFieldTemplate { get; set; }

		/// <summary>
		/// The template for photo fields.
		/// </summary>
		public DataTemplate? ImageUploadFieldTemplate { get; set; }

		/// <summary>
		/// The template for label fields, drawn as a heading.
		/// </summary>
		public DataTemplate? LabelFieldTemplate { get; set; }

		/// <summary>
		/// The template for info fields, drawn as a note.
		/// </summary>
		public DataTemplate? InfoFieldTemplate { get; set; }

		/// <summary>
		/// The template for an input field that was read from the document's chip and can't be changed.
		/// </summary>
		public DataTemplate? ReadOnlyFieldTemplate { get; set; }

		/// <inheritdoc/>
		protected override DataTemplate? OnSelectTemplate(object item, BindableObject container)
		{
			if (item is not ObservableKycField Field)
				return this.TextFieldTemplate;

			if (Field.IsReadOnly && this.ReadOnlyFieldTemplate is not null && IsInput(Field.FieldType))
				return this.ReadOnlyFieldTemplate;

			return Field.FieldType switch
			{
				FieldType.Boolean => this.BooleanFieldTemplate,
				FieldType.Date => this.DateFieldTemplate,
				FieldType.Integer => this.IntegerFieldTemplate ?? this.TextFieldTemplate,
				FieldType.Decimal => this.DecimalFieldTemplate ?? this.TextFieldTemplate,
				FieldType.Picker => this.PickerFieldTemplate,
				FieldType.Radio => this.RadioFieldTemplate ?? this.PickerFieldTemplate,
				FieldType.Country => this.PickerFieldTemplate,
				FieldType.Gender => this.PickerFieldTemplate,
				FieldType.Checkbox => this.CheckboxFieldTemplate ?? this.PickerFieldTemplate,
				FieldType.File => this.FileUploadFieldTemplate,
				FieldType.Image => this.ImageUploadFieldTemplate,
				FieldType.Label => this.LabelFieldTemplate ?? this.TextFieldTemplate,
				FieldType.Info => this.InfoFieldTemplate ?? this.TextFieldTemplate,
				_ => this.TextFieldTemplate
			};
		}

		/// <summary>
		/// Checks if a field type holds a value the user types or picks, as opposed to a photo, a file or text to read.
		/// </summary>
		/// <param name="Type">The field type.</param>
		/// <returns>If the field is an input.</returns>
		public static bool IsInput(FieldType Type)
		{
			return Type is not (FieldType.Image or FieldType.File or FieldType.Label or FieldType.Info);
		}
	}
}
