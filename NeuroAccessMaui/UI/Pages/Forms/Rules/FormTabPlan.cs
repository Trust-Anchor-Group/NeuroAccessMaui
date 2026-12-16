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
	public readonly record struct FormTabPlan(int Index, int Position, int Number, string? Label)
	{
		/// <summary>
		/// Plans the tabs for the pages of a form's layout.
		/// </summary>
		/// <param name="Pages">For each page of the layout, in order: its label, and if it has anything to show.</param>
		/// <returns>The tabs, in order, one for each page with something to show.</returns>
		public static IReadOnlyList<FormTabPlan> Create(IReadOnlyList<(string? Label, bool HasContent)> Pages)
		{
			List<FormTabPlan> Tabs = [];

			for (int i = 0; i < Pages.Count; i++)
			{
				(string? Label, bool HasContent) = Pages[i];
				if (!HasContent)
					continue;

				string? Trimmed = string.IsNullOrWhiteSpace(Label) ? null : Label.Trim();
				Tabs.Add(new FormTabPlan(i, i + 1, Tabs.Count + 1, Trimmed));
			}

			return Tabs;
		}

		/// <summary>
		/// The heading shown above the answers when a form shows only one page, so its label isn't lost without tabs.
		/// </summary>
		/// <param name="Tabs">The tabs planned.</param>
		/// <returns>The only page's label, or null when there are several pages or the page has no label.</returns>
		public static string? SinglePageHeading(IReadOnlyList<FormTabPlan> Tabs)
		{
			return Tabs.Count == 1 ? Tabs[0].Label : null;
		}
	}
}
