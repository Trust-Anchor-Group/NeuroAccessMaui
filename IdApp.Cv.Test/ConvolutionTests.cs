using IdApp.Cv.Transformations.Convolutions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IdApp.Cv.Test
{
	/// <summary>Checks filter responses on small images with known pixel values.</summary>
	[TestClass]
	public sealed class ConvolutionTests
	{
		/// <summary>A box blur averages a single impulse over each complete window.</summary>
		/// <param name="Size">Side length of the square kernel.</param>
		[TestMethod]
		[DataRow(3)]
		[DataRow(5)]
		[DataRow(7)]
		public void Test_01_Blur_SingleImpulse(int Size)
		{
			Matrix<float> Image = new(9, 9);
			Image[4, 4] = 1;
			Matrix<float> Blurred = (Matrix<float>)Image.Blur(Size);
			Matrix<float> Gaussian = Image.GaussianBlur(Size);
			int Centre = Blurred.Width / 2;

			Assert.AreEqual((10 - Size, 10 - Size), (Blurred.Width, Blurred.Height));
			Assert.AreEqual(1f / (Size * Size), Blurred[Centre, Centre], 1e-6f);
			Assert.IsTrue(Gaussian[Centre, Centre] > Blurred[Centre, Centre]);
			Assert.AreEqual(Gaussian[Centre - 1, Centre], Gaussian[Centre + 1, Centre], 1e-6f);
		}

		/// <summary>Sharpening preserves a uniform field and edge filters find no changes in it.</summary>
		[TestMethod]
		public void Test_02_ConstantImage_NoEdges()
		{
			Matrix<int> Image = new(9, 9);
			Array.Fill(Image.Data, 1 << 22);

			Assert.IsTrue(Image.Sharpen().Data.All(Value => Value == 1 << 22));
			Assert.IsTrue(Image.DetectEdgesSobelHorizontal().Data.All(Value => Value == 0));
			Assert.IsTrue(Image.DetectEdgesSharrVertical().Data.All(Value => Value == 0));
			Assert.IsTrue(Image.DetectEdgesLaplacian().Data.All(Value => Value == 0));
		}
	}
}
