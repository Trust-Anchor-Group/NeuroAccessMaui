using IdApp.Cv.ColorModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IdApp.Cv.Test
{
	/// <summary>Checks grayscale conversion and quantization in both pixel formats.</summary>
	[TestClass]
	public sealed class ColorModelTests
	{
		/// <summary>Green contributes more brightness than red or blue and survives binary quantization.</summary>
		[TestMethod]
		public void Test_01_PrimaryColors()
		{
			Matrix<uint> Colors = new(3, 1, [0xff0000ff, 0xff00ff00, 0xffff0000]);
			Matrix<float> Floats = Colors.GrayScale();
			Matrix<int> Integers = Colors.GrayScaleFixed();

			Assert.AreEqual(0.299f, Floats[0, 0], 1e-6f);
			Assert.AreEqual(0.587f, Floats[1, 0], 1e-6f);
			Assert.AreEqual(0.114f, Floats[2, 0], 1e-6f);
			CollectionAssert.AreEqual(new[] { 0f, 1f, 0f }, Floats.ReduceColors(2).Data);
			CollectionAssert.AreEqual(new[] { 0, 1 << 24, 0 }, Integers.ReduceColors(2).Data);
		}
	}
}
