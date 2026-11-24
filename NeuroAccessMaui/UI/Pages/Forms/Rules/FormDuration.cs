namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// A length of time as the form page edits it: whole hours, minutes and seconds.
	/// </summary>
	/// <param name="Hours">Whole hours, days included as 24 hours each.</param>
	/// <param name="Minutes">Whole minutes.</param>
	/// <param name="Seconds">Whole seconds.</param>
	public readonly record struct FormDuration(int Hours, int Minutes, int Seconds);
}
