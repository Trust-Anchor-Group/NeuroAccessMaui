using IdApp.Cv.Transformations.Linear;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IdApp.Cv.Test
{
	/// <summary>Checks transformed pixel positions without writing preview images.</summary>
	[TestClass]
	public sealed class LinearTransformationTests
	{
		/// <summary>Quarter turns swap the dimensions and preserve the order of pixels along each edge.</summary>
		[TestMethod]
		public void Test_01_RotateRectangle()
		{
			Matrix<int> Image = new(3, 2, [1, 2, 3, 4, 5, 6]);
			Matrix<int> Right = Image.Rotate90();

			Assert.AreEqual((2, 3), (Right.Width, Right.Height));
			CollectionAssert.AreEqual(new[] { 4, 1, 5, 2, 6, 3 }, Right.Data);
			CollectionAssert.AreEqual(new[] { 6, 5, 4, 3, 2, 1 }, Image.Rotate180().Data);
			CollectionAssert.AreEqual(new[] { 3, 6, 2, 5, 1, 4 }, Image.Rotate270().Data);
		}

		/// <summary>Doubling the image interpolates between the four original pixels.</summary>
		[TestMethod]
		public void Test_02_Scale_Interpolates()
		{
			Matrix<float> Image = new(2, 2, [0, 1, 1, 0]);
			Matrix<float> Scale = new(3, 3, [2, 0, 0, 0, 2, 0, 0, 0, 1]);

			Matrix<float> Result = Image.LinearTransform(Scale, 4, 4);

			Assert.AreEqual(0.5f, Result[1, 1]);
			Assert.AreEqual(1f, Result[2, 0]);
			Assert.AreEqual(0f, Result[2, 2]);
		}
	}
}
