using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UnitTests.Kit;

/// <summary>Checks the limits that keep a logo from the web small: its download, its pixels, its shape and the picture made of it.</summary>
[TestClass, TestCategory("Unit")]
public sealed class LogoLimitsTests
{
	/// <summary>Downloads a logo whose length is unknown or within the 10 MiB every picture may have, and refuses a longer or broken length.</summary>
	[TestMethod]
	public void Test_01_IsAcceptableLength_UpTo10MiB()
	{
		Assert.AreEqual(10 * 1024 * 1024, ImageLimits.MaxFileBytes);
		Assert.IsTrue(LogoLimits.IsAcceptableLength(null));
		Assert.IsTrue(LogoLimits.IsAcceptableLength(0));
		Assert.IsTrue(LogoLimits.IsAcceptableLength(ImageLimits.MaxFileBytes));
		Assert.IsFalse(LogoLimits.IsAcceptableLength(ImageLimits.MaxFileBytes + 1L));
		Assert.IsFalse(LogoLimits.IsAcceptableLength(-1));
	}

	/// <summary>Waits a minute for a download, and keeps up to 64 logo pictures and 16 MiB, while the kept picture's size stays the same.</summary>
	[TestMethod]
	public void Test_02_TimeoutAndKept_Raised()
	{
		Assert.AreEqual(TimeSpan.FromSeconds(60), LogoLimits.FetchTimeout);
		Assert.AreEqual(64, LogoLimits.MaxKeptLogos);
		Assert.AreEqual(16L * 1024 * 1024, LogoLimits.MaxKeptBytes);
		Assert.AreEqual(1536, LogoLimits.OutputMaxWidth);
		Assert.AreEqual(192, LogoLimits.OutputMaxHeight);
		Assert.AreEqual(TimeSpan.FromMinutes(10), LogoLimits.LastingFailureWait);
		Assert.AreEqual(TimeSpan.FromSeconds(30), LogoLimits.PassingFailureWait);
	}

	/// <summary>Shows logos up to 32 times wider than high or 8 times higher than wide, and refuses odder shapes and missing sizes.</summary>
	[TestMethod]
	public void Test_03_IsAcceptableShape_Ratios()
	{
		Assert.IsTrue(LogoLimits.IsAcceptableShape(190, 54));
		Assert.IsTrue(LogoLimits.IsAcceptableShape(3200, 100));
		Assert.IsTrue(LogoLimits.IsAcceptableShape(100, 800));
		Assert.IsFalse(LogoLimits.IsAcceptableShape(3300, 100));
		Assert.IsFalse(LogoLimits.IsAcceptableShape(100, 900));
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

	/// <summary>Leaves a logo alone for long after a client error, and only briefly after a timeout, a rate limit or a
	/// server error.</summary>
	[TestMethod]
	public void Test_10_IsLastingStatus_ClientErrors()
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
}
