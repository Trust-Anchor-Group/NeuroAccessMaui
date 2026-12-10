using NeuroAccessMaui.Camera;

namespace NeuroAccessMaui.UnitTests.Scan;

/// <summary>Checks how far the scanner zooms in so a code held close stays in focus.</summary>
[TestClass, TestCategory("Unit")]
public sealed class CloseFocusRulesTests
{
	/// <summary>Leaves the zoom alone when the lens focuses closer than a small code needs.</summary>
	[TestMethod]
	public void Test_01_ExtraZoom_LensFocusesCloseEnough_None()
	{
		// A 68 degree lens with a 16:9 picture: a 50 mm code fills half the short side at about 132 mm.
		Assert.AreEqual(1, CloseFocusRules.ExtraZoom(68, 0.5625, 1, 100));
	}

	/// <summary>Zooms in by how much further away the lens can focus than where the code would fill the frame.</summary>
	[TestMethod]
	public void Test_02_ExtraZoom_LensFocusesFurther_ZoomsByTheRatio()
	{
		double Expected = 200 / (50 / (Math.Tan(34 * Math.PI / 180) * 0.5625));

		Assert.AreEqual(Expected, CloseFocusRules.ExtraZoom(68, 0.5625, 1, 200), 1e-9);
		Assert.AreEqual(1.518, CloseFocusRules.ExtraZoom(68, 0.5625, 1, 200), 0.001);
	}

	/// <summary>Never zooms in more than the most allowed, so the picture doesn't get too narrow.</summary>
	[TestMethod]
	public void Test_03_ExtraZoom_FarFocus_Capped()
	{
		Assert.AreEqual(CloseFocusRules.MaxExtraZoom, CloseFocusRules.ExtraZoom(68, 0.5625, 1, 400));
	}

	/// <summary>Counts the zoom the camera starts with, such as the normal lens on lenses used together.</summary>
	[TestMethod]
	public void Test_04_ExtraZoom_StartZoom_NarrowsThePicture()
	{
		// A 106 degree picture at zoom 2 is about as narrow as the normal lens, so the same code fills the frame at about
		// 134 mm.
		Assert.AreEqual(1, CloseFocusRules.ExtraZoom(106, 0.5625, 2, 20));
		Assert.AreEqual(1.493, CloseFocusRules.ExtraZoom(106, 0.5625, 2, 200), 0.001);
	}

	/// <summary>Leaves the zoom alone when the camera doesn't say how close it focuses, or says something that can't be.</summary>
	[TestMethod]
	public void Test_05_ExtraZoom_UnknownOrInvalid_None()
	{
		Assert.AreEqual(1, CloseFocusRules.ExtraZoom(68, 0.5625, 1, -1));
		Assert.AreEqual(1, CloseFocusRules.ExtraZoom(68, 0.5625, 1, 0));
		Assert.AreEqual(1, CloseFocusRules.ExtraZoom(0, 0.5625, 1, 200));
		Assert.AreEqual(1, CloseFocusRules.ExtraZoom(180, 0.5625, 1, 200));
		Assert.AreEqual(1, CloseFocusRules.ExtraZoom(68, 0, 1, 200));
		Assert.AreEqual(1, CloseFocusRules.ExtraZoom(68, 1.5, 1, 200));
		Assert.AreEqual(1, CloseFocusRules.ExtraZoom(68, 0.5625, 0.5, 200));
	}
}
