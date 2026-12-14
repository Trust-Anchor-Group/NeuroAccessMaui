using NeuroAccessMaui.UI.Controls.Tabs;

namespace NeuroAccessMaui.UnitTests.Navigation;

/// <summary>Checks that tab labels grow with the phone's text size only up to 1.2 times.</summary>
[TestClass, TestCategory("Unit")]
public sealed class TabTextScaleLimitTests
{
	/// <summary>Scales a 13-point tab label with the phone setting up to the accessibility cap.</summary>
	/// <param name="Scale">Scale reported by the phone.</param>
	/// <param name="Expected">Resulting label size in points.</param>
	[TestMethod]
	[DataRow(0.85, 11.05)]
	[DataRow(1.1, 14.3)]
	[DataRow(1.2, 15.6)]
	[DataRow(2.0, 15.6)]
	[DataRow(0.0, 13.0)]
	[DataRow(-1.0, 13.0)]
	[DataRow(double.NaN, 13.0)]
	[DataRow(double.PositiveInfinity, 13.0)]
	public void Test_01_Apply(double Scale, double Expected)
	{
		Assert.AreEqual(Expected, TabTextScaleLimit.Apply(13, Scale), 1e-9);
	}
}
