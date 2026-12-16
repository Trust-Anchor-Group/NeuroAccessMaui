using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UnitTests.Popups;

/// <summary>Checks how a bottom sheet meets the bottom of the screen, on pages with and without a bottom safe area and
/// while the keyboard is open, and the height a sheet that keeps its opening height holds on to.</summary>
[TestClass, TestCategory("Unit")]
public sealed class BottomSheetSizingTests
{
	private const double navigationBar = 48;
	private const double keyboard = 300;
	private const double sheetVerticalPadding = 12 + BottomSheetSizing.SpaceBelowContent + navigationBar;

	/// <summary>Keeps the height a sheet opened with while it fits in the height limit.</summary>
	[TestMethod]
	public void Test_01_KeptHeight_WithinLimit_IsOpenedHeight()
	{
		Assert.AreEqual(400.0, BottomSheetSizing.KeptScrollHeight(400, 800, BottomSheetSizing.MaxHeightFraction, sheetVerticalPadding), 1e-9);
	}

	/// <summary>On a page whose safe area holds the system bar, the sheet reaches past it to the screen's edge, and its
	/// content stays where it was.</summary>
	[TestMethod]
	public void Test_02_PageWithBottomSafeArea_ReachesScreenEdge()
	{
		(double BottomMargin, double BottomPadding) Edge = BottomSheetSizing.BottomEdge(PopupPlacement.Bottom, navigationBar, navigationBar);

		Assert.AreEqual(-navigationBar, Edge.BottomMargin, 1e-9);
		Assert.AreEqual(navigationBar + BottomSheetSizing.SpaceBelowContent, Edge.BottomPadding, 1e-9);
		Assert.AreEqual(navigationBar + BottomSheetSizing.SpaceBelowContent, ContentBottom(navigationBar, Edge), 1e-9);
	}

	/// <summary>On a page that leaves its bottom edge to itself, as the main page does, the sheet is already at the screen's
	/// edge, and its content clears the system bar.</summary>
	[TestMethod]
	public void Test_03_PageLeavingBottomEdge_ContentClearsSystemBar()
	{
		(double BottomMargin, double BottomPadding) Edge = BottomSheetSizing.BottomEdge(PopupPlacement.Bottom, 0, navigationBar);

		Assert.AreEqual(0.0, Edge.BottomMargin, 1e-9);
		Assert.AreEqual(navigationBar + BottomSheetSizing.SpaceBelowContent, ContentBottom(0, Edge), 1e-9);
	}

	/// <summary>While the keyboard is open on a page whose safe area holds the system bar, the content ends the room below
	/// content above the keyboard's top edge. The part the sheet reaches past lies behind the keyboard.</summary>
	[TestMethod]
	public void Test_04_KeyboardOpen_ContentAboveKeyboardTop()
	{
		double LayerBottomPadding = navigationBar + KeyboardOverlap.AboveSafeArea(keyboard, false, navigationBar, navigationBar);
		double KeyboardTop = keyboard + navigationBar;

		(double BottomMargin, double BottomPadding) Edge = BottomSheetSizing.BottomEdge(PopupPlacement.Bottom, LayerBottomPadding, navigationBar);

		Assert.AreEqual(KeyboardTop + BottomSheetSizing.SpaceBelowContent, ContentBottom(LayerBottomPadding, Edge), 1e-9);
	}

	/// <summary>While the keyboard is open on a page that leaves its bottom edge to itself, the content also ends above the
	/// keyboard's top edge, with the system bar under the keyboard counted.</summary>
	[TestMethod]
	public void Test_05_KeyboardOpenOnPageLeavingBottomEdge_ContentAboveKeyboardTop()
	{
		double LayerBottomPadding = KeyboardOverlap.AboveSafeArea(keyboard, false, navigationBar, 0);
		double KeyboardTop = keyboard + navigationBar;

		(double BottomMargin, double BottomPadding) Edge = BottomSheetSizing.BottomEdge(PopupPlacement.Bottom, LayerBottomPadding, navigationBar);

		Assert.AreEqual(KeyboardTop + BottomSheetSizing.SpaceBelowContent, ContentBottom(LayerBottomPadding, Edge), 1e-9);
	}

	/// <summary>On every page and platform, with a 3-button bar, a gesture bar, no bar or a home indicator, the content ends
	/// the room below content above the keyboard's top edge.</summary>
	[TestMethod]
	public void Test_06_KeyboardOpen_AnyPageAndBar_ContentAboveKeyboardTop()
	{
		foreach ((bool HeightIncludesBottomBar, double BottomBar) in new[] { (false, 48.0), (false, 24.0), (false, 0.0), (true, 34.0) })
		{
			foreach (double PageBottomSafeArea in new[] { BottomBar, 0.0 })
			{
				double KeyboardTop = HeightIncludesBottomBar ? keyboard : keyboard + BottomBar;
				double LayerBottomPadding = PageBottomSafeArea
					+ KeyboardOverlap.AboveSafeArea(keyboard, HeightIncludesBottomBar, BottomBar, PageBottomSafeArea);

				(double BottomMargin, double BottomPadding) Edge = BottomSheetSizing.BottomEdge(PopupPlacement.Bottom, LayerBottomPadding, BottomBar);

				Assert.AreEqual(KeyboardTop + BottomSheetSizing.SpaceBelowContent, ContentBottom(LayerBottomPadding, Edge), 1e-9);
			}
		}
	}

	/// <summary>Never reaches further than the layer's padding, such as on a page with a smaller custom padding.</summary>
	[TestMethod]
	public void Test_07_SmallLayerPadding_ReachesOnlyThatFar()
	{
		Assert.AreEqual(-20.0, BottomSheetSizing.BottomEdge(PopupPlacement.Bottom, 20, navigationBar).BottomMargin, 1e-9);
	}

	/// <summary>Without a system bar at the bottom, such as in landscape with the bar at the side, the sheet keeps only the
	/// room below its content.</summary>
	[TestMethod]
	public void Test_08_NoBottomBar_OnlySpaceBelowContent()
	{
		(double BottomMargin, double BottomPadding) Edge = BottomSheetSizing.BottomEdge(PopupPlacement.Bottom, 0, 0);

		Assert.AreEqual(0.0, Edge.BottomMargin, 1e-9);
		Assert.AreEqual(BottomSheetSizing.SpaceBelowContent, Edge.BottomPadding, 1e-9);
	}

	/// <summary>Treats every placement at the bottom alike, and lets a sheet placed anywhere else neither reach past the
	/// layer's padding nor pad for the system bar.</summary>
	[TestMethod]
	public void Test_09_Placement_OnlyBottomReachesEdge()
	{
		foreach (PopupPlacement Placement in Enum.GetValues<PopupPlacement>())
		{
			bool AtBottom = Placement is PopupPlacement.Bottom or PopupPlacement.BottomLeft or PopupPlacement.BottomRight;
			(double BottomMargin, double BottomPadding) Edge = BottomSheetSizing.BottomEdge(Placement, navigationBar, navigationBar);

			Assert.AreEqual(AtBottom ? -navigationBar : 0.0, Edge.BottomMargin, 1e-9, Placement.ToString());
			Assert.AreEqual(BottomSheetSizing.SpaceBelowContent + (AtBottom ? navigationBar : 0.0), Edge.BottomPadding, 1e-9,
				Placement.ToString());
		}
	}

	/// <summary>Treats lengths the platform could not give as none.</summary>
	[TestMethod]
	public void Test_10_UnusableLengths_TreatedAsNone()
	{
		Assert.AreEqual(0.0, BottomSheetSizing.BottomEdge(PopupPlacement.Bottom, double.NaN, navigationBar).BottomMargin, 1e-9);
		Assert.AreEqual(0.0, BottomSheetSizing.BottomEdge(PopupPlacement.Bottom, -10, navigationBar).BottomMargin, 1e-9);
		Assert.AreEqual(0.0, BottomSheetSizing.BottomEdge(PopupPlacement.Bottom, navigationBar, double.PositiveInfinity).BottomMargin, 1e-9);
		Assert.AreEqual(BottomSheetSizing.SpaceBelowContent, BottomSheetSizing.BottomEdge(PopupPlacement.Bottom, 0, double.NaN).BottomPadding, 1e-9);
		Assert.AreEqual(BottomSheetSizing.SpaceBelowContent, BottomSheetSizing.BottomEdge(PopupPlacement.Bottom, 0, -5).BottomPadding, 1e-9);
	}

	/// <summary>As the layer's padding grows with the opening keyboard, the sheet's bottom edge and its content only ever
	/// move up, so the sheet follows the keyboard without a jump.</summary>
	[TestMethod]
	public void Test_11_KeyboardOpening_SheetMovesSmoothly()
	{
		foreach (double PageBottomSafeArea in new[] { 0.0, navigationBar })
		{
			double PreviousEdge = double.NegativeInfinity;
			double PreviousContent = double.NegativeInfinity;
			double Opened = KeyboardOverlap.AboveSafeArea(keyboard, false, navigationBar, PageBottomSafeArea);

			for (double Step = 0; Step <= Opened; Step += 4)
			{
				double LayerBottomPadding = PageBottomSafeArea + Step;
				(double BottomMargin, double BottomPadding) Edge = BottomSheetSizing.BottomEdge(PopupPlacement.Bottom, LayerBottomPadding, navigationBar);
				double SheetEdge = LayerBottomPadding + Edge.BottomMargin;
				double Content = ContentBottom(LayerBottomPadding, Edge);

				Assert.IsGreaterThanOrEqualTo(0.0, SheetEdge);
				Assert.IsGreaterThanOrEqualTo(PreviousEdge, SheetEdge);
				Assert.IsGreaterThanOrEqualTo(PreviousContent, Content);

				PreviousEdge = SheetEdge;
				PreviousContent = Content;
			}
		}
	}

	/// <summary>Gives up only as much of the opening height as the height limit takes away, such as while the keyboard is
	/// open.</summary>
	[TestMethod]
	public void Test_12_KeptHeight_SmallerLimit_CappedByLimit()
	{
		double Room = (500 * BottomSheetSizing.MaxHeightFraction) - sheetVerticalPadding;

		Assert.AreEqual(Room, BottomSheetSizing.KeptScrollHeight(600, 500, BottomSheetSizing.MaxHeightFraction, sheetVerticalPadding), 1e-9);
	}

	/// <summary>Keeps no height before the sheet has opened, without a size, or when the padding leaves no room.</summary>
	[TestMethod]
	public void Test_13_KeptHeight_NothingToKeep_Zero()
	{
		Assert.AreEqual(0.0, BottomSheetSizing.KeptScrollHeight(0, 800, BottomSheetSizing.MaxHeightFraction, sheetVerticalPadding), 1e-9);
		Assert.AreEqual(0.0, BottomSheetSizing.KeptScrollHeight(400, 0, BottomSheetSizing.MaxHeightFraction, sheetVerticalPadding), 1e-9);
		Assert.AreEqual(0.0, BottomSheetSizing.KeptScrollHeight(double.NaN, 800, BottomSheetSizing.MaxHeightFraction, sheetVerticalPadding), 1e-9);
		Assert.AreEqual(0.0, BottomSheetSizing.KeptScrollHeight(400, 100, BottomSheetSizing.MaxHeightFraction, 200), 1e-9);
	}

	/// <summary>Gets how high above the screen's bottom edge the sheet's content ends.</summary>
	/// <param name="LayerBottomPadding">The popup layer's bottom padding.</param>
	/// <param name="Edge">The sheet's bottom margin and its padding below its content.</param>
	/// <returns>The height.</returns>
	private static double ContentBottom(double LayerBottomPadding, (double BottomMargin, double BottomPadding) Edge)
	{
		return LayerBottomPadding + Edge.BottomMargin + Edge.BottomPadding;
	}
}
