using NeuroAccessMaui.UI.Controls.Tabs;

namespace NeuroAccessMaui.UnitTests.Navigation;

/// <summary>Checks that tab labels grow with the phone's text size only up to 1.2 times.</summary>
[TestClass, TestCategory("Unit")]
public sealed class TabTextScaleLimitTests
{
	/// <summary>Keeps the size at the phone's normal text size.</summary>
	[TestMethod]
	public void Test_01_NormalText_Unchanged()
	{
		Assert.AreEqual(13.0, TabTextScaleLimit.Apply(13, 1.0), 1e-9);
	}

	/// <summary>Follows a text size below the limit.</summary>
	[TestMethod]
	public void Test_02_BelowLimit_Follows()
	{
		Assert.AreEqual(14.3, TabTextScaleLimit.Apply(13, 1.1), 1e-9);
	}

	/// <summary>Stops at 1.2 times, for example at the phone's largest text size of 2.0.</summary>
	[TestMethod]
	public void Test_03_AboveLimit_Capped()
	{
		Assert.AreEqual(1.2, TabTextScaleLimit.MaxScale, 1e-9);
		Assert.AreEqual(15.6, TabTextScaleLimit.Apply(13, 1.3), 1e-9);
		Assert.AreEqual(15.6, TabTextScaleLimit.Apply(13, 2.0), 1e-9);
	}

	/// <summary>Follows a text size smaller than normal, as other text does.</summary>
	[TestMethod]
	public void Test_04_SmallText_Shrinks()
	{
		Assert.AreEqual(11.05, TabTextScaleLimit.Apply(13, 0.85), 1e-9);
	}

	/// <summary>Keeps the size when the phone reports no usable text size.</summary>
	[TestMethod]
	public void Test_05_UnknownScale_Unchanged()
	{
		Assert.AreEqual(13.0, TabTextScaleLimit.Apply(13, 0), 1e-9);
		Assert.AreEqual(13.0, TabTextScaleLimit.Apply(13, -1), 1e-9);
		Assert.AreEqual(13.0, TabTextScaleLimit.Apply(13, double.NaN), 1e-9);
		Assert.AreEqual(13.0, TabTextScaleLimit.Apply(13, double.PositiveInfinity), 1e-9);
	}
}
