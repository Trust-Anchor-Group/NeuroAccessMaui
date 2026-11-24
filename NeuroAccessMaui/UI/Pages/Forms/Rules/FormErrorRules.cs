using System.Globalization;
using System.Text.RegularExpressions;

namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// Names the problems behind the English error texts the form parser sets on fields when it checks a value, so the page
	/// can say them in the user's language.
	/// </summary>
	public static partial class FormErrorRules
	{
		/// <summary>
		/// Names the problem behind an error text from the form parser.
		/// </summary>
		/// <param name="Error">The error text, or null when there is none.</param>
		/// <param name="Count">The number of answers the text names, for <see cref="FormFieldProblem.TooFew"/> and
		/// <see cref="FormFieldProblem.TooMany"/>; otherwise 0.</param>
		/// <returns>The problem; <see cref="FormFieldProblem.Other"/> for a text this page doesn't know, such as one the
		/// sender wrote.</returns>
		public static FormFieldProblem ProblemOf(string? Error, out int Count)
		{
			Count = 0;

			if (string.IsNullOrWhiteSpace(Error))
				return FormFieldProblem.None;

			string Text = Error.Trim();

			switch (Text)
			{
				case "Required field.":
					return FormFieldProblem.Required;

				case "Invalid input.":
				case "Invalid boolean value.":
				case "Only one value allowed.":
					return FormFieldProblem.Format;

				case "Value out of range.":
					return FormFieldProblem.Range;

				case "Value not in allowed set of options.":
					return FormFieldProblem.NotAnOption;

				case "Invalid JID.":
					return FormFieldProblem.ChatAddress;
			}

			Match M = AtLeast().Match(Text);
			if (M.Success && int.TryParse(M.Groups["n"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out Count))
				return FormFieldProblem.TooFew;

			M = AtMost().Match(Text);
			if (M.Success && int.TryParse(M.Groups["n"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out Count))
				return FormFieldProblem.TooMany;

			Count = 0;
			return FormFieldProblem.Other;
		}

		/// <summary>
		/// The parser's text when too few values are given, such as "At least 2 values need to be provided."
		/// </summary>
		[GeneratedRegex(@"^At least (?<n>\d{1,9}) values? needs? to be provided\.$")]
		private static partial Regex AtLeast();

		/// <summary>
		/// The parser's text when too many values are given, such as "At most 1 value can be provided."
		/// </summary>
		[GeneratedRegex(@"^At most (?<n>\d{1,9}) values? can be provided\.$")]
		private static partial Regex AtMost();
	}
}
