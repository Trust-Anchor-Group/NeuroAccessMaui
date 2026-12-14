using IdApp.Cv.ColorModels;
using IdApp.Cv.Utilities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IdApp.Cv.Test
{
	/// <summary>Checks document samples through the production MRZ extractor.</summary>
	[TestClass]
	public sealed class MrzTests
	{
		/// <summary>Finds a nonempty machine-readable zone in each document.</summary>
		/// <param name="FileName">Document in the test data directory.</param>
		[TestMethod]
		[DataRow("100_visa-usa.jpg")]
		[DataRow("0_id-esp.png")]
		[DataRow("0_pass-lva.jpg")]
		[DataRow("24_pass-egy.jpg")]
		[DataRow("25_pass-uto.jpg")]
		[DataRow("27_pass-gbr.jpg")]
		[DataRow("33_id-usa.jpg")]
		[DataRow("43_pass-fra.jpg")]
		[DataRow("43_pass-twn.jpg")]
		[DataRow("53_id-d.jpg")]
		[DataRow("62_pass-aus.png")]
		[DataRow("62_pass-pol.png")]
		[DataRow("77_card-cmw.png")]
		[DataRow("79_pass-can.jpg")]
		[DataRow("79_pass-hun.png")]
		[DataRow("98_pass-nld.jpg")]
		[DataRow("100_id-che.jpg")]
		[DataRow("100_id-mac.jpg")]
		[DataRow("100_id-rou.jpg")]
		[DataRow("100_id-si.jpg")]
		[DataRow("100_id-usa.jpg")]
		[DataRow("100_pass2-uto.jpg")]
		[DataRow("100_pass-bdr.jpg")]
		[DataRow("100_pass-chn.jpg")]
		[DataRow("100_pass-cze.jpg")]
		[DataRow("100_pass-cze2.jpg")]
		[DataRow("100_pass-fin.png")]
		[DataRow("100_pass-hrv.jpg")]
		[DataRow("100_pass-isl.png")]
		[DataRow("100_pass-ltu.jpg")]
		[DataRow("100_pass-lux.jpg")]
		[DataRow("100_pass-polx.jpg")]
		[DataRow("100_pass-uto.jpg")]
		[DataRow("100_visa-polx.jpg")]
		[DataRow("mrz_original.jpg")]
		public void Test_01_ExtractMrzRegion(string FileName)
		{
			IMatrix Image = Bitmaps.FromBitmapFile(Path.Combine("TestData", FileName), 600, 600);
			Matrix<float> Gray = (Matrix<float>)Image.GrayScale();
			Matrix<float>? Region = Gray.ExtractMrzRegion();

			Assert.IsNotNull(Region);
			Assert.IsTrue(Region.Width > 0 && Region.Height > 0);
		}

		/// <summary>Checks the fixed-point extraction path on the reference document.</summary>
		[TestMethod]
		public void Test_02_ExtractMrzRegion_FixedPoint()
		{
			IMatrix Image = Bitmaps.FromBitmapFile(Path.Combine("TestData", "mrz_original.jpg"), 600, 600);
			Matrix<int> Gray = (Matrix<int>)Image.GrayScaleFixed();

			Assert.IsNotNull(Gray.ExtractMrzRegion());
		}
	}
}
