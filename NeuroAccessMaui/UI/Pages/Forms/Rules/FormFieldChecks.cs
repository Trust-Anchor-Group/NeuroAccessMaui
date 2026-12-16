namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// Checks that every kind of answer shares: a required answer, and the number of values a list allows.
	/// </summary>
	public static class FormFieldChecks
	{
		/// <summary>
		/// Tells if a required answer is missing.
		/// </summary>
		/// <param name="Required">If the answer is required.</param>
		/// <param name="Values">The values the user has now.</param>
		/// <returns>If the answer is required and has no value.</returns>
		public static bool IsMissing(bool Required, IReadOnlyList<string>? Values)
		{
			return Required && FormChangeRules.Normalize(Values).Count == 0;
		}

		/// <summary>
		/// Checks the number of values against the least and most a form allows.
		/// </summary>
		/// <param name="Count">The number of values.</param>
		/// <param name="Min">The least number allowed, or null.</param>
		/// <param name="Max">The most allowed, or null.</param>
		/// <returns><see cref="FormFieldProblem.TooFew"/>, <see cref="FormFieldProblem.TooMany"/> or
		/// <see cref="FormFieldProblem.None"/>.</returns>
		public static FormFieldProblem CheckCount(int Count, int? Min, int? Max)
		{
			if (Min.HasValue && Count < Min.Value)
				return FormFieldProblem.TooFew;

			if (Max.HasValue && Count > Max.Value)
				return FormFieldProblem.TooMany;

			return FormFieldProblem.None;
		}

		/// <summary>
		/// The most list ranges the page unwraps. A field wrapped deeper can't be checked on the phone, since the form parser
		/// checks the ranges one inside the other.
		/// </summary>
		public const int MaxRangeDepth = 8;

		/// <summary>
		/// Combines the list ranges around a field's validation.
		/// </summary>
		/// <param name="Ranges">The minimum and maximum of each list range, outermost first. A minimum of 0 or less means none,
		/// and a maximum of <see cref="int.MaxValue"/> means none.</param>
		/// <param name="Min">The least number of values the answer needs, or null.</param>
		/// <param name="Max">The most values the answer may have, or null.</param>
		/// <returns>Whether the range count is within <see cref="MaxRangeDepth"/>.</returns>
		public static bool TryCombineRanges(IReadOnlyList<(int Min, int Max)> Ranges, out int? Min, out int? Max)
		{
			Min = null;
			Max = null;

			if (Ranges.Count > MaxRangeDepth)
				return false;

			int Low = 0;
			int High = int.MaxValue;

			foreach ((int RangeMin, int RangeMax) in Ranges)
			{
				Low = Math.Max(Low, RangeMin);
				High = Math.Min(High, RangeMax);
			}

			if (Low > 0)
				Min = Low;

			if (High < int.MaxValue)
				Max = High;

			return true;
		}
	}
}
