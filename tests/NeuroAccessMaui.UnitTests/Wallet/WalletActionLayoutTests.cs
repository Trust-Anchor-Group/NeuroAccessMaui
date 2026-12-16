using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UnitTests.Wallet;

/// <summary>Checks how the action tiles of the wallet's balance card are placed, with and without Cash out.</summary>
[TestClass, TestCategory("Unit")]
public sealed class WalletActionLayoutTests
{
	/// <summary>Puts all the tiles that show in one row while their words fit.</summary>
	[TestMethod]
	public void Test_01_WordsFit_OneRow()
	{
		Assert.AreEqual(3, TileLayout.ColumnsFor(3, true));
		Assert.AreEqual(4, TileLayout.ColumnsFor(4, true));
		Assert.AreEqual(1, TileLayout.RowsFor(3, 3));
		Assert.AreEqual(1, TileLayout.RowsFor(4, 4));
	}

	/// <summary>Uses two columns when a word doesn't fit, never more columns than tiles, and always at least one.</summary>
	[TestMethod]
	public void Test_02_WordsDontFit_TwoColumns()
	{
		Assert.AreEqual(2, TileLayout.ColumnsFor(3, false));
		Assert.AreEqual(2, TileLayout.ColumnsFor(4, false));
		Assert.AreEqual(2, TileLayout.ColumnsFor(2, false));
		Assert.AreEqual(1, TileLayout.ColumnsFor(1, false));
		Assert.AreEqual(1, TileLayout.ColumnsFor(0, true));
	}

	/// <summary>Places three tiles, as when Cash out is off, in one row, one column each.</summary>
	[TestMethod]
	public void Test_03_ThreeTilesInOneRow_OneColumnEach()
	{
		Assert.AreEqual((0, 0, 1), TileLayout.CellOf(0, 3, 3));
		Assert.AreEqual((0, 1, 1), TileLayout.CellOf(1, 3, 3));
		Assert.AreEqual((0, 2, 1), TileLayout.CellOf(2, 3, 3));
	}

	/// <summary>Places three tiles in two columns without an empty cell: the last tile spans the second row.</summary>
	[TestMethod]
	public void Test_04_ThreeTilesInTwoColumns_LastSpansRow()
	{
		Assert.AreEqual(2, TileLayout.RowsFor(3, 2));
		Assert.AreEqual((0, 0, 1), TileLayout.CellOf(0, 3, 2));
		Assert.AreEqual((0, 1, 1), TileLayout.CellOf(1, 3, 2));
		Assert.AreEqual((1, 0, 2), TileLayout.CellOf(2, 3, 2));
	}

	/// <summary>Places four tiles, as when Cash out is on, in two rows of two.</summary>
	[TestMethod]
	public void Test_05_FourTilesInTwoColumns_TwoByTwo()
	{
		Assert.AreEqual(2, TileLayout.RowsFor(4, 2));
		Assert.AreEqual((0, 0, 1), TileLayout.CellOf(0, 4, 2));
		Assert.AreEqual((0, 1, 1), TileLayout.CellOf(1, 4, 2));
		Assert.AreEqual((1, 0, 1), TileLayout.CellOf(2, 4, 2));
		Assert.AreEqual((1, 1, 1), TileLayout.CellOf(3, 4, 2));
	}

	/// <summary>Counts no tiles as no rows, and fewer than one column as one.</summary>
	[TestMethod]
	public void Test_06_Edges()
	{
		Assert.AreEqual(0, TileLayout.RowsFor(0, 2));
		Assert.AreEqual(3, TileLayout.RowsFor(3, 0));
		Assert.AreEqual((1, 0, 1), TileLayout.CellOf(1, 3, 0));
	}

	/// <summary>Checks that a narrower row still fills its last cell when an action is hidden.</summary>
	[TestMethod]
	public void Test_07_VisibleActions_ReflowWithinColumnLimit()
	{
		int Limit = TileLayout.ActionLimit(TileLayout.LargeTextScale);
		int Columns = TileLayout.ColumnsFor(3, true, Limit);
		Assert.AreEqual(2, Columns);
		Assert.AreEqual((1, 0, 2), TileLayout.CellOf(2, 3, Columns));
		Assert.AreEqual(1, TileLayout.ColumnsFor(1, true, Limit));
		Assert.AreEqual((0, 0, 1), TileLayout.CellOf(0, 1, 1));
		Assert.AreEqual(3, TileLayout.ColumnsFor(3, true));
	}
}
