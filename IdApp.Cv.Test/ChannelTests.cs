using IdApp.Cv.Channels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IdApp.Cv.Test
{
	/// <summary>Checks channel order and premultiplied alpha in decoded PNG files.</summary>
	[TestClass]
	public sealed class ChannelTests
	{
		/// <summary>Reads all four channels of each solid-colour fixture.</summary>
		/// <param name="Name">Name of the PNG fixture.</param>
		/// <param name="Pixel">Expected packed pixel value.</param>
		[TestMethod]
		[DataRow("Red", 0xff0000ffu)]
		[DataRow("Green", 0xff00ff00u)]
		[DataRow("Blue", 0xffff0000u)]
		[DataRow("Semitransparent", 0x80008000u)]
		public void Test_01_DecodeChannels(string Name, uint Pixel)
		{
			IMatrix Image = Bitmaps.FromBitmapFile(Path.Combine("TestData", Name + ".png"), 600, 600);
			Assert.IsInstanceOfType<Matrix<uint>>(Image);
			Matrix<uint> Rgba = (Matrix<uint>)Image;

			Assert.AreEqual((100, 100), (Rgba.Width, Rgba.Height));
			Assert.IsTrue(Rgba.Data.All(Value => Value == Pixel));
			Assert.IsTrue(Rgba.RedChannel().Data.All(Value => Value == (byte)Pixel));
			Assert.IsTrue(Rgba.GreenChannel().Data.All(Value => Value == (byte)(Pixel >> 8)));
			Assert.IsTrue(Rgba.BlueChannel().Data.All(Value => Value == (byte)(Pixel >> 16)));
			Assert.IsTrue(Rgba.AlphaChannel().Data.All(Value => Value == (byte)(Pixel >> 24)));
		}
	}
}
