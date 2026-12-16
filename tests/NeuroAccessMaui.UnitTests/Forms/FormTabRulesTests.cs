using NeuroAccessMaui.UI.Pages.Forms.Rules;

namespace NeuroAccessMaui.UnitTests.Forms;

/// <summary>
/// Checks the tabs of a form whose layout has pages: one for each page with something to show, "Page N" counting only the
/// tabs shown, and the label of a form's only page as a heading.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class FormTabRulesTests
{
	/// <summary>Numbers unlabelled tabs among the tabs shown, skipping empty pages, and keys each tab by its page's position.</summary>
	[TestMethod]
	public void Test_01_PageNumbers_CountShownTabsOnly()
	{
		(string?, bool)[] Pages =
		[
			(null, false),
			("Settings", true),
			(null, true),
			("  ", false),
			(string.Empty, true)
		];

		IReadOnlyList<FormTabPlan> Tabs = FormTabRules.Plan(Pages);

		Assert.AreEqual(3, Tabs.Count);
		Assert.AreEqual(new FormTabPlan(1, 2, 1, "Settings"), Tabs[0]);
		Assert.AreEqual(new FormTabPlan(2, 3, 2, null), Tabs[1]);
		Assert.AreEqual(new FormTabPlan(4, 5, 3, null), Tabs[2]);
		Assert.IsNull(FormTabRules.SinglePageHeading(Tabs));
	}

	/// <summary>Shows the label of a form's only shown page as a heading, and nothing for a page without a label.</summary>
	[TestMethod]
	public void Test_02_SinglePage_LabelIsHeading()
	{
		IReadOnlyList<FormTabPlan> Tabs = FormTabRules.Plan([(" Lamp ", true), ("Empty", false)]);

		Assert.AreEqual(1, Tabs.Count);
		Assert.AreEqual("Lamp", FormTabRules.SinglePageHeading(Tabs));

		Tabs = FormTabRules.Plan([(null, true)]);
		Assert.IsNull(FormTabRules.SinglePageHeading(Tabs));

		Assert.AreEqual(0, FormTabRules.Plan([]).Count);
		Assert.IsNull(FormTabRules.SinglePageHeading([]));
	}
}
