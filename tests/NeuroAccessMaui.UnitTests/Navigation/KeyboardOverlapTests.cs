using NeuroAccessMaui.Services.UI;

namespace NeuroAccessMaui.UnitTests.Navigation;

/// <summary>Checks the room the shell adds below pages, popups and toasts while the keyboard is open, on Android and iOS,
/// on pages with and without a bottom safe area.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KeyboardOverlapTests
{
	private const double threeButtonBar = 48;
	private const double gestureBar = 24;
	private const double homeIndicator = 34;

	/// <summary>Adds nothing while the keyboard is closed, also on a page that leaves its bottom edge to itself.</summary>
	[TestMethod]
	public void Test_01_KeyboardClosed_NoRoom()
	{
		Assert.AreEqual(0.0, KeyboardOverlap.AboveSafeArea(0, false, threeButtonBar, 0), 1e-9);
		Assert.AreEqual(0.0, KeyboardOverlap.AboveSafeArea(0, false, threeButtonBar, threeButtonBar), 1e-9);
		Assert.AreEqual(0.0, KeyboardOverlap.AboveSafeArea(0, true, homeIndicator, 0), 1e-9);
	}

	/// <summary>On Android, a page whose safe area holds the system bar gets the reported height, as before, with a 3-button
	/// bar and with a gesture bar.</summary>
	[TestMethod]
	public void Test_02_Android_FullSafeAreaPage_ReportedHeight()
	{
		foreach (double Bar in new[] { threeButtonBar, gestureBar, 0.0 })
		{
			for (double Keyboard = 1; Keyboard <= 400; Keyboard += 33)
				Assert.AreEqual(Keyboard, KeyboardOverlap.AboveSafeArea(Keyboard, false, Bar, Bar), 1e-9);
		}
	}

	/// <summary>On Android, a page that leaves its bottom edge to itself gets the whole distance to the keyboard's top edge:
	/// the reported height and the system bar under the keyboard.</summary>
	[TestMethod]
	public void Test_03_Android_PageLeavingBottomEdge_ReachesKeyboardTop()
	{
		Assert.AreEqual(348.0, KeyboardOverlap.AboveSafeArea(300, false, threeButtonBar, 0), 1e-9);
		Assert.AreEqual(324.0, KeyboardOverlap.AboveSafeArea(300, false, gestureBar, 0), 1e-9);
	}

	/// <summary>On Android with no bar at the bottom, such as gesture navigation without its bar, nothing changes on any
	/// page.</summary>
	[TestMethod]
	public void Test_04_Android_NoBottomBar_ReportedHeight()
	{
		Assert.AreEqual(300.0, KeyboardOverlap.AboveSafeArea(300, false, 0, 0), 1e-9);
	}

	/// <summary>On iOS the reported height already reaches the bottom of the screen, so the page's safe area is taken off,
	/// as before, and the bar's height is not added.</summary>
	[TestMethod]
	public void Test_05_iOS_SafeAreaTakenOff()
	{
		Assert.AreEqual(302.0, KeyboardOverlap.AboveSafeArea(336, true, homeIndicator, homeIndicator), 1e-9);
		Assert.AreEqual(336.0, KeyboardOverlap.AboveSafeArea(336, true, homeIndicator, 0), 1e-9);
		Assert.AreEqual(302.0, KeyboardOverlap.AboveSafeArea(336, true, 999, homeIndicator), 1e-9);
	}

	/// <summary>Adds nothing when the page's safe area already reaches past the keyboard's top edge.</summary>
	[TestMethod]
	public void Test_06_SafeAreaAboveKeyboardTop_NoRoom()
	{
		Assert.AreEqual(0.0, KeyboardOverlap.AboveSafeArea(10, true, homeIndicator, homeIndicator), 1e-9);
		Assert.AreEqual(0.0, KeyboardOverlap.AboveSafeArea(10, false, 0, 40), 1e-9);
	}

	/// <summary>Treats lengths the platform could not give as none.</summary>
	[TestMethod]
	public void Test_07_UnusableLengths_TreatedAsNone()
	{
		Assert.AreEqual(0.0, KeyboardOverlap.AboveSafeArea(double.NaN, false, threeButtonBar, 0), 1e-9);
		Assert.AreEqual(0.0, KeyboardOverlap.AboveSafeArea(-20, false, threeButtonBar, 0), 1e-9);
		Assert.AreEqual(300.0, KeyboardOverlap.AboveSafeArea(300, false, -5, 0), 1e-9);
		Assert.AreEqual(348.0, KeyboardOverlap.AboveSafeArea(300, false, threeButtonBar, double.NaN), 1e-9);
	}
}
