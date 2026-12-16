using NeuroAccessMaui.UI.Pages.Forms.Rules;

namespace NeuroAccessMaui.UnitTests.Forms;

/// <summary>
/// Checks which images in a form are shown: the size read from the first bytes of PNG, JPEG, GIF and WebP images, the pixel
/// cap, and which image fields the form parser split off the field before them.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class FormMediaRulesTests
{
	/// <summary>Reads the size of a PNG image from its header.</summary>
	[TestMethod]
	public void Test_01_Png()
	{
		Assert.IsTrue(FormImageSize.TryRead(Png(640, 480), out int Width, out int Height));
		Assert.AreEqual(640, Width);
		Assert.AreEqual(480, Height);
	}

	/// <summary>Reads the size of a JPEG image from its frame header, after other segments.</summary>
	[TestMethod]
	public void Test_02_Jpeg()
	{
		Assert.IsTrue(FormImageSize.TryRead(Jpeg(1024, 768), out int Width, out int Height));
		Assert.AreEqual(1024, Width);
		Assert.AreEqual(768, Height);

		Assert.IsFalse(FormImageSize.TryRead(new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 }, out _, out _));
	}

	/// <summary>Reads the size of a GIF image from its screen descriptor.</summary>
	[TestMethod]
	public void Test_03_Gif()
	{
		Assert.IsTrue(FormImageSize.TryRead(Gif(300, 200), out int Width, out int Height));
		Assert.AreEqual(300, Width);
		Assert.AreEqual(200, Height);
	}

	/// <summary>Reads the size of lossy, lossless and extended WebP images.</summary>
	[TestMethod]
	public void Test_04_WebP()
	{
		Assert.IsTrue(FormImageSize.TryRead(WebPLossy(800, 600), out int Width, out int Height));
		Assert.AreEqual(800, Width);
		Assert.AreEqual(600, Height);

		Assert.IsTrue(FormImageSize.TryRead(WebPLossless(5000, 3), out Width, out Height));
		Assert.AreEqual(5000, Width);
		Assert.AreEqual(3, Height);

		Assert.IsTrue(FormImageSize.TryRead(WebPExtended(20000, 20000), out Width, out Height));
		Assert.AreEqual(20000, Width);
		Assert.AreEqual(20000, Height);
	}

	/// <summary>Reads no size from other formats, cut-off headers or nothing.</summary>
	[TestMethod]
	public void Test_05_Unknown()
	{
		Assert.IsFalse(FormImageSize.TryRead([], out _, out _));
		Assert.IsFalse(FormImageSize.TryRead("BM\0\0\0\0\0\0\0\0\0\0\0\0\0\0"u8, out _, out _));
		Assert.IsFalse(FormImageSize.TryRead(Png(10, 10).AsSpan(0, 20), out _, out _));
	}

	/// <summary>Allows images up to 4096 pixels on a side and 16 megapixels.</summary>
	[TestMethod]
	public void Test_06_PixelCap()
	{
		Assert.IsTrue(FormMediaRules.FitsPixelCap(4000, 4000));
		Assert.IsTrue(FormMediaRules.FitsPixelCap(4096, 100));
		Assert.IsFalse(FormMediaRules.FitsPixelCap(4096, 4096));
		Assert.IsFalse(FormMediaRules.FitsPixelCap(4097, 10));
		Assert.IsFalse(FormMediaRules.FitsPixelCap(0, 10));
	}

	/// <summary>Shows an image from inside the form only when it is a raster image within the byte and pixel limits.</summary>
	[TestMethod]
	public void Test_07_IsShownInline()
	{
		Assert.IsTrue(FormMediaRules.IsShownInline("image/png", Png(640, 480)));
		Assert.IsTrue(FormMediaRules.IsShownInline(" IMAGE/JPEG ", Jpeg(640, 480)));
		Assert.IsFalse(FormMediaRules.IsShownInline("image/webp", WebPExtended(20000, 20000)));
		Assert.IsFalse(FormMediaRules.IsShownInline("image/gif", Gif(65535, 65535)));
		Assert.IsFalse(FormMediaRules.IsShownInline("image/svg+xml", Png(10, 10)));
		Assert.IsFalse(FormMediaRules.IsShownInline("text/plain", Png(10, 10)));
		Assert.IsFalse(FormMediaRules.IsShownInline(null, Png(10, 10)));
		Assert.IsFalse(FormMediaRules.IsShownInline("image/png", []));
		Assert.IsFalse(FormMediaRules.IsShownInline("image/bmp", "BM\0\0\0\0\0\0\0\0\0\0\0\0\0\0"u8));

		byte[] Large = new byte[FormMediaRules.MaxInlineBytes + 1];
		Png(10, 10).CopyTo(Large, 0);
		Assert.IsFalse(FormMediaRules.IsShownInline("image/png", Large));
	}

	/// <summary>Takes an unnamed, read-only image field with a GUID for a name, right after another field, as one split off
	/// that field.</summary>
	[TestMethod]
	public void Test_08_IsSplitOff()
	{
		string Random = "3f2504e0-4f89-11d3-9a0c-0305e82c3301";

		Assert.IsTrue(FormMediaRules.IsSplitOff(Random, string.Empty, true, false, "colour"));
		Assert.IsFalse(FormMediaRules.IsSplitOff(Random, string.Empty, true, true, "logo"));
		Assert.IsFalse(FormMediaRules.IsSplitOff(Random, "Logo", true, false, "colour"));
		Assert.IsFalse(FormMediaRules.IsSplitOff(Random, string.Empty, false, false, "colour"));
		Assert.IsFalse(FormMediaRules.IsSplitOff("logo", string.Empty, true, false, "colour"));
		Assert.IsFalse(FormMediaRules.IsSplitOff(Random, string.Empty, true, false, string.Empty));
	}

	private static byte[] Png(int Width, int Height)
	{
		byte[] Bytes = new byte[33];
		byte[] Signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

		Signature.CopyTo(Bytes, 0);
		WriteBigEndian(Bytes, 8, 13);
		"IHDR"u8.CopyTo(Bytes.AsSpan(12));
		WriteBigEndian(Bytes, 16, Width);
		WriteBigEndian(Bytes, 20, Height);

		return Bytes;
	}

	private static byte[] Jpeg(int Width, int Height)
	{
		return
		[
			0xFF, 0xD8,
			0xFF, 0xE0, 0x00, 0x10, (byte)'J', (byte)'F', (byte)'I', (byte)'F', 0x00, 0x01, 0x01, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00,
			0xFF, 0xC0, 0x00, 0x11, 0x08, (byte)(Height >> 8), (byte)Height, (byte)(Width >> 8), (byte)Width, 0x03,
			0x01, 0x22, 0x00, 0x02, 0x11, 0x01, 0x03, 0x11, 0x01
		];
	}

	private static byte[] Gif(int Width, int Height)
	{
		return
		[
			(byte)'G', (byte)'I', (byte)'F', (byte)'8', (byte)'9', (byte)'a',
			(byte)Width, (byte)(Width >> 8), (byte)Height, (byte)(Height >> 8), 0x00, 0x00, 0x00
		];
	}

	private static byte[] WebPLossy(int Width, int Height)
	{
		byte[] Bytes = WebPStart("VP8 ", 30);

		Bytes[23] = 0x9D;
		Bytes[24] = 0x01;
		Bytes[25] = 0x2A;
		Bytes[26] = (byte)Width;
		Bytes[27] = (byte)((Width >> 8) & 0x3F);
		Bytes[28] = (byte)Height;
		Bytes[29] = (byte)((Height >> 8) & 0x3F);

		return Bytes;
	}

	private static byte[] WebPLossless(int Width, int Height)
	{
		byte[] Bytes = WebPStart("VP8L", 25);
		int Bits = (Width - 1) | ((Height - 1) << 14);

		Bytes[20] = 0x2F;
		Bytes[21] = (byte)Bits;
		Bytes[22] = (byte)(Bits >> 8);
		Bytes[23] = (byte)(Bits >> 16);
		Bytes[24] = (byte)(Bits >> 24);

		return Bytes;
	}

	private static byte[] WebPExtended(int Width, int Height)
	{
		byte[] Bytes = WebPStart("VP8X", 30);

		Bytes[24] = (byte)(Width - 1);
		Bytes[25] = (byte)((Width - 1) >> 8);
		Bytes[26] = (byte)((Width - 1) >> 16);
		Bytes[27] = (byte)(Height - 1);
		Bytes[28] = (byte)((Height - 1) >> 8);
		Bytes[29] = (byte)((Height - 1) >> 16);

		return Bytes;
	}

	private static byte[] WebPStart(string Chunk, int Length)
	{
		byte[] Bytes = new byte[Length];

		"RIFF"u8.CopyTo(Bytes.AsSpan(0));
		"WEBP"u8.CopyTo(Bytes.AsSpan(8));

		for (int i = 0; i < 4; i++)
			Bytes[12 + i] = (byte)Chunk[i];

		return Bytes;
	}

	private static void WriteBigEndian(byte[] Bytes, int Start, int Value)
	{
		Bytes[Start] = (byte)(Value >> 24);
		Bytes[Start + 1] = (byte)(Value >> 16);
		Bytes[Start + 2] = (byte)(Value >> 8);
		Bytes[Start + 3] = (byte)Value;
	}
}
