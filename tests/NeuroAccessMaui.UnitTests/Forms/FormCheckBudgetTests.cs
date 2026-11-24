using NeuroAccessMaui.UI.Pages.Forms.Rules;

namespace NeuroAccessMaui.UnitTests.Forms;

/// <summary>
/// Checks the limits on pattern checks on the main thread: a few short values per field, and one time budget for all the
/// fields of a form while the page lays it out.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class FormCheckBudgetTests
{
	/// <summary>Lets at most three values, each at most 1 KiB, be checked on the main thread.</summary>
	[TestMethod]
	public void Test_01_Fits()
	{
		Assert.AreEqual(3, FormCheckBudget.MaxValues);
		Assert.AreEqual(1024, FormCheckBudget.MaxValueLength);

		Assert.IsTrue(FormCheckBudget.Fits([]));
		Assert.IsTrue(FormCheckBudget.Fits(["a", "b", "c"]));
		Assert.IsFalse(FormCheckBudget.Fits(["a", "b", "c", "d"]));
		Assert.IsTrue(FormCheckBudget.Fits([new string('x', 1024)]));
		Assert.IsFalse(FormCheckBudget.Fits(["a", new string('x', 1025)]));
	}

	/// <summary>Takes the time of each check from the form's budget, and allows no more checks once it is spent.</summary>
	[TestMethod]
	public void Test_02_BudgetIsShared()
	{
		FormCheckBudget Budget = new(TimeSpan.FromMilliseconds(300));

		Assert.IsFalse(Budget.IsSpent);
		Assert.IsTrue(FormCheckBudget.Allows(["a"], Budget));

		Budget.Spend(TimeSpan.FromMilliseconds(120));
		Budget.Spend(TimeSpan.FromMilliseconds(120));
		Assert.AreEqual(TimeSpan.FromMilliseconds(60), Budget.Left);
		Assert.IsTrue(FormCheckBudget.Allows(["a"], Budget));

		Budget.Spend(TimeSpan.FromMilliseconds(100));
		Assert.IsTrue(Budget.IsSpent);
		Assert.IsFalse(FormCheckBudget.Allows(["a"], Budget));
	}

	/// <summary>Allows values that fit when no budget applies, as when the user edits, and never values that don't fit.</summary>
	[TestMethod]
	public void Test_03_NoBudget()
	{
		Assert.IsTrue(FormCheckBudget.Allows(["a", "b"], null));
		Assert.IsFalse(FormCheckBudget.Allows(["a", "b", "c", "d"], null));
		Assert.IsFalse(FormCheckBudget.Allows([new string('x', 2048)], new FormCheckBudget(TimeSpan.FromSeconds(1))));
	}

	/// <summary>Gives the whole form 300 milliseconds while the page lays it out.</summary>
	[TestMethod]
	public void Test_04_LayoutTotal()
	{
		Assert.AreEqual(TimeSpan.FromMilliseconds(300), FormCheckBudget.LayoutTotal);
	}
}
