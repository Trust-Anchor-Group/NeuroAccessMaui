using System.Globalization;
using System.Runtime.CompilerServices;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Controls.Xml.Model;

namespace NeuroAccessMaui.UnitTests.Xml
{
	/// <summary>Checks how the text of XML shows long values and long lines: which values fold and what their chips say, how
	/// lines are cut into rows without breaking characters apart, when a line is drawn without colours, and how pictures in
	/// base64 are told and described.</summary>
	[TestClass, TestCategory("Unit")]
	public sealed class XmlLongValueTests
	{
		/// <summary>Folds an element's text or an attribute's value over 1000 characters, without its quotes or the space
		/// around it, and leaves shorter values, element names and comments alone.</summary>
		[TestMethod]
		public void Test_01_Folds_Threshold()
		{
			string AtLimit = new('x', XmlFolds.MaxUnfoldedLength);
			string OverLimit = new('x', XmlFolds.MaxUnfoldedLength + 1);

			Assert.AreEqual(0, Folds("<a>" + AtLimit + "</a>").Count);

			XmlFold Text = Folds("  <a>" + OverLimit + "</a>").Single();
			Assert.AreEqual(5, Text.Start);
			Assert.AreEqual(OverLimit.Length, Text.Length);
			Assert.AreEqual(XmlFoldKind.Text, Text.Kind);
			Assert.AreEqual(OverLimit.Length, Text.Size);

			XmlFold Attribute = Folds("<a b=\"" + OverLimit + "\" c='" + OverLimit + "'/>")[0];
			Assert.AreEqual(6, Attribute.Start);
			Assert.AreEqual(OverLimit.Length, Attribute.Length);
			Assert.AreEqual(2, Folds("<a b=\"" + OverLimit + "\" c='" + OverLimit + "'/>").Count);

			XmlFold Spaced = Folds("    " + OverLimit + "   ").Single();
			Assert.AreEqual(4, Spaced.Start);
			Assert.AreEqual(OverLimit.Length, Spaced.Length);

			Assert.AreEqual(0, Folds("<!-- " + OverLimit + " -->").Count);
			Assert.AreEqual(0, Folds("<" + OverLimit + "/>").Count);
		}

		/// <summary>Writes "Image, 74 KB" for base64 that starts like a picture, "Binary data" for other base64, and the
		/// number of characters for text, with the sizes written as in the details.</summary>
		[TestMethod]
		public void Test_02_Folds_KindsAndChips()
		{
			CultureInfo Culture = CultureInfo.GetCultureInfo("en-GB");
			string Png = Base64Of(PngStart(), 76186);
			string Binary = Base64Of([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12], 76186);
			string Text = string.Concat(Enumerable.Repeat("words and more ", 100));

			XmlFold PngFold = Folds("<d>" + Png + "</d>").Single();
			XmlFold BinaryFold = Folds("<d>" + Binary + "</d>").Single();
			XmlFold TextFold = Folds("<d>" + Text.Trim() + "</d>").Single();

			Assert.AreEqual(XmlFoldKind.Picture, PngFold.Kind);
			Assert.AreEqual("Image, 74 KB", XmlFolds.Label(PngFold, English(), Culture));
			Assert.AreEqual(XmlFoldKind.Binary, BinaryFold.Kind);
			Assert.AreEqual("Binary data, 74 KB", XmlFolds.Label(BinaryFold, English(), Culture));
			Assert.AreEqual(XmlFoldKind.Text, TextFold.Kind);
			Assert.AreEqual("Text, 1,499 characters", XmlFolds.Label(TextFold, English(), Culture));
		}

		/// <summary>Tells a PNG, JPEG, GIF or WebP picture from the first bytes of its base64, refuses SVG and other data, and
		/// shows a picture in the details only within 10 MiB.</summary>
		[TestMethod]
		public void Test_03_Pictures_Detection()
		{
			Assert.AreEqual(LogoFormat.Png, XmlValueFormat.PictureFormat(Base64Of(PngStart(), 300)));
			Assert.AreEqual(LogoFormat.Jpeg, XmlValueFormat.PictureFormat(Base64Of([0xFF, 0xD8, 0xFF, 0xE0], 300)));
			Assert.AreEqual(LogoFormat.Gif, XmlValueFormat.PictureFormat(Base64Of("GIF89a"u8.ToArray(), 300)));
			Assert.AreEqual(LogoFormat.WebP, XmlValueFormat.PictureFormat(Base64Of([.. "RIFF"u8, 0, 0, 0, 0, .. "WEBPVP8 "u8], 300)));
			Assert.AreEqual(LogoFormat.Unknown, XmlValueFormat.PictureFormat(Base64Of("<svg xmlns=\"x\">"u8.ToArray(), 300)));
			Assert.AreEqual(LogoFormat.Unknown, XmlValueFormat.PictureFormat(Base64Of([1, 2, 3], 300)));
			Assert.AreEqual(LogoFormat.Unknown, XmlValueFormat.PictureFormat("iVBORw0K"));

			string Png = Base64Of(PngStart(), 300);
			Assert.IsTrue(XmlValueFormat.IsPicture(Png, ImageLimits.MaxFileBytes));
			Assert.IsFalse(XmlValueFormat.IsPicture(Png, ImageLimits.MaxFileBytes + 1L));

			(string Text, XmlValueKind Kind, _) = XmlValueFormat.Format(Png, English(), CultureInfo.GetCultureInfo("en-GB"), TimeZoneInfo.Utc);
			Assert.AreEqual(XmlValueKind.Picture, Kind);
			Assert.AreEqual("Binary data, 300 B", Text);
		}

		/// <summary>Reads a picture in the details as a value that knows its kind and where it is in the XML, and keeps other
		/// base64 as binary data.</summary>
		[TestMethod]
		public void Test_04_Pictures_InDetails()
		{
			string Png = Base64Of(PngStart(), 300);
			string Other = Base64Of([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12], 300);
			XmlLevel Root = Build("<r><photo>" + Png + "</photo><img src='" + Png + "' alt='x'/><blob>" + Other + "</blob></r>").Root!;

			XmlValue Photo = Root.Values.Single(Value => Value.Label == "Photo");
			Assert.AreEqual(XmlValueKind.Picture, Photo.Kind);
			Assert.AreEqual(LogoFormat.Png, Photo.PictureFormat);
			Assert.AreEqual("r/photo", Photo.PictureKey);
			Assert.AreEqual(Png, Photo.CopyText);

			XmlValue Source = Root.Parts.Single(Part => Part.Name == "Img").Target.Values.Single(Value => Value.Label == "Src");
			Assert.AreEqual(XmlValueKind.Picture, Source.Kind);
			Assert.AreEqual("r/img@src", Source.PictureKey);

			XmlValue Blob = Root.Values.Single(Value => Value.Label == "Blob");
			Assert.AreEqual(XmlValueKind.Binary, Blob.Kind);
			Assert.IsNull(Blob.PictureKey);
		}

		/// <summary>Fits a small picture inside its box in its own shape, never larger than it is, and describes it for screen
		/// readers.</summary>
		[TestMethod]
		public void Test_05_Pictures_FitAndDescribe()
		{
			Assert.AreEqual((128, 96), XmlPictures.Fit(400, 300, 192, 96));
			Assert.AreEqual((192, 5), XmlPictures.Fit(4000, 100, 192, 96));
			Assert.AreEqual((1, 96), XmlPictures.Fit(10, 1000, 192, 96));
			Assert.AreEqual((16, 16), XmlPictures.Fit(16, 16, 192, 96));
			Assert.AreEqual((0, 0), XmlPictures.Fit(0, 16, 192, 96));
			Assert.AreEqual((576, 288), XmlPictures.Fit(8000, 4000, 192 * XmlPictures.ReadScale, 96 * XmlPictures.ReadScale));

			Assert.AreEqual("Image, PNG, 400 by 300, 74 KB", XmlPictures.Describe("Image, {0}, {1} by {2}, {3}", LogoFormat.Png, 400, 300,
				76186, CultureInfo.GetCultureInfo("en-GB")));
			Assert.AreEqual("image/webp", XmlPictures.ContentType(LogoFormat.WebP));
			Assert.AreEqual("JPEG", XmlPictures.FormatName(LogoFormat.Jpeg));
		}

		/// <summary>Shows a folded value as its chip, and an open one between two chips that fold it again.</summary>
		[TestMethod]
		public void Test_06_Rows_PartsFoldedAndOpen()
		{
			string Value = new('A', 1200);
			string Line = "  <d>" + Value + "</d>";
			IReadOnlyList<XmlFold> LineFolds = Folds(Line);

			List<XmlLinePart> Folded = XmlLineRows.Parts(Line.Length, LineFolds, false);
			Assert.AreEqual(3, Folded.Count);
			Assert.IsTrue(Folded[1].IsChip);
			Assert.AreEqual(Line.Length - Value.Length, XmlLineRows.ShownLength(Folded));
			Assert.IsFalse(XmlLineRows.IsPlain(Folded));

			List<XmlLinePart> Open = XmlLineRows.Parts(Line.Length, LineFolds, true);
			Assert.AreEqual(5, Open.Count);
			Assert.IsTrue(Open[1].IsChip);
			Assert.AreEqual(5, Open[2].Start);
			Assert.AreEqual(Value.Length, Open[2].Length);
			Assert.IsTrue(Open[3].IsChip);
			Assert.AreEqual(5 + Value.Length, Open[4].Start);
			Assert.AreEqual(Line.Length, XmlLineRows.ShownLength(Open));
		}

		/// <summary>Cuts a long line into rows of 2000 characters by count, the last with what is left, covering every
		/// character once and keeping a folded value's chip on its row.</summary>
		[TestMethod]
		public void Test_07_Rows_SplitByCount()
		{
			string Line = new('A', 5000);
			List<List<XmlLinePart>> Rows = XmlLineRows.Split(Line, XmlLineRows.Parts(Line.Length, [], false));

			CollectionAssert.AreEqual(new[] { 2000, 2000, 1000 }, Rows.Select(Row => Row.Sum(Part => Part.Length)).ToArray());
			Assert.AreEqual(Line, string.Concat(Rows.SelectMany(Row => Row).Select(Part => Line.Substring(Part.Start, Part.Length))));

			string Short = "<a>" + new string('b', 100) + "</a>";
			Assert.AreEqual(1, XmlLineRows.Split(Short, XmlLineRows.Parts(Short.Length, [], false)).Count);
		}

		/// <summary>Never cuts a row inside a surrogate pair, an emoji with a skin tone, a family joined with zero-width joiners,
		/// a flag or a letter with a combining accent, wherever it falls.</summary>
		[TestMethod]
		public void Test_08_Rows_KeepSequencesWhole()
		{
			string[] Sequences = ["\U0001F600", "\U0001F44D\U0001F3FD", "\U0001F468\u200D\U0001F469\u200D\U0001F467", "\U0001F1F8\U0001F1EA",
				"e\u0301", "a\u0308\u0323"];

			foreach (string Sequence in Sequences)
			{
				for (int Before = XmlLineRows.MaxRowLength - Sequence.Length - 1; Before <= XmlLineRows.MaxRowLength; Before++)
				{
					string Line = new string('a', Before) + Sequence + new string('z', 3000);
					List<List<XmlLinePart>> Rows = XmlLineRows.Split(Line, XmlLineRows.Parts(Line.Length, [], false));
					List<int> Cuts = [.. Rows.Skip(1).Select(Row => Row[0].Start)];

					foreach (int Cut in Cuts)
					{
						Assert.IsTrue(Cut <= Before || Cut >= Before + Sequence.Length, $"{Before}: cut at {Cut} inside {Sequence}");
						Assert.IsTrue(Cut - (Cuts.IndexOf(Cut) == 0 ? 0 : Cuts[Cuts.IndexOf(Cut) - 1]) <= XmlLineRows.MaxRowLength);
					}

					Assert.AreEqual(Line, string.Concat(Rows.SelectMany(Row => Row).Select(Part => Line.Substring(Part.Start, Part.Length))));
				}
			}
		}

		/// <summary>Cuts one sequence that is longer than a whole row where the row is full, but never inside a surrogate
		/// pair.</summary>
		[TestMethod]
		public void Test_09_Rows_OverlongSequenceCut()
		{
			string Marks = "a" + new string('\u0301', 3000);
			List<List<XmlLinePart>> Rows = XmlLineRows.Split(Marks, XmlLineRows.Parts(Marks.Length, [], false));
			Assert.AreEqual(XmlLineRows.MaxRowLength, Rows[1][0].Start);

			string Pairs = new string('a', 1999) + "\U0001F600" + "b";
			int Cut = XmlLineRows.Split(Pairs, XmlLineRows.Parts(Pairs.Length, [], false))[1][0].Start;
			Assert.AreEqual(1999, Cut);

			// One sequence of combining marks outside the basic plane, longer than a row, whose row would end inside a pair.
			string Astral = "a" + string.Concat(Enumerable.Repeat("\U0001D167", 1000));
			List<List<XmlLinePart>> AstralRows = XmlLineRows.Split(Astral, XmlLineRows.Parts(Astral.Length, [], false));
			Assert.IsTrue(char.IsLowSurrogate(Astral[XmlLineRows.MaxRowLength]));
			Assert.AreEqual(XmlLineRows.MaxRowLength - 1, AstralRows[1][0].Start);
		}

		/// <summary>Draws a line with more than 2000 characters of text as plain text in one span per part, apart from search
		/// marks, and a shorter line in its colours.</summary>
		[TestMethod]
		public void Test_10_Colours_CutOffAt2000()
		{
			string Short = "<a b=\"c\">" + new string('d', 1980) + "</a>";
			string Long = "<a b=\"c\">" + new string('d', 1992) + "</a>";
			Assert.IsTrue(Short.Length <= XmlLineRows.MaxRowLength && Long.Length > XmlLineRows.MaxRowLength);

			Assert.IsFalse(XmlLineRows.IsPlain(XmlLineRows.Parts(Short.Length, [], false)));
			Assert.IsTrue(XmlLineRows.IsPlain(XmlLineRows.Parts(Long.Length, [], false)));

			IReadOnlyList<XmlTextToken> Colours = XmlSyntax.Colour([Long])[0];
			List<List<XmlLinePart>> Rows = XmlLineRows.Split(Long, XmlLineRows.Parts(Long.Length, [], false));
			List<XmlTextToken> Plain = XmlLineLayout.RowTokens(Long, Colours, Rows[0], true, false, [], Fold => string.Empty);
			Assert.AreEqual(1, Plain.Count);
			Assert.AreEqual(XmlTokenKind.Text, Plain[0].Kind);

			List<XmlTextToken> Marked = XmlLineLayout.RowTokens(Long, Colours, Rows[0], true, false,
				[new XmlTextRange(3, 1, XmlMarkKind.Current)], Fold => string.Empty);
			Assert.AreEqual(3, Marked.Count);
			Assert.AreEqual("b", Marked[1].Text);

			IReadOnlyList<XmlTextToken> ShortColours = XmlSyntax.Colour([Short])[0];
			List<XmlTextToken> Coloured = XmlLineLayout.RowTokens(Short, ShortColours, [XmlLinePart.Text(0, Short.Length)], false, false, [],
				Fold => string.Empty);
			Assert.IsTrue(Coloured.Select(Token => Token.Kind).Distinct().Count() > 1);
		}

		/// <summary>Marks a folded chip when the search matches inside its value, as the current match when the search is there,
		/// and keeps a chip whole when its row wraps.</summary>
		[TestMethod]
		public void Test_11_Chips_MarkedAndKeptWhole()
		{
			string Value = new string('A', 600) + "needle" + new string('A', 600);
			string Line = "<d>" + Value + "</d>";
			IReadOnlyList<XmlTextToken> Colours = XmlSyntax.Colour([Line])[0];
			IReadOnlyList<XmlFold> LineFolds = XmlFolds.Find(Line, Colours);
			List<XmlLinePart> Folded = XmlLineRows.Parts(Line.Length, LineFolds, false);
			XmlTextRange Match = new(3 + 600, 6, XmlMarkKind.Current);

			List<XmlTextToken> Tokens = XmlLineLayout.RowTokens(Line, Colours, Folded, false, false, [Match], Fold => "Text, 1,206 characters");
			XmlTextToken Chip = Tokens.Single(Token => Token.Kind == XmlTokenKind.Fold);
			Assert.AreEqual(XmlMarkKind.Current, Chip.Mark);
			Assert.AreEqual(XmlLineLayout.ChipSpace + "Text," + XmlLineLayout.ChipSpace + "1,206" + XmlLineLayout.ChipSpace + "characters" +
				XmlLineLayout.ChipSpace, Chip.Text);

			List<XmlTextToken> Open = XmlLineLayout.RowTokens(Line, Colours, XmlLineRows.Parts(Line.Length, LineFolds, true), true, true, [Match],
				Fold => "Show less");
			Assert.AreEqual(2, Open.Count(Token => Token.Kind == XmlTokenKind.Fold));
			Assert.IsTrue(Open.Where(Token => Token.Kind == XmlTokenKind.Fold).All(Token => Token.Mark == XmlMarkKind.None));
			Assert.AreEqual("needle", Open.Single(Token => Token.Mark == XmlMarkKind.Current).Text);

			// A chip that would be cut where the row is full goes whole to the next row.
			string Wide = "<data>" + Value + "</data>";
			IReadOnlyList<XmlTextToken> WideColours = XmlSyntax.Colour([Wide])[0];
			List<XmlTextToken> WideTokens = XmlLineLayout.RowTokens(Wide, WideColours,
				XmlLineRows.Parts(Wide.Length, XmlFolds.Find(Wide, WideColours), false), false, false, [], Fold => "Image, 1 KB");
			string[] Rows = string.Concat(XmlLineLayout.Layout(WideTokens, 17).Select(Token => Token.Text)).Split('\n');

			CollectionAssert.AreEqual(new[] { "<data>", "    " + WideTokens[1].Text, "    </data>" }, Rows);
		}

		/// <summary>Finds the row that shows a place in a line: the chip's row while its value is folded, and the row of the
		/// value's text once it is open; tells if a match is hidden in a folded value, and how far into a row a place is.</summary>
		[TestMethod]
		public void Test_12_Rows_FindPlace()
		{
			string Long = new('A', 4500);
			List<List<XmlLinePart>> Plain = XmlLineRows.Split(Long, XmlLineRows.Parts(Long.Length, [], false));

			Assert.AreEqual(0, XmlLineRows.RowOf(Plain, false, 0));
			Assert.AreEqual(1, XmlLineRows.RowOf(Plain, false, 2000));
			Assert.AreEqual(2, XmlLineRows.RowOf(Plain, false, 4499));
			Assert.AreEqual(0.5, XmlLineRows.PlaceInRow(Plain[1], 3000), 0.0001);
			Assert.AreEqual(0, XmlLineRows.PlaceInRow(Plain[1], 10));

			string Value = new string('b', 2500) + "needle" + new string('b', 2500);
			string Line = "<d>" + Value + "</d>";
			XmlFold Fold = Folds(Line).Single();
			XmlTextRange Match = new(3 + 2500, 6, XmlMarkKind.Current);

			Assert.IsTrue(XmlLineRows.Hides([Fold], false, Match));
			Assert.IsFalse(XmlLineRows.Hides([Fold], true, Match));
			Assert.IsFalse(XmlLineRows.Hides([Fold], false, new XmlTextRange(0, 2, XmlMarkKind.Match)));

			List<List<XmlLinePart>> Folded = XmlLineRows.Split(Line, XmlLineRows.Parts(Line.Length, [Fold], false));
			Assert.AreEqual(1, Folded.Count);
			Assert.AreEqual(0, XmlLineRows.RowOf(Folded, false, Match.Start));

			List<List<XmlLinePart>> Open = XmlLineRows.Split(Line, XmlLineRows.Parts(Line.Length, [Fold], true));
			int Row = XmlLineRows.RowOf(Open, true, Match.Start);
			Assert.AreEqual(1, Row);
			Assert.IsTrue(Open[Row].Any(Part => !Part.IsChip && Part.Start <= Match.Start && Match.Start < Part.End));
			Assert.IsTrue(Open[^1].Any(Part => Part.IsChip));
		}

		/// <summary>Folds the picture of the sample file into one chip that says "Image, 74 KB", splits it into rows of 2000
		/// characters once open, and still finds text inside it.</summary>
		[TestMethod]
		public void Test_13_Sample_LongPicture()
		{
			XmlDocumentModel Model = Build(File.ReadAllText(Sample("LongPicture.xml")));
			int Index = Model.ShownLines.ToList().FindIndex(Line => Line.Contains("<Data>", StringComparison.Ordinal));
			string Line = Model.ShownLines[Index];

			Assert.IsTrue(Line.Length > 100000);

			XmlFold Fold = XmlFolds.Find(Line, Model.Tokens[Index]).Single();
			Assert.AreEqual(XmlFoldKind.Picture, Fold.Kind);
			Assert.AreEqual("Image, 74 KB", XmlFolds.Label(Fold, English(), CultureInfo.GetCultureInfo("en-GB")));
			Assert.AreEqual(1, XmlLineRows.Split(Line, XmlLineRows.Parts(Line.Length, [Fold], false)).Count);

			List<List<XmlLinePart>> Open = XmlLineRows.Split(Line, XmlLineRows.Parts(Line.Length, [Fold], true));
			Assert.AreEqual((Line.Length + XmlLineRows.MaxRowLength - 1) / XmlLineRows.MaxRowLength, Open.Count);
			Assert.IsTrue(Open[0][1].IsChip);

			string Inside = Line.Substring(Fold.Start + 50000, 12);
			Assert.IsTrue(XmlSearch.FindLines(Model.ShownLines, Inside).Any(Match => Match.Line == Index + 1));

			XmlValue Data = Model.Root!.Values.Single(Value => Value.Label == "Data");
			Assert.AreEqual(XmlValueKind.Picture, Data.Kind);
			Assert.AreEqual("Attachment/Data", Data.PictureKey);
		}

		/// <summary>Folds the long text of the sample file, splits it and the long line of short pieces into plain rows that
		/// never break a sequence apart, and colours the short lines.</summary>
		[TestMethod]
		public void Test_14_Sample_LongText()
		{
			XmlDocumentModel Model = Build(File.ReadAllText(Sample("LongText.xml")));
			int TextIndex = Model.ShownLines.ToList().FindIndex(Line => Line.Contains("<Text>", StringComparison.Ordinal));
			int MixedIndex = Model.ShownLines.ToList().FindIndex(Line => Line.Contains("<Summary>", StringComparison.Ordinal));
			string Text = Model.ShownLines[TextIndex];
			string Mixed = Model.ShownLines[MixedIndex];

			XmlFold Fold = XmlFolds.Find(Text, Model.Tokens[TextIndex]).Single();
			Assert.AreEqual(XmlFoldKind.Text, Fold.Kind);

			List<XmlLinePart> Open = XmlLineRows.Parts(Text.Length, [Fold], true);
			Assert.IsTrue(XmlLineRows.IsPlain(Open));
			AssertWholeSequences(Text, XmlLineRows.Split(Text, Open));

			Assert.AreEqual(0, XmlFolds.Find(Mixed, Model.Tokens[MixedIndex]).Count);
			List<XmlLinePart> MixedParts = XmlLineRows.Parts(Mixed.Length, [], false);
			Assert.IsTrue(XmlLineRows.IsPlain(MixedParts));
			Assert.IsTrue(XmlLineRows.Split(Mixed, MixedParts).Count >= 3);

			int TitleIndex = Model.ShownLines.ToList().FindIndex(Line => Line.Contains("<Title>", StringComparison.Ordinal));
			Assert.IsFalse(XmlLineRows.IsPlain(XmlLineRows.Parts(Model.ShownLines[TitleIndex].Length, [], false)));
		}

		/// <summary>Shows base64 wrapped onto lines of the same length, as MIME and XML signatures write it, as binary data or a
		/// picture, and never takes text with spaces for base64.</summary>
		[TestMethod]
		public void Test_15_Base64_WrappedOntoLines()
		{
			string Png = Base64Of(PngStart(), 300);
			string Wrapped = string.Join(" ", Enumerable.Range(0, (Png.Length + 75) / 76).Select(i => Png.Substring(i * 76, Math.Min(76, Png.Length - i * 76))));

			Assert.IsTrue(XmlValueFormat.IsBinary(Wrapped, out string? Joined, out long Size));
			Assert.AreEqual(Png, Joined);
			Assert.AreEqual(300, Size);
			Assert.AreEqual(XmlValueKind.Picture, XmlValueFormat.Format(Wrapped, English(), CultureInfo.GetCultureInfo("en-GB"), TimeZoneInfo.Utc).Kind);

			XmlValue Photo = Build("<r><photo>\n" + Wrapped.Replace(" ", "\n", StringComparison.Ordinal) + "\n</photo></r>").Root!.Values.Single();
			Assert.AreEqual(XmlValueKind.Picture, Photo.Kind);
			Assert.AreEqual(LogoFormat.Png, Photo.PictureFormat);

			string Words = string.Join(" ", Enumerable.Repeat("Thisisalongwordbutnotlongenoughtobewrappedbase", 3));
			Assert.IsFalse(XmlValueFormat.IsBinary("Some text with ordinary words in it that runs on for quite a while", out _, out _));
			Assert.IsFalse(XmlValueFormat.IsBinary(Words + " x y", out _, out _));
			Assert.IsFalse(XmlValueFormat.IsBinary(Png[..76] + " " + Png[76..100] + " " + Png[100..176], out _, out _));
		}

		/// <summary>Checks that no row of a line starts inside a sequence of characters that belong together.</summary>
		private static void AssertWholeSequences(string Line, List<List<XmlLinePart>> Rows)
		{
			HashSet<int> Boundaries = [.. StringInfo.ParseCombiningCharacters(Line), Line.Length];

			foreach (List<XmlLinePart> Row in Rows.Skip(1))
			{
				XmlLinePart First = Row.First(Part => !Part.IsChip);
				Assert.IsTrue(Boundaries.Contains(First.Start), $"Row starts inside a sequence at {First.Start}.");
				Assert.IsTrue(Row.Sum(Part => Part.Length) <= XmlLineRows.MaxRowLength);
			}
		}

		/// <summary>Finds the long values of a line, from its colours.</summary>
		private static IReadOnlyList<XmlFold> Folds(string Line)
		{
			return XmlFolds.Find(Line, XmlSyntax.Colour([Line])[0]);
		}

		/// <summary>Gets the first bytes of a PNG picture: its signature and the start of its header.</summary>
		private static byte[] PngStart()
		{
			return [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R'];
		}

		/// <summary>Encodes data that starts with some bytes and is padded with others to a size, as base64.</summary>
		private static string Base64Of(byte[] Start, int Size)
		{
			byte[] Data = new byte[Size];
			Start.CopyTo(Data, 0);

			for (int i = Start.Length; i < Size; i++)
				Data[i] = (byte)(i * 31 + 7);

			return Convert.ToBase64String(Data);
		}

		/// <summary>Gets the path of a sample XML file next to this file.</summary>
		private static string Sample(string Name, [CallerFilePath] string Source = "")
		{
			return Path.Combine(Path.GetDirectoryName(Source)!, "Samples", Name);
		}

		/// <summary>Builds a model in English, in UTC.</summary>
		private static XmlDocumentModel Build(string Xml)
		{
			return XmlModelBuilder.Build(Xml, null, English(), CultureInfo.GetCultureInfo("en-GB"), TimeZoneInfo.Utc);
		}

		/// <summary>Gets the English words.</summary>
		private static XmlViewWording English()
		{
			return new XmlViewWording()
			{
				Yes = "Yes",
				No = "No",
				BinaryData = "Binary data, {0}",
				Picture = "Image, {0}",
				LongText = "Text, {0} characters",
				ItemOf = "{0} {1} of {2}",
				RoleCaption = "The {0}",
				WhenRoleSigns = "When {0} signs",
				Negative = "Negative",
				Year = "year",
				Years = "years",
				Month = "month",
				Months = "months",
				Day = "day",
				Days = "days",
				Hour = "hour",
				Hours = "hours",
				Minute = "minute",
				Minutes = "minutes",
				Second = "second",
				Seconds = "seconds"
			};
		}
	}
}
