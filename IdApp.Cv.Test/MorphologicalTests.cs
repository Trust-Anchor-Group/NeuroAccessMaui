using IdApp.Cv.ColorModels;
using IdApp.Cv.Transformations.Morphological;
using IdApp.Cv.Transformations.Thresholds;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IdApp.Cv.Test
{
	/// <summary>Checks the treatment of bright and dark features in both pixel formats.</summary>
	[TestClass]
	public sealed class MorphologicalTests
	{
		private const int white = 1 << 24;

		/// <summary>Opening removes an isolated bright pixel and closing fills an isolated dark hole.</summary>
		/// <param name="Size">Width and height of the neighbourhood.</param>
		[TestMethod]
		[DataRow(3)]
		[DataRow(7)]
		public void Test_01_IsolatedPixels(int Size)
		{
			Matrix<float> Spot = new(17, 17);
			Matrix<int> Hole = new(17, 17);
			Array.Fill(Hole.Data, white);
			Spot[8, 8] = 1;
			Hole[8, 8] = 0;

			Assert.AreEqual(0f, Spot.Erode(Size)[8, 8]);
			Assert.AreEqual(1f, Spot.Dilate(Size)[7, 8]);
			Assert.AreEqual(0f, Spot.Open(Size)[8, 8]);
			Assert.AreEqual(1f, Spot.WhiteHat(Size)[8, 8]);
			Assert.AreEqual(1f, Spot.MorphologicalGradient(Size)[7, 8]);

			Assert.AreEqual(0, Hole.Erode(Size)[7, 8]);
			Assert.AreEqual(white, Hole.Dilate(Size)[8, 8]);
			Assert.AreEqual(white, Hole.Close(Size)[8, 8]);
			Assert.AreEqual(white, Hole.BlackHat(Size)[8, 8]);
			Assert.AreEqual(white, Hole.MorphologicalGradient(Size)[7, 8]);
		}

		/// <summary>Highlighting a thresholded passport keeps the full image extent.</summary>
		/// <param name="Size">Feature kernel width.</param>
		/// <param name="FixedPoint">Whether to use fixed-point pixels.</param>
		[TestMethod]
		[DataRow(3, false)]
		[DataRow(5, false)]
		[DataRow(7, false)]
		[DataRow(3, true)]
		[DataRow(5, true)]
		[DataRow(7, true)]
		public void Test_02_HighlightFeatures(int Size, bool FixedPoint)
		{
			IMatrix Image = Bitmaps.FromBitmapFile(Path.Combine("TestData", "100_pass-lux.jpg"), 600, 600);
			IMatrix Result;
			if (FixedPoint)
			{
				Matrix<int> Gray = (Matrix<int>)Image.GrayScaleFixed();
				Gray.AdaptiveThreshold(white / 5, 21);
				Result = Size switch
				{
					3 => Gray.HighlightFeatures_3x3(-white / 10),
					5 => Gray.HighlightFeatures_5x5(-white / 10),
					7 => Gray.HighlightFeatures_7x7(-white / 10),
					_ => throw new ArgumentOutOfRangeException(nameof(Size))
				};
			}
			else
			{
				Matrix<float> Gray = (Matrix<float>)Image.GrayScale();
				Gray.AdaptiveThreshold(0.2f, 21);
				Result = Size switch
				{
					3 => Gray.HighlightFeatures_3x3(-0.1f),
					5 => Gray.HighlightFeatures_5x5(-0.1f),
					7 => Gray.HighlightFeatures_7x7(-0.1f),
					_ => throw new ArgumentOutOfRangeException(nameof(Size))
				};
			}

			Assert.AreEqual((Image.Width, Image.Height), (Result.Width, Result.Height));
		}
	}
}
