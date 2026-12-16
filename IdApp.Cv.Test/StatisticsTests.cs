using IdApp.Cv.Statistics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IdApp.Cv.Test
{
	/// <summary>Checks extrema on regions with a nonzero offset and a row stride.</summary>
	[TestClass]
	public sealed class StatisticsTests
	{
		/// <summary>Ignores extreme pixels outside the region in both number formats.</summary>
		[TestMethod]
		public void Test_01_Extrema_OnlyInsideRegion()
		{
			Matrix<int> Integers = new(3, 2, [-9, 3, 1, 9, -2, 4]);
			Matrix<float> Floats = new(3, 2, [-9, 3, 1, 9, -2, 4]);
			Matrix<int> FixedRegion = Integers.Region(1, 0, 2, 2);
			Matrix<float> FloatRegion = Floats.Region(1, 0, 2, 2);

			FixedRegion.Range(out int Min, out int Max);
			FloatRegion.Range(out float Low, out float High);

			Assert.AreEqual((-2, 4), (Min, Max));
			Assert.AreEqual((-2f, 4f), (Low, High));
			Assert.AreEqual((Min, Max), (FixedRegion.Min(), FixedRegion.Max()));
			Assert.AreEqual((Low, High), (FloatRegion.Min(), FloatRegion.Max()));
		}
	}
}
