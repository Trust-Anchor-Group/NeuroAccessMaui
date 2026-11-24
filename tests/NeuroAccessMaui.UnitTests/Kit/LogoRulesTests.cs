using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UnitTests.Kit;

/// <summary>Checks which logo addresses are loaded, how logos of any shape are sized, and which plate they go on.</summary>
[TestClass, TestCategory("Unit")]
public sealed class LogoRulesTests
{
	/// <summary>Puts a white logo on a transparent background, such as Paiwise's, on the dark plate.</summary>
	[TestMethod]
	public void Test_01_WhiteOnTransparent_DarkPlate()
	{
		byte[] Pixels = Logo(190, 54, Rgba(0, 0, 0, 0), Rgba(255, 255, 255, 255));

		Assert.AreEqual(LogoPlate.Dark, LogoRules.PlateFor(Pixels, 190, 54, 190 * 4));
	}

	/// <summary>Puts a black logo on a transparent background on the light plate.</summary>
	[TestMethod]
	public void Test_02_BlackOnTransparent_LightPlate()
	{
		byte[] Pixels = Logo(120, 40, Rgba(0, 0, 0, 0), Rgba(24, 31, 37, 255));

		Assert.AreEqual(LogoPlate.Light, LogoRules.PlateFor(Pixels, 120, 40, 120 * 4));
	}

	/// <summary>Counts pixels by their opacity, so the colour of transparent pixels doesn't count.</summary>
	[TestMethod]
	public void Test_03_TransparentPixels_DoNotCount()
	{
		byte[] Pixels = Logo(100, 100, Rgba(255, 255, 255, 0), Rgba(0, 0, 0, 255));

		Assert.AreEqual(LogoPlate.Light, LogoRules.PlateFor(Pixels, 100, 100, 100 * 4));
	}

	/// <summary>Puts a strong red logo on the light plate and a yellow one on the dark plate.</summary>
	[TestMethod]
	public void Test_04_Colours_ByLuminance()
	{
		byte[] Red = Logo(80, 40, Rgba(0, 0, 0, 0), Rgba(0xd0, 0x34, 0x2c, 255));
		byte[] Yellow = Logo(80, 40, Rgba(0, 0, 0, 0), Rgba(0xff, 0xd7, 0x00, 255));

		Assert.AreEqual(LogoPlate.Light, LogoRules.PlateFor(Red, 80, 40, 80 * 4));
		Assert.AreEqual(LogoPlate.Dark, LogoRules.PlateFor(Yellow, 80, 40, 80 * 4));
	}

	/// <summary>Puts a logo with an opaque light background of its own on the light plate, though the logo is mostly light.</summary>
	[TestMethod]
	public void Test_05_OpaqueLightBackground_LightPlate()
	{
		byte[] Pixels = Logo(160, 48, Rgba(255, 255, 255, 255), Rgba(10, 10, 10, 255));

		Assert.AreEqual(LogoPlate.Light, LogoRules.PlateFor(Pixels, 160, 48, 160 * 4));
	}

	/// <summary>Puts a logo with an opaque dark background of its own on the dark plate.</summary>
	[TestMethod]
	public void Test_06_OpaqueDarkBackground_DarkPlate()
	{
		byte[] Pixels = Logo(160, 48, Rgba(20, 20, 30, 255), Rgba(255, 255, 255, 255));

		Assert.AreEqual(LogoPlate.Dark, LogoRules.PlateFor(Pixels, 160, 48, 160 * 4));
	}

	/// <summary>Gives the neutral plate to a logo that is all transparent.</summary>
	[TestMethod]
	public void Test_07_AllTransparent_Neutral()
	{
		byte[] Pixels = Logo(64, 64, Rgba(255, 255, 255, 0), Rgba(0, 0, 0, 0));

		Assert.AreEqual(LogoPlate.Neutral, LogoRules.PlateFor(Pixels, 64, 64, 64 * 4));
	}

	/// <summary>Gives the neutral plate when the size or the pixels don't describe an image.</summary>
	[TestMethod]
	public void Test_08_BadInput_Neutral()
	{
		byte[] Pixels = Logo(10, 10, Rgba(0, 0, 0, 0), Rgba(255, 255, 255, 255));

		Assert.AreEqual(LogoPlate.Neutral, LogoRules.PlateFor(Pixels, 0, 10, 40));
		Assert.AreEqual(LogoPlate.Neutral, LogoRules.PlateFor(Pixels, 10, -1, 40));
		Assert.AreEqual(LogoPlate.Neutral, LogoRules.PlateFor(Pixels, 10, 10, 36));
		Assert.AreEqual(LogoPlate.Neutral, LogoRules.PlateFor(Pixels, 10, 11, 40));
		Assert.AreEqual(LogoPlate.Neutral, LogoRules.PlateFor(ReadOnlySpan<byte>.Empty, 10, 10, 40));
	}

	/// <summary>Skips the padding at the end of each row, so opaque padding doesn't count as the logo's background.</summary>
	[TestMethod]
	public void Test_09_RowPadding_Skipped()
	{
		byte[] Pixels = Logo(40, 20, Rgba(0, 0, 0, 0), Rgba(255, 255, 255, 255));
		byte[] Padded = WithRowPadding(Pixels, 40, 20, 16, Rgba(0, 0, 0, 255));

		Assert.AreEqual(LogoPlate.Dark, LogoRules.PlateFor(Padded, 40, 20, 40 * 4 + 16));
	}

	/// <summary>Samples a large logo at a step and still finds its tone.</summary>
	[TestMethod]
	public void Test_10_LargeLogo_Sampled()
	{
		byte[] Pixels = Logo(1000, 500, Rgba(0, 0, 0, 0), Rgba(250, 250, 250, 255));

		Assert.AreEqual(LogoPlate.Dark, LogoRules.PlateFor(Pixels, 1000, 500, 1000 * 4));
	}

	/// <summary>Fits a banner to the box's height, keeping its shape.</summary>
	[TestMethod]
	public void Test_11_Fit_Banner_ByHeight()
	{
		(double Width, double Height) = LogoRules.Fit(190, 54, 324, 40);

		Assert.AreEqual(40, Height, 0.001);
		Assert.AreEqual(190 * 40 / 54.0, Width, 0.001);
	}

	/// <summary>Fits a square logo at the box's height, scaling a small one up.</summary>
	[TestMethod]
	public void Test_12_Fit_Square_AtHeight()
	{
		(double Width, double Height) = LogoRules.Fit(100, 100, 324, 40);
		Assert.AreEqual(40, Width, 0.001);
		Assert.AreEqual(40, Height, 0.001);

		(Width, Height) = LogoRules.Fit(16, 16, 324, 40);
		Assert.AreEqual(40, Width, 0.001);
		Assert.AreEqual(40, Height, 0.001);
	}

	/// <summary>Fits a very wide logo to the box's width, so it is never cropped.</summary>
	[TestMethod]
	public void Test_13_Fit_VeryWide_ByWidth()
	{
		(double Width, double Height) = LogoRules.Fit(1000, 50, 324, 40);

		Assert.AreEqual(324, Width, 0.001);
		Assert.AreEqual(16.2, Height, 0.001);
	}

	/// <summary>Fits by the height alone when the box's width is not known yet.</summary>
	[TestMethod]
	public void Test_14_Fit_UnknownWidth_ByHeight()
	{
		(double Width, double Height) = LogoRules.Fit(258, 51, double.PositiveInfinity, 40);

		Assert.AreEqual(40, Height, 0.001);
		Assert.AreEqual(258 * 40 / 51.0, Width, 0.001);
	}

	/// <summary>Gives no size when a size is missing, zero, negative or not a number.</summary>
	[TestMethod]
	public void Test_15_Fit_MissingSize_Zero()
	{
		Assert.AreEqual((0.0, 0.0), LogoRules.Fit(0, 54, 324, 40));
		Assert.AreEqual((0.0, 0.0), LogoRules.Fit(190, -1, 324, 40));
		Assert.AreEqual((0.0, 0.0), LogoRules.Fit(190, 54, 0, 40));
		Assert.AreEqual((0.0, 0.0), LogoRules.Fit(190, 54, 324, double.NaN));
		Assert.AreEqual((0.0, 0.0), LogoRules.Fit(double.NaN, 54, 324, 40));
	}

	/// <summary>Sizes a logo before it loads only when both its width and height are declared.</summary>
	[TestMethod]
	public void Test_16_HasSize_BothAboveZero()
	{
		Assert.IsTrue(LogoRules.HasSize(190, 54));
		Assert.IsFalse(LogoRules.HasSize(0, 54));
		Assert.IsFalse(LogoRules.HasSize(190, 0));
		Assert.IsFalse(LogoRules.HasSize(-5, 54));
	}

	/// <summary>Loads only absolute http and https addresses.</summary>
	[TestMethod]
	public void Test_17_IsWebAddress_HttpOnly()
	{
		Assert.IsTrue(LogoRules.IsWebAddress("https://example.org/paiwiseLogo_white.webp"));
		Assert.IsTrue(LogoRules.IsWebAddress("http://example.org/logo.png"));
		Assert.IsFalse(LogoRules.IsWebAddress(null));
		Assert.IsFalse(LogoRules.IsWebAddress(string.Empty));
		Assert.IsFalse(LogoRules.IsWebAddress("   "));
		Assert.IsFalse(LogoRules.IsWebAddress("logo.png"));
		Assert.IsFalse(LogoRules.IsWebAddress("file:///data/logo.png"));
		Assert.IsFalse(LogoRules.IsWebAddress("resource://NeuroAccessMaui.Logo.png"));
		Assert.IsFalse(LogoRules.IsWebAddress("ftp://example.org/logo.png"));
	}

	/// <summary>Gives black a relative luminance of 0 and white one of 1.</summary>
	[TestMethod]
	public void Test_18_RelativeLuminance_Ends()
	{
		Assert.AreEqual(0, LogoRules.RelativeLuminance(0, 0, 0), 0.0001);
		Assert.AreEqual(1, LogoRules.RelativeLuminance(255, 255, 255), 0.0001);
		Assert.IsTrue(LogoRules.RelativeLuminance(0xd0, 0x34, 0x2c) < LogoRules.LightLuminance);
		Assert.IsTrue(LogoRules.RelativeLuminance(0xff, 0xd7, 0x00) > LogoRules.LightLuminance);
	}

	/// <summary>Reads a transparent logo with a thin frame along its edges by its content, not as a logo with a background of its own.</summary>
	[TestMethod]
	public void Test_19_ThinFrame_ContentDecides()
	{
		byte[] Pixels = Logo(100, 100, Rgba(0, 0, 0, 0), Rgba(255, 255, 255, 255));
		WithFrame(Pixels, 100, 100, 2, Rgba(255, 255, 255, 255));

		Assert.AreEqual(LogoPlate.Dark, LogoRules.PlateFor(Pixels, 100, 100, 100 * 4));
	}

	/// <summary>Still reads a logo with an opaque background of its own and rounded corners by its background.</summary>
	[TestMethod]
	public void Test_20_OpaqueBackground_CornersCut_BackgroundDecides()
	{
		byte[] Pixels = Logo(100, 100, Rgba(255, 255, 255, 255), Rgba(20, 20, 20, 255));
		Rgba(0, 0, 0, 0).CopyTo(Pixels, 0);
		Rgba(0, 0, 0, 0).CopyTo(Pixels, 99 * 4);
		Rgba(0, 0, 0, 0).CopyTo(Pixels, 99 * 100 * 4);
		Rgba(0, 0, 0, 0).CopyTo(Pixels, (99 * 100 + 99) * 4);

		Assert.AreEqual(LogoPlate.Light, LogoRules.PlateFor(Pixels, 100, 100, 100 * 4));
	}

	/// <summary>Takes premultiplied colours back to their own values when asked to, so a faint white reads as white.</summary>
	[TestMethod]
	public void Test_21_Premultiplied_Unpremultiplied()
	{
		byte[] Pixels = Logo(40, 40, Rgba(0, 0, 0, 0), Rgba(60, 60, 60, 60));

		Assert.AreEqual(LogoPlate.Dark, LogoRules.PlateFor(Pixels, 40, 40, 40 * 4, true));
		Assert.AreEqual(LogoPlate.Light, LogoRules.PlateFor(Pixels, 40, 40, 40 * 4, false));
	}

	/// <summary>Tells PNG, JPEG, GIF and WebP images by their signatures.</summary>
	[TestMethod]
	public void Test_22_FormatOf_ImageSignatures()
	{
		Assert.AreEqual(LogoFormat.Png, LogoRules.FormatOf(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0 }));
		Assert.AreEqual(LogoFormat.Jpeg, LogoRules.FormatOf(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0 }));
		Assert.AreEqual(LogoFormat.Gif, LogoRules.FormatOf("GIF89a\u0001\u0000"u8));
		Assert.AreEqual(LogoFormat.Gif, LogoRules.FormatOf("GIF87a"u8));
		Assert.AreEqual(LogoFormat.WebP, LogoRules.FormatOf("RIFF\u0010\u0000\u0000\u0000WEBPVP8 "u8));
	}

	/// <summary>Tells an SVG document by its start and its svg element, with or without a byte order mark and white space.</summary>
	[TestMethod]
	public void Test_23_FormatOf_SvgText()
	{
		Assert.AreEqual(LogoFormat.Svg, LogoRules.FormatOf("<svg xmlns=\"http://www.w3.org/2000/svg\"/>"u8));
		Assert.AreEqual(LogoFormat.Svg, LogoRules.FormatOf("<SVG viewBox=\"0 0 10 10\"></SVG>"u8));
		Assert.AreEqual(LogoFormat.Svg, LogoRules.FormatOf("<!-- logo --><svg></svg>"u8));
		Assert.AreEqual(LogoFormat.Svg, LogoRules.FormatOf("<!DOCTYPE svg PUBLIC \"-//W3C//DTD SVG 1.1//EN\" \"x\"><svg/>"u8));

		byte[] WithMark = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(" \r\n\t<?xml version=\"1.0\"?>\n<svg/>"u8.ToArray()).ToArray();
		Assert.AreEqual(LogoFormat.Svg, LogoRules.FormatOf(WithMark));
	}

	/// <summary>Doesn't take web pages, other XML, other files or nothing for a logo, whatever the address or content type says.</summary>
	[TestMethod]
	public void Test_24_FormatOf_Unknown()
	{
		Assert.AreEqual(LogoFormat.Unknown, LogoRules.FormatOf("<!DOCTYPE html><html><body><svg></svg></body></html>"u8));
		Assert.AreEqual(LogoFormat.Unknown, LogoRules.FormatOf("<html><svg></svg></html>"u8));
		Assert.AreEqual(LogoFormat.Unknown, LogoRules.FormatOf("<?xml version=\"1.0\"?><rss></rss>"u8));
		Assert.AreEqual(LogoFormat.Unknown, LogoRules.FormatOf("RIFF\u0010\u0000\u0000\u0000WAVEfmt "u8));
		Assert.AreEqual(LogoFormat.Unknown, LogoRules.FormatOf("{\"logo\":true}"u8));
		Assert.AreEqual(LogoFormat.Unknown, LogoRules.FormatOf(ReadOnlySpan<byte>.Empty));
		Assert.AreEqual(LogoFormat.Unknown, LogoRules.FormatOf(new byte[] { 0x89, 0x50 }));
	}

	/// <summary>Only looks for the svg element in the first few kilobytes of a document.</summary>
	[TestMethod]
	public void Test_25_FormatOf_SvgElementTooLate_Unknown()
	{
		byte[] Late = "<?xml version=\"1.0\"?><!--"u8.ToArray()
			.Concat(Enumerable.Repeat((byte)'x', 8192))
			.Concat("--><svg/>"u8.ToArray())
			.ToArray();

		Assert.AreEqual(LogoFormat.Unknown, LogoRules.FormatOf(Late));
	}

	/// <summary>Puts a white mark and wordmark on a transparent background, like PayLane's on the board, on the dark plate.</summary>
	[TestMethod]
	public void Test_26_BoardPayLane_DarkPlate()
	{
		byte[] Pixels = Clear(190, 54);
		Paint(Pixels, 190, 8, 8, 38, 38, Rgba(255, 255, 255, 255));
		Paint(Pixels, 190, 58, 14, 124, 26, Rgba(255, 255, 255, 255));

		Assert.AreEqual(LogoPlate.Dark, LogoRules.PlateFor(Pixels, 190, 54, 190 * 4));
	}

	/// <summary>Puts a red and grey logo with a small white plus, like Nordbank Pay's on the board, on the light plate,
	/// though its average luminance is above the light threshold.</summary>
	[TestMethod]
	public void Test_27_BoardNordbank_LightPlate()
	{
		byte[] Pixels = Clear(200, 50);
		Paint(Pixels, 200, 0, 10, 120, 30, Rgba(0xd0, 0x34, 0x2c, 255));
		Paint(Pixels, 200, 130, 10, 66, 30, Rgba(0x44, 0x4a, 0x4f, 255));
		Paint(Pixels, 200, 20, 10, 14, 30, Rgba(255, 255, 255, 255));

		Assert.IsTrue(AverageLuminance(Pixels) > LogoRules.LightLuminance, "The average alone would pick the dark plate.");
		Assert.AreEqual(LogoPlate.Light, LogoRules.PlateFor(Pixels, 200, 50, 200 * 4));
	}

	/// <summary>Puts a blue tile with a white letter, like Swiftly's on the board, on the light plate, with square corners,
	/// where the tile is a background of its own, and with rounded ones.</summary>
	[TestMethod]
	public void Test_28_BoardSwiftly_LightPlate()
	{
		byte[] Square = Clear(40, 40);
		Paint(Square, 40, 0, 0, 40, 40, Rgba(0x24, 0x51, 0x9c, 255));
		Paint(Square, 40, 15, 10, 10, 20, Rgba(255, 255, 255, 255));

		byte[] Rounded = (byte[])Square.Clone();
		RoundCorners(Rounded, 40, 40, 10);

		Assert.AreEqual(LogoPlate.Light, LogoRules.PlateFor(Square, 40, 40, 40 * 4));
		Assert.AreEqual(LogoPlate.Light, LogoRules.PlateFor(Rounded, 40, 40, 40 * 4));
	}

	/// <summary>Decides a transparent logo by what most of it is: mostly dark with some white is light, mostly white
	/// with some dark is dark.</summary>
	[TestMethod]
	public void Test_29_Majority_Decides()
	{
		byte[] MostlyDark = Clear(100, 20);
		Paint(MostlyDark, 100, 10, 4, 48, 12, Rgba(0x18, 0x1f, 0x25, 255));
		Paint(MostlyDark, 100, 58, 4, 32, 12, Rgba(255, 255, 255, 255));

		byte[] MostlyLight = Clear(100, 20);
		Paint(MostlyLight, 100, 10, 4, 32, 12, Rgba(0x18, 0x1f, 0x25, 255));
		Paint(MostlyLight, 100, 42, 4, 48, 12, Rgba(255, 255, 255, 255));

		Assert.AreEqual(LogoPlate.Light, LogoRules.PlateFor(MostlyDark, 100, 20, 100 * 4));
		Assert.AreEqual(LogoPlate.Dark, LogoRules.PlateFor(MostlyLight, 100, 20, 100 * 4));
	}

	/// <summary>Counts faint pixels by their opacity: a large faint white area loses to a smaller solid dark one.</summary>
	[TestMethod]
	public void Test_30_Majority_ByOpacity()
	{
		byte[] Pixels = Clear(100, 20);
		Paint(Pixels, 100, 0, 0, 30, 20, Rgba(0, 0, 0, 255));
		Paint(Pixels, 100, 30, 0, 70, 20, Rgba(255, 255, 255, 60));

		Assert.AreEqual(LogoPlate.Light, LogoRules.PlateFor(Pixels, 100, 20, 100 * 4));
	}

	/// <summary>Keeps a logo with a black background of its own on the dark plate, even when white text reaches its edges.</summary>
	[TestMethod]
	public void Test_31_BlackBackground_TextToEdge_DarkPlate()
	{
		byte[] Pixels = Clear(100, 40);
		Paint(Pixels, 100, 0, 0, 100, 40, Rgba(0, 0, 0, 255));
		Paint(Pixels, 100, 0, 15, 100, 10, Rgba(255, 255, 255, 255));

		Assert.AreEqual(LogoPlate.Dark, LogoRules.PlateFor(Pixels, 100, 40, 100 * 4));
	}

	/// <summary>Makes one pixel, in the order the rule reads.</summary>
	private static byte[] Rgba(byte Red, byte Green, byte Blue, byte Alpha)
	{
		return [Red, Green, Blue, Alpha];
	}

	/// <summary>Draws a logo: a background, with a mark in the middle half of each side.</summary>
	private static byte[] Logo(int Width, int Height, byte[] Background, byte[] Mark)
	{
		byte[] Pixels = new byte[Width * Height * 4];

		for (int y = 0; y < Height; y++)
		{
			for (int x = 0; x < Width; x++)
			{
				bool InMark = x >= Width / 4 && x < Width - Width / 4 && y >= Height / 4 && y < Height - Height / 4;
				(InMark ? Mark : Background).CopyTo(Pixels, (y * Width + x) * 4);
			}
		}

		return Pixels;
	}

	/// <summary>Makes a logo of transparent pixels.</summary>
	private static byte[] Clear(int Width, int Height)
	{
		return new byte[Width * Height * 4];
	}

	/// <summary>Fills a rectangle of a logo with one colour.</summary>
	private static void Paint(byte[] Pixels, int Width, int Left, int Top, int RectWidth, int RectHeight, byte[] Colour)
	{
		for (int y = Top; y < Top + RectHeight; y++)
		{
			for (int x = Left; x < Left + RectWidth; x++)
				Colour.CopyTo(Pixels, (y * Width + x) * 4);
		}
	}

	/// <summary>Makes the pixels outside rounded corners of a logo transparent.</summary>
	private static void RoundCorners(byte[] Pixels, int Width, int Height, int Radius)
	{
		for (int y = 0; y < Height; y++)
		{
			for (int x = 0; x < Width; x++)
			{
				double CentreX = Math.Clamp(x + 0.5, Radius, Width - Radius);
				double CentreY = Math.Clamp(y + 0.5, Radius, Height - Radius);
				double Dx = x + 0.5 - CentreX;
				double Dy = y + 0.5 - CentreY;

				if (Dx * Dx + Dy * Dy > Radius * Radius)
					Rgba(0, 0, 0, 0).CopyTo(Pixels, (y * Width + x) * 4);
			}
		}
	}

	/// <summary>Averages the relative luminance of a logo's pixels by their opacity, as the plate rule once did.</summary>
	private static double AverageLuminance(byte[] Pixels)
	{
		double Opacity = 0;
		double Luminance = 0;

		for (int i = 0; i < Pixels.Length; i += 4)
		{
			double Alpha = Pixels[i + 3] / 255.0;
			Opacity += Alpha;
			Luminance += Alpha * LogoRules.RelativeLuminance(Pixels[i], Pixels[i + 1], Pixels[i + 2]);
		}

		return Luminance / Opacity;
	}

	/// <summary>Draws a frame of one colour along the edges of a logo.</summary>
	private static void WithFrame(byte[] Pixels, int Width, int Height, int Thickness, byte[] Colour)
	{
		for (int y = 0; y < Height; y++)
		{
			for (int x = 0; x < Width; x++)
			{
				if (x < Thickness || y < Thickness || x >= Width - Thickness || y >= Height - Thickness)
					Colour.CopyTo(Pixels, (y * Width + x) * 4);
			}
		}
	}

	/// <summary>Copies pixels into rows that end in padding of one colour.</summary>
	private static byte[] WithRowPadding(byte[] Pixels, int Width, int Height, int PaddingBytes, byte[] PaddingColour)
	{
		int RowBytes = Width * 4 + PaddingBytes;
		byte[] Padded = new byte[RowBytes * Height];

		for (int y = 0; y < Height; y++)
		{
			Array.Copy(Pixels, y * Width * 4, Padded, y * RowBytes, Width * 4);

			for (int i = Width * 4; i < RowBytes; i += 4)
				PaddingColour.CopyTo(Padded, y * RowBytes + i);
		}

		return Padded;
	}
}
