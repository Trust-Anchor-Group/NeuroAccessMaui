using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UnitTests.Kit;

/// <summary>Checks the limits that keep a logo from the web small: its download, its pixels, its shape and the picture made of it.</summary>
[TestClass, TestCategory("Unit")]
public sealed class LogoLimitsTests
{
	/// <summary>Downloads a logo whose length is unknown or within 2 MiB, and refuses a longer or broken length.</summary>
	[TestMethod]
	public void Test_01_IsAcceptableLength_UpTo2MiB()
	{
		Assert.AreEqual(2 * 1024 * 1024, LogoLimits.MaxDownloadBytes);
		Assert.IsTrue(LogoLimits.IsAcceptableLength(null));
		Assert.IsTrue(LogoLimits.IsAcceptableLength(0));
		Assert.IsTrue(LogoLimits.IsAcceptableLength(LogoLimits.MaxDownloadBytes));
		Assert.IsFalse(LogoLimits.IsAcceptableLength(LogoLimits.MaxDownloadBytes + 1L));
		Assert.IsFalse(LogoLimits.IsAcceptableLength(-1));
	}

	/// <summary>Reads images of up to four million pixels, and refuses larger ones, such as 20000 by 20000, without overflowing.</summary>
	[TestMethod]
	public void Test_02_IsAcceptablePixelCount_UpTo4Million()
	{
		Assert.IsTrue(LogoLimits.IsAcceptablePixelCount(2000, 2000));
		Assert.IsTrue(LogoLimits.IsAcceptablePixelCount(190, 54));
		Assert.IsFalse(LogoLimits.IsAcceptablePixelCount(2001, 2000));
		Assert.IsFalse(LogoLimits.IsAcceptablePixelCount(20000, 20000));
		Assert.IsFalse(LogoLimits.IsAcceptablePixelCount(int.MaxValue, int.MaxValue));
		Assert.IsFalse(LogoLimits.IsAcceptablePixelCount(0, 10));
		Assert.IsFalse(LogoLimits.IsAcceptablePixelCount(10, -1));
	}

	/// <summary>Shows logos up to 16 times wider than high or 4 times higher than wide, and refuses odder shapes and missing sizes.</summary>
	[TestMethod]
	public void Test_03_IsAcceptableShape_Ratios()
	{
		Assert.IsTrue(LogoLimits.IsAcceptableShape(190, 54));
		Assert.IsTrue(LogoLimits.IsAcceptableShape(1600, 100));
		Assert.IsTrue(LogoLimits.IsAcceptableShape(100, 400));
		Assert.IsFalse(LogoLimits.IsAcceptableShape(1700, 100));
		Assert.IsFalse(LogoLimits.IsAcceptableShape(100, 500));
		Assert.IsFalse(LogoLimits.IsAcceptableShape(20000, 10));
		Assert.IsFalse(LogoLimits.IsAcceptableShape(0, 10));
		Assert.IsFalse(LogoLimits.IsAcceptableShape(10, -10));
		Assert.IsFalse(LogoLimits.IsAcceptableShape(double.NaN, 10));
		Assert.IsFalse(LogoLimits.IsAcceptableShape(double.PositiveInfinity, 10));
	}

	/// <summary>Makes an image's picture at most 1536 by 192, keeping its shape, and never larger than the image.</summary>
	[TestMethod]
	public void Test_04_OutputSize_Image_NeverEnlarged()
	{
		Assert.AreEqual((190, 54), LogoLimits.OutputSize(190, 54, false));
		Assert.AreEqual((192, 192), LogoLimits.OutputSize(2000, 2000, false));
		Assert.AreEqual((1536, 154), LogoLimits.OutputSize(3000, 300, false));
		Assert.AreEqual((48, 192), LogoLimits.OutputSize(500, 2000, false));
	}

	/// <summary>Draws an SVG logo as large as fits in 1536 by 192, so it stays sharp, keeping its shape.</summary>
	[TestMethod]
	public void Test_05_OutputSize_Svg_Enlarged()
	{
		Assert.AreEqual((676, 192), LogoLimits.OutputSize(190, 54, true));
		Assert.AreEqual((192, 192), LogoLimits.OutputSize(24, 24, true));
		Assert.AreEqual((1536, 96), LogoLimits.OutputSize(16, 1, true));
	}

	/// <summary>Makes no picture of a logo with an odd shape or a missing size, such as an SVG drawing 20000 by 10.</summary>
	[TestMethod]
	public void Test_06_OutputSize_Refused_Zero()
	{
		Assert.AreEqual((0, 0), LogoLimits.OutputSize(20000, 10, true));
		Assert.AreEqual((0, 0), LogoLimits.OutputSize(10, 1000, true));
		Assert.AreEqual((0, 0), LogoLimits.OutputSize(0, 54, false));
		Assert.AreEqual((0, 0), LogoLimits.OutputSize(190, double.NaN, true));
	}

	/// <summary>Never makes a picture larger than the limits, whatever the logo's size.</summary>
	[TestMethod]
	public void Test_07_OutputSize_WithinLimits()
	{
		double[] Sides = [1, 3, 54, 190, 999, 1536, 4000, 1e6];

		foreach (double Width in Sides)
		{
			foreach (double Height in Sides)
			{
				foreach (bool MayEnlarge in new[] { false, true })
				{
					(int OutWidth, int OutHeight) = LogoLimits.OutputSize(Width, Height, MayEnlarge);
					Assert.IsTrue(OutWidth <= LogoLimits.OutputMaxWidth, $"{Width} x {Height}");
					Assert.IsTrue(OutHeight <= LogoLimits.OutputMaxHeight, $"{Width} x {Height}");
				}
			}
		}
	}

	/// <summary>Reads a download that is within the limit to its end.</summary>
	[TestMethod]
	public async Task Test_08_ReadAtMost_WithinLimit_AllBytes()
	{
		byte[] Data = Enumerable.Range(0, 40000).Select(i => (byte)i).ToArray();
		using MemoryStream Source = new(Data);

		byte[]? Read = await LogoLimits.ReadAtMostAsync(Source, 40000, CancellationToken.None);

		Assert.IsNotNull(Read);
		CollectionAssert.AreEqual(Data, Read);
	}

	/// <summary>Stops reading a download as soon as it passes the limit, and gives nothing.</summary>
	[TestMethod]
	public async Task Test_09_ReadAtMost_PastLimit_StopsEarly()
	{
		using MemoryStream Source = new(new byte[1024 * 1024]);

		byte[]? Read = await LogoLimits.ReadAtMostAsync(Source, 40000, CancellationToken.None);

		Assert.IsNull(Read);
		Assert.IsTrue(Source.Position < 100000, "Reading stopped soon after the limit.");
	}

	/// <summary>Lets a normal SVG logo through, also one with a document type and comments.</summary>
	[TestMethod]
	public void Test_10_SvgStructure_NormalLogo_Accepted()
	{
		string Logo = "<?xml version=\"1.0\"?>\n" +
			"<!DOCTYPE svg PUBLIC \"-//W3C//DTD SVG 1.1//EN\" \"http://www.w3.org/Graphics/SVG/1.1/DTD/svg11.dtd\">\n" +
			"<!-- logo -->\n" +
			"<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\" viewBox=\"0 0 190 54\">" +
			"<defs><circle id=\"c\" cx=\"27\" cy=\"27\" r=\"19\"/></defs>" +
			"<g><use xlink:href=\"#c\"/><path d=\"M20 27h14\"/><text x=\"58\" y=\"37\">PayLane</text></g></svg>";

		Assert.IsTrue(LogoLimits.IsAcceptableSvgStructure(Utf8(Logo)));
	}

	/// <summary>Refuses an SVG logo nested deeper than 32, which could overflow the stack of the SVG libraries, and lets
	/// one nested exactly 32 deep through.</summary>
	[TestMethod]
	public void Test_11_SvgStructure_DeepNesting_Refused()
	{
		Assert.IsTrue(LogoLimits.IsAcceptableSvgStructure(Utf8(NestedGroups(32))));
		Assert.IsFalse(LogoLimits.IsAcceptableSvgStructure(Utf8(NestedGroups(33))));
		Assert.IsFalse(LogoLimits.IsAcceptableSvgStructure(Utf8(NestedGroups(70000))));
	}

	/// <summary>Refuses an SVG logo with more than 4000 elements, and lets one with exactly 4000 through.</summary>
	[TestMethod]
	public void Test_12_SvgStructure_ManyElements_Refused()
	{
		Assert.IsTrue(LogoLimits.IsAcceptableSvgStructure(Utf8(Siblings("rect", 3999))));
		Assert.IsFalse(LogoLimits.IsAcceptableSvgStructure(Utf8(Siblings("rect", 4000))));
	}

	/// <summary>Refuses an SVG logo with more than 16 use elements, which can draw the same elements over and over, and
	/// lets one with 16 through.</summary>
	[TestMethod]
	public void Test_13_SvgStructure_ManyUses_Refused()
	{
		Assert.IsTrue(LogoLimits.IsAcceptableSvgStructure(Utf8(Siblings("use", 16))));
		Assert.IsFalse(LogoLimits.IsAcceptableSvgStructure(Utf8(Siblings("use", 17))));
		Assert.IsFalse(LogoLimits.IsAcceptableSvgStructure(Utf8(Siblings("svg:use", 17).Replace("<svg ", "<svg xmlns:svg=\"http://www.w3.org/2000/svg\" ", StringComparison.Ordinal))));
	}

	/// <summary>Refuses a document that isn't well-formed, is empty, or relies on entities it declares, such as an entity
	/// expansion attack.</summary>
	[TestMethod]
	public void Test_14_SvgStructure_BadDocuments_Refused()
	{
		string Laughs = "<?xml version=\"1.0\"?><!DOCTYPE svg [<!ENTITY a \"aaaaaaaaaa\"><!ENTITY b \"&a;&a;&a;&a;&a;&a;&a;&a;&a;&a;\">]>" +
			"<svg xmlns=\"http://www.w3.org/2000/svg\"><text>&b;</text></svg>";

		Assert.IsFalse(LogoLimits.IsAcceptableSvgStructure(Utf8(Laughs)));
		Assert.IsFalse(LogoLimits.IsAcceptableSvgStructure(Utf8("<svg><g></svg>")));
		Assert.IsFalse(LogoLimits.IsAcceptableSvgStructure(Utf8("<?xml version=\"1.0\"?>")));
		Assert.IsFalse(LogoLimits.IsAcceptableSvgStructure([]));
	}

	/// <summary>Leaves a logo alone for long after a client error, and only briefly after a timeout, a rate limit or a
	/// server error.</summary>
	[TestMethod]
	public void Test_15_IsLastingStatus_ClientErrors()
	{
		Assert.IsTrue(LogoLimits.IsLastingStatus(400));
		Assert.IsTrue(LogoLimits.IsLastingStatus(403));
		Assert.IsTrue(LogoLimits.IsLastingStatus(404));
		Assert.IsTrue(LogoLimits.IsLastingStatus(410));
		Assert.IsFalse(LogoLimits.IsLastingStatus(408));
		Assert.IsFalse(LogoLimits.IsLastingStatus(429));
		Assert.IsFalse(LogoLimits.IsLastingStatus(500));
		Assert.IsFalse(LogoLimits.IsLastingStatus(503));
		Assert.IsTrue(LogoLimits.LastingFailureWait > LogoLimits.PassingFailureWait);
	}

	/// <summary>Encodes text as UTF-8.</summary>
	private static byte[] Utf8(string Text)
	{
		return System.Text.Encoding.UTF8.GetBytes(Text);
	}

	/// <summary>Makes an SVG document whose deepest group is nested a number of levels under the root.</summary>
	private static string NestedGroups(int Depth)
	{
		return "<svg xmlns=\"http://www.w3.org/2000/svg\">" + string.Concat(Enumerable.Repeat("<g>", Depth)) +
			string.Concat(Enumerable.Repeat("</g>", Depth)) + "</svg>";
	}

	/// <summary>Makes an SVG document with a number of empty elements of one name under the root.</summary>
	private static string Siblings(string Name, int Count)
	{
		return "<svg xmlns=\"http://www.w3.org/2000/svg\">" + string.Concat(Enumerable.Repeat("<" + Name + "/>", Count)) +
			"</svg>";
	}
}
