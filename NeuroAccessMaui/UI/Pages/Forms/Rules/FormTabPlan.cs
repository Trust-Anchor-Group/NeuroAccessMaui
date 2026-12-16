namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// One tab of a form page, as planned from a page of the form's layout.
	/// </summary>
	/// <param name="Index">The page's index in the layout, from 0.</param>
	/// <param name="Position">The page's position in the layout, from 1, which keys the tab's automation id and stays the same
	/// when pages before it have nothing to show.</param>
	/// <param name="Number">The tab's number among the tabs shown, from 1, for the label "Page N".</param>
	/// <param name="Label">The page's label, trimmed, or null when it has none.</param>
	public readonly record struct FormTabPlan(int Index, int Position, int Number, string? Label);
}
