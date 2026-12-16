using System.Text.RegularExpressions;

namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// Checks values against a form field's regular expression without ever hanging: the pattern is compiled once with a
	/// time limit for each check, and a pattern that doesn't compile, or a check that runs out of time, counts as "can't
	/// check".
	/// </summary>
	/// <remarks>
	/// A value matches as the form parser decides it: the first match must start at the beginning and cover the whole value.
	/// The pattern is compiled with the same options as the form parser uses, so a value this check has accepted or refused in
	/// time is checked as quickly by the parser.
	/// </remarks>
	public sealed class FormPatternCheck
	{
		/// <summary>
		/// How long one check may take before the value counts as one that can't be checked.
		/// </summary>
		public static readonly TimeSpan DefaultTimeout = TimeSpan.FromMilliseconds(100);

		private readonly Regex? expression;

		/// <summary>
		/// Compiles a pattern for checking, with the default time limit.
		/// </summary>
		/// <param name="Pattern">The field's regular expression.</param>
		public FormPatternCheck(string Pattern)
			: this(Pattern, DefaultTimeout)
		{
		}

		/// <summary>
		/// Compiles a pattern for checking.
		/// </summary>
		/// <param name="Pattern">The field's regular expression.</param>
		/// <param name="Timeout">How long one check may take.</param>
		public FormPatternCheck(string Pattern, TimeSpan Timeout)
		{
			this.Pattern = Pattern;

			try
			{
				this.expression = new Regex(Pattern, RegexOptions.None, Timeout);
			}
			catch (ArgumentException)
			{
				this.expression = null;
			}
		}

		/// <summary>
		/// The pattern checked against.
		/// </summary>
		public string Pattern { get; }

		/// <summary>
		/// If the pattern compiled, so values can be checked at all.
		/// </summary>
		public bool IsUsable => this.expression is not null;

		/// <summary>
		/// Checks one value against the pattern.
		/// </summary>
		/// <param name="Value">The value.</param>
		/// <returns>If the value matches, doesn't match, or can't be checked.</returns>
		public FormPatternResult Check(string Value)
		{
			if (this.expression is null)
				return FormPatternResult.CannotCheck;

			try
			{
				Match M = this.expression.Match(Value);
				return M.Success && M.Index == 0 && M.Length == Value.Length ? FormPatternResult.Match : FormPatternResult.NoMatch;
			}
			catch (RegexMatchTimeoutException)
			{
				return FormPatternResult.CannotCheck;
			}
		}

		/// <summary>
		/// Checks several values against the pattern. Any value that can't be checked makes the result "can't check"; otherwise
		/// any value that doesn't match makes it "no match".
		/// </summary>
		/// <param name="Values">The values.</param>
		/// <returns>The combined result; a match when there are no values.</returns>
		public FormPatternResult CheckAll(IEnumerable<string> Values)
		{
			FormPatternResult Result = FormPatternResult.Match;

			foreach (string Value in Values)
			{
				FormPatternResult One = this.Check(Value);
				if (One == FormPatternResult.CannotCheck)
					return One;
				else if (One == FormPatternResult.NoMatch)
					Result = One;
			}

			return Result;
		}
	}
}
