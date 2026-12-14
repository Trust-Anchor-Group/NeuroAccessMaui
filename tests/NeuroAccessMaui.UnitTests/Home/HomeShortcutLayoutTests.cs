using NeuroAccessMaui.UI.Pages.Main.Home;

namespace NeuroAccessMaui.UnitTests.Home;

/// <summary>Checks how many columns Home's shortcuts use for the phone's text size.</summary>
[TestClass, TestCategory("Unit")]
public sealed class HomeShortcutLayoutTests
{
	/// <summary>Switches to one column at the large text threshold.</summary>
	/// <param name="TextScale">The phone's text size, as a multiple of the normal size.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(0.85, 2)]
	[DataRow(1.0, 2)]
	[DataRow(1.15, 2)]
	[DataRow(HomeShortcutLayout.OneColumnFromScale, 1)]
	[DataRow(1.3, 1)]
	[DataRow(2.0, 1)]
	[DataRow(double.NaN, 2)]
	[DataRow(double.PositiveInfinity, 2)]
	public void Test_01_ColumnsFor(double TextScale, int Expected)
	{
		Assert.AreEqual(Expected, HomeShortcutLayout.ColumnsFor(TextScale));
	}
}
