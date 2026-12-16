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
	}
}
