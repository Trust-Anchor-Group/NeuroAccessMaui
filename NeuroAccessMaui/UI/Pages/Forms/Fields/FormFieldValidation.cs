using NeuroAccessMaui.UI.Pages.Forms.Rules;
using Waher.Networking.XMPP.DataForms;
using Waher.Networking.XMPP.DataForms.ValidationMethods;

namespace NeuroAccessMaui.UI.Pages.Forms.Fields
{
	/// <summary>
	/// What a field's validation asks of its answer, with every list range around it unwrapped: its pattern, its range, and the
	/// number of values it allows.
	/// </summary>
	/// <remarks>
	/// A form can wrap a field's validation in several list ranges, each around the one before. The page unwraps them all, so
	/// it always finds a pattern inside and checks it with a time limit. A field wrapped deeper than
	/// <see cref="FormFieldChecks.MaxRangeDepth"/>, or with a validation the page doesn't know, can't be checked: the page then
	/// never asks the form parser to check it either, since the parser would run whatever is inside without a time limit.
	/// </remarks>
	internal sealed class FormFieldValidation
	{
		/// <summary>
		/// Creates what a field's validation asks of its answer.
		/// </summary>
		/// <param name="IsCheckable">If the page can check the field's values at all.</param>
		/// <param name="Pattern">The field's regular expression, or null.</param>
		/// <param name="RangeMin">The smallest value allowed, or null.</param>
		/// <param name="RangeMax">The largest value allowed, or null.</param>
		/// <param name="MinCount">The least number of values, or null.</param>
		/// <param name="MaxCount">The most values, or null.</param>
		private FormFieldValidation(bool IsCheckable, string? Pattern, string? RangeMin, string? RangeMax, int? MinCount, int? MaxCount)
		{
			this.IsCheckable = IsCheckable;
			this.Pattern = Pattern;
			this.RangeMin = RangeMin;
			this.RangeMax = RangeMax;
			this.MinCount = MinCount;
			this.MaxCount = MaxCount;
		}

		/// <summary>
		/// If the page can check the field's values at all.
		/// </summary>
		public bool IsCheckable { get; }

		/// <summary>
		/// The field's regular expression, or null.
		/// </summary>
		public string? Pattern { get; }

		/// <summary>
		/// The smallest value the form allows, as the form writes it, or null.
		/// </summary>
		public string? RangeMin { get; }

		/// <summary>
		/// The largest value the form allows, as the form writes it, or null.
		/// </summary>
		public string? RangeMax { get; }

		/// <summary>
		/// The least number of values the answer needs, or null.
		/// </summary>
		public int? MinCount { get; }

		/// <summary>
		/// The most values the answer may have, or null.
		/// </summary>
		public int? MaxCount { get; }

		/// <summary>
		/// Reads what a field's validation asks of its answer.
		/// </summary>
		/// <param name="Field">The field.</param>
		/// <returns>What the validation asks.</returns>
		public static FormFieldValidation Of(Field Field)
		{
			ValidationMethod? Method = Field.ValidationMethod;
			List<(int Min, int Max)> Ranges = [];

			while (Method is ListRangeValidation ListRange)
			{
				Ranges.Add((ListRange.Min, ListRange.Max));

				// Walking further would only collect ranges the page refuses anyway.
				if (Ranges.Count > FormFieldChecks.MaxRangeDepth)
					break;

				Method = ListRange.Additional;
			}

			if (!FormFieldChecks.TryCombineRanges(Ranges, out int? MinCount, out int? MaxCount) || !IsKnown(Method))
				return new FormFieldValidation(false, null, null, null, null, null);

			string? Pattern = Method is RegexValidation PatternMethod && !string.IsNullOrEmpty(PatternMethod.Pattern)
				? PatternMethod.Pattern
				: null;

			string? RangeMin = null;
			string? RangeMax = null;

			if (Method is RangeValidation RangeMethod)
			{
				RangeMin = string.IsNullOrWhiteSpace(RangeMethod.Min) ? null : RangeMethod.Min.Trim();
				RangeMax = string.IsNullOrWhiteSpace(RangeMethod.Max) ? null : RangeMethod.Max.Trim();
			}

			return new FormFieldValidation(true, Pattern, RangeMin, RangeMax, MinCount, MaxCount);
		}

		/// <summary>
		/// Tells if a validation, with the list ranges around it unwrapped, is one the page knows: none, basic, open, a range or
		/// a pattern. A pattern and a range are basic validations too.
		/// </summary>
		/// <param name="Method">The validation.</param>
		/// <returns>If the page knows it.</returns>
		private static bool IsKnown(ValidationMethod? Method)
		{
			return Method is null or BasicValidation or OpenValidation;
		}
	}
}
