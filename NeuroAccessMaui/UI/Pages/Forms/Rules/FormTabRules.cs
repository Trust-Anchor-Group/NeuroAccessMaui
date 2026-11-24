namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// Decides the tabs of a form whose layout has pages: one tab for each page with something to show, a tab without a
	/// label is called "Page N" with N counting only the tabs shown, and the label of a form's only shown page becomes a
	/// heading, since one page shows no tabs.
	/// </summary>
	public static class FormTabRules
	{
		/// <summary>
		/// Plans the tabs for the pages of a form's layout.
		/// </summary>
		/// <param name="Pages">For each page of the layout, in order: its label, and if it has anything to show.</param>
		/// <returns>The tabs, in order, one for each page with something to show.</returns>
		public static IReadOnlyList<FormTabPlan> Plan(IReadOnlyList<(string? Label, bool HasContent)> Pages)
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
