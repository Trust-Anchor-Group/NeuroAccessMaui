namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// What checking a value against a form field's regular expression found.
	/// </summary>
	public enum FormPatternResult
	{
		/// <summary>
		/// The whole value matches the pattern.
		/// </summary>
		Match,

		/// <summary>
		/// The value doesn't match the pattern.
		/// </summary>
		NoMatch,

		/// <summary>
		/// The value can't be checked: the pattern doesn't compile, or checking took longer than allowed.
		/// </summary>
		CannotCheck
	}
}
