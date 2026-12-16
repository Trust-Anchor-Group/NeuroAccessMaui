using NeuroAccessMaui.UI.Pages.Forms.Rules;
using Waher.Networking.XMPP.DataForms;
using Waher.Networking.XMPP.DataForms.FieldTypes;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// Makes what the page shows for each field of a form, by its type and data type.
	/// </summary>
	internal static class FormFieldFactory
	{
		/// <summary>
		/// Makes what the page shows for a field.
		/// </summary>
		/// <param name="Field">The field.</param>
		/// <param name="Host">The page.</param>
		/// <returns>The item, or null for a hidden field, or one with nothing to show.</returns>
		public static FormElementItem? Create(Field Field, IFormFieldHost Host)
		{
			switch (Field)
			{
				case HiddenField:
					return null;

				case MediaField Media:
					return FormMediaItem.TryCreate(Media);

				case FixedField:
					return FormFixedItem.TryCreate(Field);

				case BooleanField:
					return new BooleanFieldItem(Field, Host);

				case ListSingleField:
					return new ChoiceFieldItem(Field, Host);

				case ListMultiField:
					return new MultiChoiceFieldItem(Field, Host);

				case JidSingleField:
					return new TextFieldItem(Field, Host, TextFieldStyle.ChatAddress);

				case JidMultiField:
					return new MultiTextFieldItem(Field, Host, true);

				case TextMultiField:
					return new MultiTextFieldItem(Field, Host, false);

				case TextPrivateField:
					return new TextFieldItem(Field, Host, TextFieldStyle.Secret);

				default:
					return CreateSingle(Field, Host);
			}
		}

		/// <summary>
		/// The regular expression of a field, also when it sits inside list ranges, or null.
		/// </summary>
		/// <param name="Field">The field.</param>
		/// <returns>The pattern, or null.</returns>
		public static string? PatternOf(Field Field)
		{
			return FormFieldValidation.Of(Field).Pattern;
		}

		private static FormFieldItem CreateSingle(Field Field, IFormFieldHost Host)
		{
			FormValueKind Kind = FormDataTypeRules.KindOf(Field.DataType?.TypeName, PatternOf(Field), Field.ValueStrings);

			switch (Kind)
			{
				case FormValueKind.Boolean:
					return new BooleanFieldItem(Field, Host);

				case FormValueKind.Byte:
				case FormValueKind.Short:
				case FormValueKind.Int:
				case FormValueKind.Long:
				case FormValueKind.Integer:
				case FormValueKind.Decimal:
				case FormValueKind.Double:
					return new NumberFieldItem(Field, Host, Kind);

				case FormValueKind.Date:
				case FormValueKind.Time:
				case FormValueKind.DateTime:
					return new DateFieldItem(Field, Host, Kind);

				case FormValueKind.Duration:
					if (DurationFieldItem.CanEdit(Field.ValueStrings))
						return new DurationFieldItem(Field, Host);
					else
						return new TextFieldItem(Field, Host, TextFieldStyle.Plain);

				case FormValueKind.Color:
					return new ColorFieldItem(Field, Host, false);

				case FormValueKind.ColorAlpha:
					return new ColorFieldItem(Field, Host, true);

				case FormValueKind.Uri:
					return new TextFieldItem(Field, Host, TextFieldStyle.Web);

				default:
					return new TextFieldItem(Field, Host, TextFieldStyle.Plain);
			}
		}
	}
}
