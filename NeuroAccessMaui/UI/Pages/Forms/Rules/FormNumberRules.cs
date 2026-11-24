using NeuroAccessMaui.Services.Localization;

namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// Rules for number answers: which kinds are whole numbers, the bounds of each kind, checking a typed number, the minus
	/// and plus buttons, and when the keyboard needs a minus key.
	/// </summary>
	public static class FormNumberRules
	{
		/// <summary>
		/// Tells if a kind of value is a number.
		/// </summary>
		/// <param name="Kind">The kind of value.</param>
		/// <returns>If it is a number.</returns>
		public static bool IsNumber(FormValueKind Kind)
		{
			return IsWholeNumber(Kind) || Kind is FormValueKind.Decimal or FormValueKind.Double;
		}

		/// <summary>
		/// Tells if a kind of value is a whole number.
		/// </summary>
		/// <param name="Kind">The kind of value.</param>
		/// <returns>If it is a whole number.</returns>
		public static bool IsWholeNumber(FormValueKind Kind)
		{
			return Kind is FormValueKind.Byte or FormValueKind.Short or FormValueKind.Int or FormValueKind.Long or FormValueKind.Integer;
		}

		/// <summary>
		/// The smallest and largest numbers a kind of whole number holds.
		/// </summary>
		/// <param name="Kind">The kind of value.</param>
		/// <returns>The bounds; null where the kind has none.</returns>
		public static (decimal? Min, decimal? Max) BoundsOf(FormValueKind Kind)
		{
			switch (Kind)
			{
				case FormValueKind.Byte:
					return (sbyte.MinValue, sbyte.MaxValue);

				case FormValueKind.Short:
					return (short.MinValue, short.MaxValue);

				case FormValueKind.Int:
					return (int.MinValue, int.MaxValue);

				case FormValueKind.Long:
					return (long.MinValue, long.MaxValue);

				default:
					return (null, null);
			}
		}

		/// <summary>
		/// Combines the range a form gives with the bounds of the kind of number, keeping the narrower of each.
		/// </summary>
		/// <param name="Kind">The kind of value.</param>
		/// <param name="Min">The smallest number the form allows, or null.</param>
		/// <param name="Max">The largest number the form allows, or null.</param>
		/// <returns>The range the answer must be in.</returns>
		public static (decimal? Min, decimal? Max) RangeOf(FormValueKind Kind, decimal? Min, decimal? Max)
		{
			(decimal? KindMin, decimal? KindMax) = BoundsOf(Kind);

			decimal? Low = Min.HasValue && KindMin.HasValue ? Math.Max(Min.Value, KindMin.Value) : Min ?? KindMin;
			decimal? High = Max.HasValue && KindMax.HasValue ? Math.Min(Max.Value, KindMax.Value) : Max ?? KindMax;

			return (Low, High);
		}

		/// <summary>
		/// Checks a number the user typed.
		/// </summary>
		/// <param name="Reading">The number as the app's culture reads it.</param>
		/// <param name="Kind">The kind of number.</param>
		/// <param name="Min">The smallest number allowed, or null.</param>
		/// <param name="Max">The largest number allowed, or null.</param>
		/// <returns>What is wrong, or <see cref="FormFieldProblem.None"/>. An empty answer is not a problem here.</returns>
		public static FormFieldProblem Check(NumberReading Reading, FormValueKind Kind, decimal? Min, decimal? Max)
		{
			if (Reading.Status == NumberReadingStatus.Empty)
				return FormFieldProblem.None;

			bool Whole = IsWholeNumber(Kind);

			if (!Reading.IsNumber)
				return Whole ? FormFieldProblem.WholeNumber : FormFieldProblem.Number;

			if (Whole && decimal.Truncate(Reading.Value) != Reading.Value)
				return FormFieldProblem.WholeNumber;

			(decimal? Low, decimal? High) = RangeOf(Kind, Min, Max);

			if ((Low.HasValue && Reading.Value < Low.Value) || (High.HasValue && Reading.Value > High.Value))
				return FormFieldProblem.Range;

			return FormFieldProblem.None;
		}

		/// <summary>
		/// The number the minus or plus button gives: one less or one more, kept within the range. When the answer isn't a
		/// number yet, the buttons start from the lowest number allowed, or from zero.
		/// </summary>
		/// <param name="Current">The number now, or null when the answer isn't a number.</param>
		/// <param name="Direction">-1 for minus, 1 for plus.</param>
		/// <param name="Min">The smallest number allowed, or null.</param>
		/// <param name="Max">The largest number allowed, or null.</param>
		/// <returns>The new number.</returns>
		public static decimal Step(decimal? Current, int Direction, decimal? Min, decimal? Max)
		{
			decimal Value;

			if (Current.HasValue)
				Value = decimal.Truncate(Current.Value) + Math.Sign(Direction);
			else
				Value = Min ?? 0;

			if (Min.HasValue && Value < Min.Value)
				Value = Min.Value;

			if (Max.HasValue && Value > Max.Value)
				Value = Max.Value;

			return Value;
		}

		/// <summary>
		/// Tells if a number answer may be negative, so its keyboard needs a minus key.
		/// </summary>
		/// <param name="Min">The smallest number allowed, from <see cref="RangeOf"/>, or null when there is none.</param>
		/// <returns>If a number below zero is allowed.</returns>
		public static bool AllowsNegative(decimal? Min)
		{
			return !Min.HasValue || Min.Value < 0;
		}
	}
}
