using System.Text;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UnitTests.Kit
{
	/// <summary>Checks the limits every picture from outside is held to: its file, its pixels, which pictures are read at a
	/// smaller scale, and the structure of an SVG document.</summary>
	[TestClass, TestCategory("Unit")]
	public sealed class ImageLimitsTests
	{
		/// <summary>Reads a file of up to 10 MiB, and an SVG document of up to 2 MiB.</summary>
		[TestMethod]
		public void Test_01_FileSize_UpTo10MiB()
		{
			Assert.AreEqual(10 * 1024 * 1024, ImageLimits.MaxFileBytes);
			Assert.AreEqual(2 * 1024 * 1024, ImageLimits.MaxSvgBytes);
			Assert.IsTrue(ImageLimits.IsAcceptableFileSize(0));
			Assert.IsTrue(ImageLimits.IsAcceptableFileSize(ImageLimits.MaxFileBytes));
			Assert.IsFalse(ImageLimits.IsAcceptableFileSize(ImageLimits.MaxFileBytes + 1L));
			Assert.IsFalse(ImageLimits.IsAcceptableFileSize(-1));
		}

		/// <summary>Reads pictures of up to sixteen million pixels, pictures read at a smaller scale of up to sixty-four million,
		/// and refuses larger ones and missing sizes without overflowing.</summary>
		[TestMethod]
		public void Test_02_SourcePixels_16And64Million()
		{
			Assert.IsTrue(ImageLimits.IsAcceptableSourcePixels(4000, 4000, false));
			Assert.IsFalse(ImageLimits.IsAcceptableSourcePixels(4001, 4000, false));
			Assert.IsTrue(ImageLimits.IsAcceptableSourcePixels(8000, 8000, true));
			Assert.IsFalse(ImageLimits.IsAcceptableSourcePixels(8001, 8000, true));
			Assert.IsFalse(ImageLimits.IsAcceptableSourcePixels(int.MaxValue, int.MaxValue, true));
			Assert.IsFalse(ImageLimits.IsAcceptableSourcePixels(0, 10, false));
			Assert.IsFalse(ImageLimits.IsAcceptableSourcePixels(10, -1, true));
		}

		/// <summary>Never reads a picture at more than sixteen million pixels, whatever its own size.</summary>
		[TestMethod]
		public void Test_03_ReadPixels_At16MillionOrFewer()
		{
			Assert.IsTrue(ImageLimits.IsAcceptableReadPixels(4000, 4000));
			Assert.IsTrue(ImageLimits.IsAcceptableReadPixels(1000, 1000));
			Assert.IsFalse(ImageLimits.IsAcceptableReadPixels(8000, 8000));
			Assert.IsFalse(ImageLimits.IsAcceptableReadPixels(0, 0));
		}

		/// <summary>Reads a baseline JPEG with one scan of every component and a lossy WebP at a smaller scale, and not a
		/// progressive JPEG, a baseline JPEG with a scan per component, a lossless or extended WebP, a PNG or a broken
		/// JPEG.</summary>
		[TestMethod]
		public void Test_04_ReadsScaled_BaselineJpegAndLossyWebP()
		{
			Assert.IsTrue(ImageLimits.ReadsScaled(Jpeg(0xC0)));
			Assert.IsTrue(ImageLimits.ReadsScaled(Jpeg(0xC1)));
			Assert.IsTrue(ImageLimits.ReadsScaled(Jpeg(0xC0, 1, 1)));
			Assert.IsFalse(ImageLimits.ReadsScaled(Jpeg(0xC0, 3, 1)));
			Assert.IsFalse(ImageLimits.ReadsScaled(Jpeg(0xC2)));
			Assert.IsFalse(ImageLimits.ReadsScaled(Jpeg(0xCA)));
			Assert.IsTrue(ImageLimits.ReadsScaled(WebP("VP8 ")));
			Assert.IsFalse(ImageLimits.ReadsScaled(WebP("VP8L")));
			Assert.IsFalse(ImageLimits.ReadsScaled(WebP("VP8X")));
			Assert.IsFalse(ImageLimits.ReadsScaled([0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13]));

			// A scan before a frame header, a header cut short, and a frame without a scan count as not read in one pass.
			Assert.IsFalse(ImageLimits.IsSingleScanJpeg([0xFF, 0xD8, 0xFF, 0xDA, 0x00, 0x08, 0x03]));
			Assert.IsFalse(ImageLimits.IsSingleScanJpeg([0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A]));
			Assert.IsFalse(ImageLimits.IsSingleScanJpeg([0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x00, 0x00]));
			Assert.IsFalse(ImageLimits.IsSingleScanJpeg(Jpeg(0xC0)[..^12]));
		}

		/// <summary>Lets a normal SVG document through, also one with a document type, comments and xlink references.</summary>
		[TestMethod]
		public void Test_05_Svg_NormalDocument_Accepted()
		{
			string Logo = "<?xml version=\"1.0\"?>\n" +
				"<!DOCTYPE svg PUBLIC \"-//W3C//DTD SVG 1.1//EN\" \"http://www.w3.org/Graphics/SVG/1.1/DTD/svg11.dtd\">\n" +
				"<!-- logo -->\n" +
				"<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\" viewBox=\"0 0 190 54\">" +
				"<defs><circle id=\"c\" cx=\"27\" cy=\"27\" r=\"19\"/></defs>" +
				"<g><use xlink:href=\"#c\"/><use href=\"#c\"/><use href=\"#missing\"/><use href=\"other.svg#c\"/>" +
				"<path d=\"M20 27h14\"/><text x=\"58\" y=\"37\">PayLane</text></g></svg>";

			Assert.IsTrue(ImageLimits.IsAcceptableSvgStructure(Utf8(Logo)));
		}

		/// <summary>Lets an SVG document nested 64 deep through, and refuses one nested deeper.</summary>
		[TestMethod]
		public void Test_06_Svg_DeepNesting_Refused()
		{
			Assert.IsTrue(ImageLimits.IsAcceptableSvgStructure(Utf8(NestedGroups(64))));
			Assert.IsFalse(ImageLimits.IsAcceptableSvgStructure(Utf8(NestedGroups(65))));
			Assert.IsFalse(ImageLimits.IsAcceptableSvgStructure(Utf8(NestedGroups(70000))));
		}

		/// <summary>Lets an SVG document with 20000 elements through, and refuses one with more.</summary>
		[TestMethod]
		public void Test_07_Svg_ManyElements_Refused()
		{
			Assert.IsTrue(ImageLimits.IsAcceptableSvgStructure(Utf8(Siblings("<rect/>", 19999))));
			Assert.IsFalse(ImageLimits.IsAcceptableSvgStructure(Utf8(Siblings("<rect/>", 20000))));
		}

		/// <summary>Lets an SVG document with 256 use elements through, and refuses one with more, with or without a prefix.</summary>
		[TestMethod]
		public void Test_08_Svg_ManyUses_Refused()
		{
			Assert.IsTrue(ImageLimits.IsAcceptableSvgStructure(Utf8(Siblings("<use/>", 256))));
			Assert.IsFalse(ImageLimits.IsAcceptableSvgStructure(Utf8(Siblings("<use/>", 257))));
			Assert.IsFalse(ImageLimits.IsAcceptableSvgStructure(Utf8(Siblings("<svg:use/>", 257)
				.Replace("<svg ", "<svg xmlns:svg=\"http://www.w3.org/2000/svg\" ", StringComparison.Ordinal))));
		}

		/// <summary>Counts each use element with what it draws, and those with what their own use elements draw: 50000 drawn
		/// elements pass, and more are refused.</summary>
		[TestMethod]
		public void Test_09_Svg_ExpandedUses_Capped()
		{
			// A group of 200 rectangles is 201 elements. Each use of it draws 202, with itself.
			string Group = "<defs><g id=\"a\">" + string.Concat(Enumerable.Repeat("<rect/>", 200)) + "</g></defs>";

			Assert.IsTrue(ImageLimits.IsAcceptableSvgStructure(Utf8(Svg(Group + string.Concat(Enumerable.Repeat("<use href=\"#a\"/>", 240))))));

			// A group of 200 uses draws 200 times 202 elements, and two uses of that group draw more than 50000.
			string Uses = "<defs><g id=\"b\">" + string.Concat(Enumerable.Repeat("<use href=\"#a\"/>", 200)) + "</g></defs>";
			Assert.IsTrue(ImageLimits.IsAcceptableSvgStructure(Utf8(Svg(Group + Uses))));
			Assert.IsFalse(ImageLimits.IsAcceptableSvgStructure(Utf8(Svg(Group + Uses + "<use href=\"#b\"/><use href=\"#b\"/>"))));
		}

		/// <summary>Refuses an SVG document with a marker, which is drawn again at every corner of a path that uses it.</summary>
		[TestMethod]
		public void Test_10a_Svg_Marker_Refused()
		{
			Assert.IsFalse(ImageLimits.IsAcceptableSvgStructure(Utf8(Svg("<defs><marker id=\"m\"><circle r=\"1\"/></marker></defs>" +
				"<path d=\"M0 0L1 1L2 0\" marker-mid=\"url(#m)\"/>"))));
		}

		/// <summary>Refuses an SVG document that nests deeper than 64 once each use element holds what it draws, though the
		/// document itself nests less deep, and lets a shallower one through.</summary>
		[TestMethod]
		public void Test_10b_Svg_ExpandedDepth_Capped()
		{
			// The group is at depth 2, and the groups in it reach depth 32, so what a use draws nests 30 deep below the group.
			string Deep = "<defs><g id=\"a\">" + string.Concat(Enumerable.Repeat("<g>", 30)) + string.Concat(Enumerable.Repeat("</g>", 30)) +
				"</g></defs>";

			Assert.IsTrue(ImageLimits.IsAcceptableSvgStructure(Utf8(Svg(Deep + UseAtDepth(20)))));
			Assert.IsFalse(ImageLimits.IsAcceptableSvgStructure(Utf8(Svg(Deep + UseAtDepth(40)))));
		}

		/// <summary>Refuses an SVG document whose use element draws a group it is inside of, which would draw forever.</summary>
		[TestMethod]
		public void Test_10_Svg_UseDrawsItself_Refused()
		{
			Assert.IsFalse(ImageLimits.IsAcceptableSvgStructure(Utf8(Svg("<g id=\"a\"><rect/><use href=\"#a\"/></g>"))));
			Assert.IsFalse(ImageLimits.IsAcceptableSvgStructure(Utf8(Svg("<g id=\"a\"><use href=\"#b\"/></g><g id=\"b\"><use href=\"#a\"/></g>"))));
		}

		/// <summary>Refuses a document that isn't well-formed, is empty, or relies on entities it declares, such as an entity
		/// expansion attack.</summary>
		[TestMethod]
		public void Test_11_Svg_BadDocuments_Refused()
		{
			string Laughs = "<?xml version=\"1.0\"?><!DOCTYPE svg [<!ENTITY a \"aaaaaaaaaa\"><!ENTITY b \"&a;&a;&a;&a;&a;&a;&a;&a;&a;&a;\">]>" +
				"<svg xmlns=\"http://www.w3.org/2000/svg\"><text>&b;</text></svg>";

			Assert.AreEqual(16 * 1024, ImageLimits.MaxSvgEntityCharacters);
			Assert.IsFalse(ImageLimits.IsAcceptableSvgStructure(Utf8(Laughs)));
			Assert.IsFalse(ImageLimits.IsAcceptableSvgStructure(Utf8("<svg><g></svg>")));
			Assert.IsFalse(ImageLimits.IsAcceptableSvgStructure(Utf8("<?xml version=\"1.0\"?>")));
			Assert.IsFalse(ImageLimits.IsAcceptableSvgStructure([]));
		}

		/// <summary>Makes the start of a JPEG picture: its start marker, an application segment, a fill byte, a frame header of a
		/// kind with a number of components, a Huffman table, and the first scan's header with a number of components.</summary>
		private static byte[] Jpeg(byte FrameMarker, int FrameComponents = 3, int ScanComponents = 3)
		{
			List<byte> Data = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x04, 0x4A, 0x46, 0xFF];
			int FrameLength = 8 + 3 * FrameComponents;
			int ScanLength = 6 + 2 * ScanComponents;

			Data.AddRange([0xFF, FrameMarker, (byte)(FrameLength >> 8), (byte)FrameLength, 0x08, 0x00, 0x10, 0x00, 0x10, (byte)FrameComponents]);
			for (int i = 0; i < FrameComponents; i++)
				Data.AddRange([(byte)(i + 1), 0x11, 0x00]);

			Data.AddRange([0xFF, 0xC4, 0x00, 0x03, 0x00]);
			Data.AddRange([0xFF, 0xDA, (byte)(ScanLength >> 8), (byte)ScanLength, (byte)ScanComponents]);
			for (int i = 0; i < ScanComponents; i++)
				Data.AddRange([(byte)(i + 1), 0x00]);

			Data.AddRange([0x00, 0x3F, 0x00]);
			return [.. Data];
		}

		/// <summary>Makes a use of the group with the ID a, nested in groups so it is at a depth.</summary>
		private static string UseAtDepth(int Depth)
		{
			return string.Concat(Enumerable.Repeat("<g>", Depth - 1)) + "<use href=\"#a\"/>" + string.Concat(Enumerable.Repeat("</g>", Depth - 1));
		}

		/// <summary>Makes the start of a WebP picture with its first chunk of a kind, such as "VP8 ".</summary>
		private static byte[] WebP(string Chunk)
		{
			return [.. Encoding.ASCII.GetBytes("RIFF"), 0x24, 0, 0, 0, .. Encoding.ASCII.GetBytes("WEBP" + Chunk), 0x10, 0, 0, 0];
		}

		/// <summary>Encodes text as UTF-8.</summary>
		private static byte[] Utf8(string Text)
		{
			return Encoding.UTF8.GetBytes(Text);
		}

		/// <summary>Makes an SVG document with some content.</summary>
		private static string Svg(string Content)
		{
			return "<svg xmlns=\"http://www.w3.org/2000/svg\">" + Content + "</svg>";
		}

		/// <summary>Makes an SVG document whose deepest group is nested a number of levels under the root.</summary>
		private static string NestedGroups(int Depth)
		{
			return Svg(string.Concat(Enumerable.Repeat("<g>", Depth)) + string.Concat(Enumerable.Repeat("</g>", Depth)));
		}

		/// <summary>Makes an SVG document with a number of copies of an element under the root.</summary>
		private static string Siblings(string Element, int Count)
		{
			return Svg(string.Concat(Enumerable.Repeat(Element, Count)));
		}
	}
}
