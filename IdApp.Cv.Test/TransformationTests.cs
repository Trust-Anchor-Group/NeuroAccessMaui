using IdApp.Cv.Transformations;
using IdApp.Cv.Transformations.Thresholds;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IdApp.Cv.Test
{
	/// <summary>Checks intensity transforms in floating-point and fixed-point images.</summary>
	[TestClass]
	public sealed class TransformationTests
	{
		private const int white = 1 << 24;

		/// <summary>Contrast maps the input range to black and white and preserves the midpoint.</summary>
		[TestMethod]
		public void Test_01_Contrast_ExpandsRange()
		{
			Matrix<float> Floats = new(3, 1, [0.25f, 0.5f, 0.75f]);
			Matrix<int> Integers = new(3, 1, [white / 4, white / 2, 3 * white / 4]);
			Floats.Contrast();
			Integers.Contrast();

			CollectionAssert.AreEqual(new[] { 0f, 0.5f, 1f }, Floats.Data);
			CollectionAssert.AreEqual(new[] { 0, white / 2, white }, Integers.Data);
		}

		/// <summary>The threshold includes its lower bound and excludes values above the upper bound.</summary>
		[TestMethod]
		public void Test_02_Threshold_InclusiveRange()
		{
			Matrix<float> Floats = new(4, 1, [0, 0.5f, 0.75f, 1]);
			Matrix<int> Integers = new(4, 1, [0, white / 2, 3 * white / 4, white]);
			Floats.Threshold(0.5f, 0.75f);
			Integers.Threshold(white / 2, 3 * white / 4);

			CollectionAssert.AreEqual(new[] { 0f, 1f, 1f, 0f }, Floats.Data);
			CollectionAssert.AreEqual(new[] { 0, white, white, 0 }, Integers.Data);
		}
	}
}
