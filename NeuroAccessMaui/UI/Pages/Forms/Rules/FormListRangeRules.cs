namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// Combines the list ranges a field's validation is wrapped in. A form may wrap a field's validation in several list
	/// ranges, each around the one before, and every one of them applies: the answer needs at least the largest of their
	/// minimums and at most the smallest of their maximums.
	/// </summary>
	public static class FormListRangeRules
	{
		/// <summary>
		/// The most list ranges the page unwraps. A field wrapped deeper can't be checked on the phone, since the form parser
		/// checks the ranges one inside the other.
		/// </summary>
		public const int MaxDepth = 8;

		/// <summary>
		/// Combines the list ranges around a field's validation.
		/// </summary>
		/// <param name="Ranges">The minimum and maximum of each list range, outermost first. A minimum of 0 or less means none,
		/// and a maximum of <see cref="int.MaxValue"/> means none.</param>
		/// <param name="Min">The least number of values the answer needs, or null.</param>
		/// <param name="Max">The most values the answer may have, or null.</param>
		/// <returns>If the ranges could be combined; false when there are more than <see cref="MaxDepth"/>.</returns>
		public static bool TryCombine(IReadOnlyList<(int Min, int Max)> Ranges, out int? Min, out int? Max)
		{
			Min = null;
			Max = null;

			if (Ranges.Count > MaxDepth)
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
