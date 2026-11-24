using System.Text.RegularExpressions;

namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// Decides what kind of value a single-value form field holds, from its data type name, its pattern and its value.
	/// </summary>
	/// <remarks>
	/// The form parser maps xs:duration, xdc:color and xdc:colorAlpha to plain strings, so the original data type name is lost
	/// for them. Colours are still recognized by the pattern things send with them (six or eight hexadecimal digits), and a
	/// duration by a value written as an ISO 8601 duration. A duration field that arrives empty shows as plain text.
	/// </remarks>
	public static partial class FormDataTypeRules
	{
		/// <summary>
		/// Decides the kind of value of a field.
		/// </summary>
		/// <param name="DataTypeName">The data type name the parsed form gives, such as xs:int, or null.</param>
		/// <param name="Pattern">The field's regular expression, or null.</param>
		/// <param name="Values">The field's values as they came in, or null.</param>
		/// <returns>The kind of value.</returns>
		public static FormValueKind KindOf(string? DataTypeName, string? Pattern, IReadOnlyList<string>? Values)
		{
			switch (DataTypeName?.Trim().ToLowerInvariant())
			{
				case "xs:boolean":
					return FormValueKind.Boolean;

				case "xs:byte":
					return FormValueKind.Byte;

				case "xs:short":
					return FormValueKind.Short;

				case "xs:int":
					return FormValueKind.Int;

				case "xs:long":
					return FormValueKind.Long;

				case "xs:integer":
					return FormValueKind.Integer;

				case "xs:decimal":
					return FormValueKind.Decimal;

				case "xs:double":
					return FormValueKind.Double;

				case "xs:date":
					return FormValueKind.Date;

				case "xs:time":
					return FormValueKind.Time;

				case "xs:datetime":
					return FormValueKind.DateTime;

				case "xs:duration":
					return FormValueKind.Duration;

				case "xdc:color":
					return FormValueKind.Color;

				case "xdc:coloralpha":
					return FormValueKind.ColorAlpha;

				case "xs:anyuri":
					return FormValueKind.Uri;
			}

			int Digits = ColorDigitsOf(Pattern);
			if (Digits == 6)
				return FormValueKind.Color;
			else if (Digits == 8)
				return FormValueKind.ColorAlpha;

			if (string.IsNullOrEmpty(Pattern) && Values is not null && Values.Count == 1 && FormValueFormat.IsDurationText(Values[0]))
				return FormValueKind.Duration;

			return FormValueKind.Text;
		}

		/// <summary>
		/// Tells if a pattern asks for a colour written as hexadecimal digits, and how many.
		/// </summary>
		/// <param name="Pattern">The field's regular expression, or null.</param>
		/// <returns>6 or 8 for a colour pattern, otherwise 0.</returns>
		public static int ColorDigitsOf(string? Pattern)
		{
			if (string.IsNullOrWhiteSpace(Pattern))
				return 0;

			Match M = ColorPattern().Match(Pattern.Trim());
			if (!M.Success)
				return 0;

			return M.Groups["n"].Value == "8" ? 8 : 6;
		}

		/// <summary>
		/// A pattern of six or eight hexadecimal digits, such as ^[0-9a-fA-F]{6}$, with the character class in any order.
		/// </summary>
		[GeneratedRegex(@"^\^?\[(?:0-9a-fA-F|0-9A-Fa-f|a-fA-F0-9|A-Fa-f0-9|a-f0-9A-F|A-F0-9a-f)\]\{(?<n>6|8)\}\$?$")]
		private static partial Regex ColorPattern();
	}
}
