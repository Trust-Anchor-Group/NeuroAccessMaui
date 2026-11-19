using NeuroAccessMaui.UI.Pages.Main.Home;

namespace NeuroAccessMaui.UnitTests.Home;

/// <summary>Checks how many columns Home's shortcuts use for the phone's text size.</summary>
[TestClass, TestCategory("Unit")]
public sealed class HomeShortcutLayoutTests
{
	/// <summary>Uses two columns at normal and slightly larger text sizes.</summary>
	[TestMethod]
	public void Test_01_NormalText_TwoColumns()
	{
		Assert.AreEqual(2, HomeShortcutLayout.ColumnsFor(0.85));
		Assert.AreEqual(2, HomeShortcutLayout.ColumnsFor(1.0));
		Assert.AreEqual(2, HomeShortcutLayout.ColumnsFor(1.15));
	}

	/// <summary>Uses one column from 1.2 times the normal text size, up to the largest sizes.</summary>
	[TestMethod]
	public void Test_02_LargeText_OneColumn()
	{
		Assert.AreEqual(1, HomeShortcutLayout.ColumnsFor(HomeShortcutLayout.OneColumnFromScale));
		Assert.AreEqual(1, HomeShortcutLayout.ColumnsFor(1.3));
		Assert.AreEqual(1, HomeShortcutLayout.ColumnsFor(2.0));
	}

	/// <summary>Counts an unknown text size as normal.</summary>
	[TestMethod]
	public void Test_03_UnknownScale_TwoColumns()
	{
		Assert.AreEqual(2, HomeShortcutLayout.ColumnsFor(double.NaN));
		Assert.AreEqual(2, HomeShortcutLayout.ColumnsFor(double.PositiveInfinity));
	}
}
