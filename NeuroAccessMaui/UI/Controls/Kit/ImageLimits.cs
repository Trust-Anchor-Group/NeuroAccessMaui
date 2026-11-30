using System.Xml;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The limits every picture the app reads from outside is held to, the payment logos from the web and the pictures
	/// inside XML alike: how large its file may be, how many pixels it may have and how many are read, and how complex an
	/// SVG document may be.
	/// </summary>
	/// <remarks>
	/// <para>
	/// A picture is refused before its pixels are read when its file or its number of pixels is out of bounds, so a hostile
	/// or broken picture can't make the phone run out of memory. Most pictures may have <see cref="MaxReadPixels"/> pixels.
	/// A baseline JPEG and a lossy WebP may have up to <see cref="MaxScaledSourcePixels"/>, as their decoders read them at a
	/// smaller scale a few rows at a time; they are always read at <see cref="MaxReadPixels"/> or fewer. A progressive JPEG
	/// and a lossless or extended WebP are held whole in memory while they are read, even at a smaller scale, so they keep
	/// the lower limit.
	/// </para>
	/// <para>
	/// An SVG document is refused when it nests too deep, has too many elements or <c>use</c> elements, draws too many
	/// elements or nests too deep once its <c>use</c> elements are counted with what they draw, or has a <c>marker</c>, so it
	/// can't overflow the stack of the SVG libraries or draw forever.
	/// </para>
	/// <para>
	/// The limits have no MAUI dependencies, so they can be tested on their own.
	/// </para>
	/// </remarks>
	public static class ImageLimits
	{
		/// <summary>
		/// The most bytes a picture's file may have, downloaded or decoded from base64: 10 MiB.
		/// </summary>
		public const int MaxFileBytes = 10 * 1024 * 1024;

		/// <summary>
		/// The most bytes an SVG document may have: 2 MiB.
		/// </summary>
		public const int MaxSvgBytes = 2 * 1024 * 1024;

		/// <summary>
		/// The most pixels a picture may have, and the most pixels any picture is read at: sixteen million, such as 4000 by
		/// 4000.
		/// </summary>
		public const long MaxReadPixels = 16_000_000;

		/// <summary>
		/// The most pixels a picture that is read at a smaller scale may have: sixty-four million, such as 8000 by 8000.
		/// </summary>
		public const long MaxScaledSourcePixels = 64_000_000;

		/// <summary>
		/// The deepest an element of an SVG document may be nested, counting the root element as 0.
		/// </summary>
		public const int MaxSvgDepth = 64;

		/// <summary>
		/// The most elements an SVG document may have.
		/// </summary>
		public const int MaxSvgElements = 20_000;

		/// <summary>
		/// The most <c>use</c> elements an SVG document may have. Each draws other elements again.
		/// </summary>
		public const int MaxSvgUses = 256;

		/// <summary>
		/// The most elements an SVG document may draw, counting each <c>use</c> element with the elements it draws, and those
		/// with the elements their own <c>use</c> elements draw.
		/// </summary>
		public const int MaxSvgExpandedElements = 50_000;

		/// <summary>
		/// The most characters entities in an SVG document may expand to while its structure is checked: 16 KiB.
		/// </summary>
		public const int MaxSvgEntityCharacters = 16 * 1024;

		/// <summary>
		/// The namespace of the <c>xlink:href</c> attribute of older SVG documents.
		/// </summary>
		private const string xlinkNamespace = "http://www.w3.org/1999/xlink";

		/// <summary>
		/// Checks if a picture's file is small enough to be read.
		/// </summary>
		/// <param name="Bytes">The file's size, in bytes.</param>
		/// <returns>If the size is at least 0 and at most <see cref="MaxFileBytes"/>.</returns>
		public static bool IsAcceptableFileSize(long Bytes)
		{
			return Bytes >= 0 && Bytes <= MaxFileBytes;
		}

		/// <summary>
		/// Checks if a picture has few enough pixels to be read.
		/// </summary>
		/// <param name="Width">The width, in pixels, from the picture's header.</param>
		/// <param name="Height">The height, in pixels, from the picture's header.</param>
		/// <param name="ReadsScaled">If the picture is read at a smaller scale a few rows at a time, as
		/// <see cref="ReadsScaled(ReadOnlySpan{byte})"/> tells.</param>
		/// <returns>If both are above zero and the picture has at most <see cref="MaxScaledSourcePixels"/> pixels when it is
		/// read at a smaller scale, and at most <see cref="MaxReadPixels"/> otherwise.</returns>
		public static bool IsAcceptableSourcePixels(int Width, int Height, bool ReadsScaled)
		{
			return Width > 0 && Height > 0 && (long)Width * Height <= (ReadsScaled ? MaxScaledSourcePixels : MaxReadPixels);
		}

		/// <summary>
		/// Checks if a picture may be read at a size.
		/// </summary>
		/// <param name="Width">The width it is read at, in pixels.</param>
		/// <param name="Height">The height it is read at, in pixels.</param>
		/// <returns>If both are above zero and there are at most <see cref="MaxReadPixels"/> pixels.</returns>
		public static bool IsAcceptableReadPixels(int Width, int Height)
		{
			return Width > 0 && Height > 0 && (long)Width * Height <= MaxReadPixels;
		}

		/// <summary>
		/// Checks if a picture is read at a smaller scale a few rows at a time, without holding all of it in memory: a
		/// baseline JPEG, or a lossy WebP in the simple format.
		/// </summary>
		/// <remarks>
		/// A JPEG whose first scan doesn't hold every colour component, as in a progressive JPEG, keeps every coefficient of
		/// the whole picture while it is read, and a lossless WebP every pixel, so neither counts, whatever scale it is read
		/// at. An extended WebP, which may hold an alpha plane, an animation or a lossless picture, doesn't count either.
		/// </remarks>
		/// <param name="Data">The picture's bytes.</param>
		/// <returns>If it is read at a smaller scale.</returns>
		public static bool ReadsScaled(ReadOnlySpan<byte> Data)
		{
			return LogoRules.FormatOf(Data) switch
			{
				LogoFormat.Jpeg => IsSingleScanJpeg(Data),
				LogoFormat.WebP => Data.Length >= 16 && Data.Slice(12, 4).SequenceEqual("VP8 "u8),
				_ => false
			};
		}

		/// <summary>
		/// Checks if a JPEG picture is coded in one pass, top to bottom: its frame header is a baseline or extended sequential
		/// one, and its first scan holds every colour component of the frame, so the decoder never keeps the whole picture.
		/// </summary>
		/// <param name="Data">The JPEG picture's bytes.</param>
		/// <returns>If the first frame header is a sequential one, and the first scan after it has as many components.</returns>
		public static bool IsSingleScanJpeg(ReadOnlySpan<byte> Data)
		{
			if (Data.Length < 4 || Data[0] != 0xFF || Data[1] != 0xD8)
				return false;

			int i = 2;
			int FrameComponents = 0;

			while (i + 1 < Data.Length)
			{
				if (Data[i] != 0xFF)
					return false;

				byte Marker = Data[i + 1];

				// Fill bytes, and markers that stand alone without a length.
				if (Marker == 0xFF)
				{
					i++;
					continue;
				}

				if (Marker is 0x01 or 0xD8 or (>= 0xD0 and <= 0xD7))
				{
					i += 2;
					continue;
				}

				if (i + 4 >= Data.Length)
					return false;

				// The first scan: its number of components follows its length.
				if (Marker == 0xDA)
					return FrameComponents > 0 && Data[i + 4] == FrameComponents;

				// A baseline or extended sequential frame, with Huffman coding: its number of components follows its length,
				// precision, height and width.
				if (Marker is 0xC0 or 0xC1)
				{
					if (FrameComponents > 0 || i + 9 >= Data.Length)
						return false;

					FrameComponents = Data[i + 9];
				}
				else if (Marker is (>= 0xC2 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC) or 0xD9)
				{
					// Every other frame header, or the picture's end before its first scan.
					return false;
				}

				int Length = (Data[i + 2] << 8) | Data[i + 3];
				if (Length < 2)
					return false;

				i += 2 + Length;
			}

			return false;
		}

		/// <summary>
		/// Checks the structure of an SVG document before it is drawn, as the SVG libraries have no limits of their own: it
		/// may nest at most <see cref="MaxSvgDepth"/> deep and have at most <see cref="MaxSvgElements"/> elements, of which at
		/// most <see cref="MaxSvgUses"/> are <c>use</c> elements, and once each <c>use</c> element is counted with what it
		/// draws, it may draw at most <see cref="MaxSvgExpandedElements"/> elements, nested at most
		/// <see cref="MaxSvgDepth"/> deep. A <c>use</c> element that draws itself is refused, and so is a document with a
		/// <c>marker</c>, which is drawn again at every corner of every path that uses it.
		/// </summary>
		/// <remarks>
		/// The document is read as a stream, so a deep or long one is refused as soon as it passes a limit. Its document type
		/// is skipped and nothing outside the document is loaded, so a document that relies on entities it declares, or isn't
		/// well-formed XML, is refused too. A <c>use</c> element that refers to something outside the document counts as
		/// itself only, as it is never loaded.
		/// </remarks>
		/// <param name="Data">The SVG document.</param>
		/// <returns>If the document is well-formed, has at least one element, and is within the limits.</returns>
		public static bool IsAcceptableSvgStructure(byte[] Data)
		{
			XmlReaderSettings Settings = new()
			{
				DtdProcessing = DtdProcessing.Ignore,
				XmlResolver = null,
				MaxCharactersFromEntities = MaxSvgEntityCharacters,
				IgnoreComments = true,
				IgnoreProcessingInstructions = true,
				IgnoreWhitespace = true
			};

			List<int> Parents = [];
			List<int> Depths = [];
			List<string?> Targets = [];
			Dictionary<string, int> Ids = new(StringComparer.Ordinal);
			Stack<int> Open = new();
			int UseCount = 0;

			try
			{
				using MemoryStream Input = new(Data, false);
				using XmlReader Reader = XmlReader.Create(Input, Settings);

				while (Reader.Read())
				{
					if (Reader.NodeType != XmlNodeType.Element)
						continue;

					int Index = Parents.Count;
					if (Reader.Depth > MaxSvgDepth || Index >= MaxSvgElements ||
						string.Equals(Reader.LocalName, "marker", StringComparison.OrdinalIgnoreCase))
					{
						return false;
					}

					while (Open.Count > Reader.Depth)
						Open.Pop();

					Parents.Add(Open.Count > 0 ? Open.Peek() : -1);
					Depths.Add(Reader.Depth);

					string? Id = Reader.GetAttribute("id");
					if (!string.IsNullOrEmpty(Id))
						Ids.TryAdd(Id, Index);

					string? Target = null;

					if (string.Equals(Reader.LocalName, "use", StringComparison.OrdinalIgnoreCase))
					{
						UseCount++;
						if (UseCount > MaxSvgUses)
							return false;

						string? Reference = Reader.GetAttribute("href") ?? Reader.GetAttribute("href", xlinkNamespace);
						Target = Reference is not null && Reference.StartsWith('#') ? Reference[1..] : string.Empty;
					}

					Targets.Add(Target);

					if (!Reader.IsEmptyElement)
						Open.Push(Index);
				}
			}
			catch (XmlException)
			{
				return false;
			}

			if (Parents.Count == 0)
				return false;

			(long Count, int Depth) = Expanded(Parents, Depths, Targets, Ids);
			return Count <= MaxSvgExpandedElements && Depth <= MaxSvgDepth;
		}

		/// <summary>
		/// Counts the elements an SVG document draws, each element once and each <c>use</c> element again with every element
		/// it draws, and how deep they nest once each <c>use</c> element holds what it draws.
		/// </summary>
		/// <param name="Parents">The parent of each element, in document order, or -1 for the root.</param>
		/// <param name="Depths">The depth of each element, counting the root as 0.</param>
		/// <param name="Targets">The ID each <c>use</c> element refers to, an empty string for one that refers to nothing
		/// in the document, and null for other elements.</param>
		/// <param name="Ids">The element of each ID.</param>
		/// <returns>The count and the depth, or more than <see cref="MaxSvgExpandedElements"/> and
		/// <see cref="MaxSvgDepth"/> when they pass those limits or a <c>use</c> element draws itself.</returns>
		private static (long Count, int Depth) Expanded(List<int> Parents, List<int> Depths, List<string?> Targets,
			Dictionary<string, int> Ids)
		{
			const long TooMany = MaxSvgExpandedElements + 1L;
			const int TooDeep = MaxSvgDepth + 1;

			// Elements come in document order, so the elements inside an element follow it, and what is known of an element
			// and the elements inside it is known before its parent's: how many they are, and the depth of the deepest.
			int[] Own = new int[Parents.Count];
			int[] Deepest = [.. Depths];

			for (int i = Parents.Count - 1; i >= 0; i--)
			{
				Own[i]++;

				if (Parents[i] >= 0)
				{
					Own[Parents[i]] += Own[i];
					Deepest[Parents[i]] = Math.Max(Deepest[Parents[i]], Deepest[i]);
				}
			}

			List<int> Uses = [];
			for (int i = 0; i < Targets.Count; i++)
			{
				if (Targets[i] is not null)
					Uses.Add(i);
			}

			Dictionary<int, (long Count, int Height)> Known = [];
			HashSet<int> Counting = [];

			// Counts what an element draws: itself, the elements inside it, and what each use element inside it draws, and
			// how far below the element they nest. A use element that draws an element it is inside of would draw forever.
			(long Count, int Height) Measure(int Element)
			{
				if (Known.TryGetValue(Element, out (long Count, int Height) Done))
					return Done;

				if (!Counting.Add(Element))
					return (TooMany, TooDeep);

				long Total = Own[Element];
				int Height = Deepest[Element] - Depths[Element];
				int End = Element + Own[Element];

				foreach (int Use in Uses)
				{
					if (Use < Element || Use >= End || Total >= TooMany || Height >= TooDeep)
						continue;

					if (Ids.TryGetValue(Targets[Use]!, out int Target))
					{
						(long Count, int Below) = Measure(Target);
						Total = Math.Min(Total + Count, TooMany);
						Height = Math.Min(Math.Max(Height, Depths[Use] - Depths[Element] + 1 + Below), TooDeep);
					}
				}

				Counting.Remove(Element);
				Known[Element] = (Total, Height);

				return (Total, Height);
			}

			return Measure(0);
		}
	}
}
