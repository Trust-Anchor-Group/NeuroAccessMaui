namespace NeuroAccessMaui.UI.Pages.Main.Settings.FreeSpace
{
	/// <summary>
	/// A size as people read it: a number, written in the user's culture, and its unit. The page puts them together with the
	/// unit's localized text, such as "{0} MB".
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	/// <param name="Number">The number, such as "84" or "8,4".</param>
	/// <param name="Unit">The unit.</param>
	public sealed record SizeAmount(string Number, SizeUnit Unit);
}
