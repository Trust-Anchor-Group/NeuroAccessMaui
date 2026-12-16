using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UnitTests.Kit;

/// <summary>Checks wave timing, shape selection, scaling and reduced motion.</summary>
[TestClass, TestCategory("Unit")]
public sealed class LogoWaveTests
{
	private const double tolerance = 1e-6;

	/// <summary>The wave starts at the top and visits every logo shape once.</summary>
	[TestMethod]
	public void Test_01_EveryShapeOnce()
	{
		Assert.AreEqual(0, LogoWave.ShapeAt(0));
		CollectionAssert.AreEquivalent(Enumerable.Range(0, LogoShapes.Count).ToArray(),
			Enumerable.Range(0, LogoWave.Count).Select(LogoWave.ShapeAt).ToArray());
		Assert.AreEqual("LogoGreen", LogoShapes.ColorKey(0));
		StringAssert.StartsWith(LogoShapes.Data(0), "M250 ");
		StringAssert.StartsWith(LogoShapes.Data(0, 120), "M60 4.8C60 2.149 62.1526 -0.02 ");
	}

	/// <summary>Starts each shape 0.12 seconds after the one before it, so a shape lights while the next still waits.</summary>
	[TestMethod]
	public void Test_03_Stagger_EachShapeStartsLater()
	{
		for (int Position = 0; Position < LogoWave.Count; Position++)
		{
			double Delay = LogoWave.DelayMilliseconds(Position);

			Assert.AreEqual(Position * 120.0, Delay, tolerance);
			Assert.AreEqual(0.0, LogoWave.LevelAt(Position, Delay, false), tolerance);
			Assert.IsTrue(LogoWave.LevelAt(Position, Delay + 60, false) > 0, "Shape at place " + Position + " has not started.");

			if (Position + 1 < LogoWave.Count)
				Assert.AreEqual(0.0, LogoWave.LevelAt(Position + 1, Delay + 60, false), tolerance);
		}
	}

	/// <summary>Takes the first shape up to full colour at the middle of its 1.2 second cycle and back down by its end.</summary>
	[TestMethod]
	public void Test_05_FirstShape_ValuesThroughOneCycle()
	{
		AssertState(0, 0, 0.35, 0.92);
		AssertState(0, 150, 0.433955, 0.930333);
		AssertState(0, 300, 0.675, 0.96);
		AssertState(0, 600, 1, 1);
		AssertState(0, 900, 0.675, 0.96);
		AssertState(0, 1200, 0.35, 0.92);
	}

	/// <summary>Repeats the cycle for as long as the wave runs.</summary>
	[TestMethod]
	public void Test_07_Cycle_Repeats()
	{
		AssertState(0, 600 + 1200 * 50, 1, 1);
		AssertState(0, 300 + 1200 * 3, 0.675, 0.96);
		AssertState(2, 240 + 1200 * 7, 0.35, 0.92);
	}

	/// <summary>Shows the still logo in full colour and at full size, whatever the time, when motion is reduced.</summary>
	[TestMethod]
	public void Test_09_ReducedMotion_StillLogo()
	{
		double[] Times = [0, 600, 12345.6];

		for (int Position = 0; Position < LogoWave.Count; Position++)
		{
			foreach (double Time in Times)
			{
				(double Opacity, double Scale) State = LogoWave.StateAt(Position, Time, true);

				Assert.AreEqual(1.0, LogoWave.LevelAt(Position, Time, true), tolerance);
				Assert.AreEqual(1.0, State.Opacity, tolerance);
				Assert.AreEqual(1.0, State.Scale, tolerance);
			}
		}
	}

	/// <summary>Refuses places, shapes and sizes that don't exist.</summary>
	[TestMethod]
	public void Test_10_OutOfRange_Throws()
	{
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => LogoWave.ShapeAt(-1));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => LogoWave.ShapeAt(LogoWave.Count));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => LogoWave.LevelAt(LogoWave.Count, 0, false));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => LogoShapes.Data(LogoShapes.Count));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => LogoShapes.ColorKey(-1));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => LogoShapes.Data(0, 0));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => LogoShapes.Data(0, double.NaN));
	}

	private static void AssertState(int Position, double Time, double Opacity, double Scale)
	{
		(double ActualOpacity, double ActualScale) = LogoWave.StateAt(Position, Time, false);
		Assert.AreEqual(Opacity, ActualOpacity, 1e-5, $"Opacity at {Position}, {Time} ms");
		Assert.AreEqual(Scale, ActualScale, 1e-5, $"Scale at {Position}, {Time} ms");
	}
}
