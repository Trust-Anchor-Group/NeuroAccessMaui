namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// Limits how much checking against a field's pattern the page does on the main thread. Only a few short values are
	/// checked there; more or longer values are checked off the main thread, or, for values the form came with while the page
	/// is laid out, not at all until the user changes them. While a form is laid out, all its fields share one time budget.
	/// </summary>
	public sealed class FormCheckBudget
	{
		/// <summary>
		/// The most values of one field checked on the main thread.
		/// </summary>
		public const int MaxValues = 3;

		/// <summary>
		/// The longest value, in characters, checked on the main thread.
		/// </summary>
		public const int MaxValueLength = 1024;

		/// <summary>
		/// How long all the fields of a form may spend on pattern checks on the main thread while the page lays it out.
		/// </summary>
		public static readonly TimeSpan LayoutTotal = TimeSpan.FromMilliseconds(300);

		private TimeSpan left;

		/// <summary>
		/// Creates a budget.
		/// </summary>
		/// <param name="Total">The time all checks together may take.</param>
		public FormCheckBudget(TimeSpan Total)
		{
			this.left = Total;
		}

		/// <summary>
		/// The time left for checks.
		/// </summary>
		public TimeSpan Left => this.left;

		/// <summary>
		/// If no time is left, so no more values are checked on the main thread.
		/// </summary>
		public bool IsSpent => this.left <= TimeSpan.Zero;

		/// <summary>
		/// Takes the time a check took from the budget.
		/// </summary>
		/// <param name="Elapsed">The time the check took.</param>
		public void Spend(TimeSpan Elapsed)
		{
			if (Elapsed > TimeSpan.Zero)
				this.left -= Elapsed;
		}

		/// <summary>
		/// Tells if a field's values are few and short enough to be checked on the main thread.
		/// </summary>
		/// <param name="Values">The values.</param>
		/// <returns>If there are at most <see cref="MaxValues"/> values, each at most <see cref="MaxValueLength"/> characters.</returns>
		public static bool Fits(IReadOnlyList<string> Values)
		{
			if (Values.Count > MaxValues)
				return false;

			foreach (string Value in Values)
			{
				if (Value.Length > MaxValueLength)
					return false;
			}

			return true;
		}

		/// <summary>
		/// Tells if a field's values may be checked on the main thread now: they fit, and, when a budget applies, time is left.
		/// </summary>
		/// <param name="Values">The values.</param>
		/// <param name="Budget">The budget of the form being laid out, or null when none applies.</param>
		/// <returns>If the values may be checked on the main thread.</returns>
		public static bool Allows(IReadOnlyList<string> Values, FormCheckBudget? Budget)
		{
			return Fits(Values) && (Budget is null || !Budget.IsSpent);
		}
	}
}
