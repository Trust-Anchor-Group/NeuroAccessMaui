using System.Xml;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The limits that keep a logo from the web small: how much is downloaded, which images are read, and how large the
	/// picture is that a <see cref="LogoStrip"/> shows.
	/// </summary>
	/// <remarks>
	/// <para>
	/// A logo is read into a small picture, at most <see cref="OutputMaxWidth"/> by <see cref="OutputMaxHeight"/> pixels,
	/// about three times the size it is drawn at, and only that picture is kept and shown. An image is refused before it is
	/// read when its download, its number of pixels or its shape is out of bounds, and an SVG document is refused when it
	/// nests too deep or has too many elements or <c>use</c> elements, so a hostile or broken logo can't make the phone run
	/// out of memory, overflow its stack or draw forever.
	/// </para>
	/// <para>
	/// A logo that can't be loaded is not tried again for a while: <see cref="LastingFailureWait"/> when the server or the
	/// logo itself is at fault, and <see cref="PassingFailureWait"/> when the network or the server's load may be.
	/// </para>
	/// <para>
	/// The limits have no MAUI dependencies, so they can be tested on their own.
	/// </para>
	/// </remarks>
	public static class LogoLimits
	{
		/// <summary>
		/// The most bytes downloaded for a logo: 2 MiB.
		/// </summary>
		public const int MaxDownloadBytes = 2 * 1024 * 1024;

		/// <summary>
		/// The most bytes an SVG logo may have: 512 KiB.
		/// </summary>
		public const int MaxSvgBytes = 512 * 1024;

		/// <summary>
		/// The most pixels an image may have to be read: four million, such as 2000 by 2000.
		/// </summary>
		public const long MaxSourcePixels = 4_000_000;

		/// <summary>
		/// How many times wider than high a logo may be.
		/// </summary>
		public const double MaxWidthRatio = 16;

		/// <summary>
		/// How many times higher than wide a logo may be.
		/// </summary>
		public const double MaxHeightRatio = 4;

		/// <summary>
		/// The height of the tallest picture made of a logo, in pixels: about three times its height in the strip.
		/// </summary>
		public const int OutputMaxHeight = 192;

		/// <summary>
		/// The width of the widest picture made of a logo, in pixels.
		/// </summary>
		public const int OutputMaxWidth = 1536;

		/// <summary>
		/// The deepest an element of an SVG logo may be nested, counting the root element as 0.
		/// </summary>
		public const int MaxSvgDepth = 32;

		/// <summary>
		/// The most elements an SVG logo may have.
		/// </summary>
		public const int MaxSvgElements = 4000;

		/// <summary>
		/// The most <c>use</c> elements an SVG logo may have. Each draws other elements again, so many of them can make a
		/// small document take forever to draw.
		/// </summary>
		public const int MaxSvgUses = 16;

		/// <summary>
		/// The size of each piece a download is read in.
		/// </summary>
		private const int readChunkBytes = 16 * 1024;

		/// <summary>
		/// The most characters entities in an SVG logo may expand to while its structure is checked.
		/// </summary>
		private const int maxSvgEntityCharacters = 1024;

		/// <summary>
		/// How long a logo is not tried again after a failure that will last: the server refused it, or the logo is not an
		/// image, is out of bounds or can't be read.
		/// </summary>
		public static readonly TimeSpan LastingFailureWait = TimeSpan.FromMinutes(10);

		/// <summary>
		/// How long a logo is not tried again after a failure that may pass soon: a timeout, a network error, or a server
		/// that is busy or failing.
		/// </summary>
		public static readonly TimeSpan PassingFailureWait = TimeSpan.FromSeconds(30);

		/// <summary>
		/// Checks if the length a web server gives for a logo is within <see cref="MaxDownloadBytes"/>.
		/// </summary>
		/// <param name="ContentLength">The length, in bytes, or null when the server doesn't give one. The download is then
		/// stopped if it grows past the limit.</param>
		/// <returns>If the logo may be downloaded.</returns>
		public static bool IsAcceptableLength(long? ContentLength)
		{
			return ContentLength is null || (ContentLength >= 0 && ContentLength <= MaxDownloadBytes);
		}

		/// <summary>
		/// Checks if an image has few enough pixels to be read.
		/// </summary>
		/// <param name="Width">The width, in pixels, from the image's header.</param>
		/// <param name="Height">The height, in pixels, from the image's header.</param>
		/// <returns>If both are above zero and the image has at most <see cref="MaxSourcePixels"/> pixels.</returns>
		public static bool IsAcceptablePixelCount(int Width, int Height)
		{
			return Width > 0 && Height > 0 && (long)Width * Height <= MaxSourcePixels;
		}

		/// <summary>
		/// Checks if a logo's shape can be shown: neither more than <see cref="MaxWidthRatio"/> times wider than high, nor
		/// more than <see cref="MaxHeightRatio"/> times higher than wide.
		/// </summary>
		/// <param name="Width">The width, in any unit.</param>
		/// <param name="Height">The height, in the same unit.</param>
		/// <returns>If both are finite and above zero, and the shape is within bounds.</returns>
		public static bool IsAcceptableShape(double Width, double Height)
		{
			// The comparisons are written so that a size that is not a number also counts as missing.
			if (!(Width > 0) || !(Height > 0) || double.IsInfinity(Width) || double.IsInfinity(Height))
				return false;

			return Width / Height <= MaxWidthRatio && Height / Width <= MaxHeightRatio;
		}

		/// <summary>
		/// Gets the size of the picture made of a logo: as large as fits in <see cref="OutputMaxWidth"/> by
		/// <see cref="OutputMaxHeight"/>, keeping the logo's shape.
		/// </summary>
		/// <param name="Width">The logo's width: pixels for an image, or the drawing's width for an SVG document.</param>
		/// <param name="Height">The logo's height, in the same unit.</param>
		/// <param name="MayEnlarge">If the logo may be drawn larger than it is, as an SVG drawing can without losing
		/// sharpness. An image is only ever made smaller.</param>
		/// <returns>The width and height in pixels, at least 1 each, or zeros when the shape is not acceptable.</returns>
		public static (int Width, int Height) OutputSize(double Width, double Height, bool MayEnlarge)
		{
			if (!IsAcceptableShape(Width, Height))
				return (0, 0);

			double Scale = Math.Min(OutputMaxHeight / Height, OutputMaxWidth / Width);
			if (!MayEnlarge)
				Scale = Math.Min(Scale, 1);

			int OutputWidth = Math.Clamp((int)Math.Round(Width * Scale), 1, OutputMaxWidth);
			int OutputHeight = Math.Clamp((int)Math.Round(Height * Scale), 1, OutputMaxHeight);

			return (OutputWidth, OutputHeight);
		}

		/// <summary>
		/// Checks if a web server's refusal of a logo will last, so the logo is left alone for
		/// <see cref="LastingFailureWait"/> rather than <see cref="PassingFailureWait"/>.
		/// </summary>
		/// <param name="StatusCode">The HTTP status code the server answered with.</param>
		/// <returns>If the status is a client error, such as 404 Not Found, other than 408 Request Timeout and 429 Too Many
		/// Requests. Server errors and those two pass.</returns>
		public static bool IsLastingStatus(int StatusCode)
		{
			return StatusCode is >= 400 and < 500 and not 408 and not 429;
		}

		/// <summary>
		/// Checks the structure of an SVG logo before it is drawn, as the SVG libraries have no limits of their own: it may
		/// nest at most <see cref="MaxSvgDepth"/> deep and have at most <see cref="MaxSvgElements"/> elements, of which at
		/// most <see cref="MaxSvgUses"/> are <c>use</c> elements.
		/// </summary>
		/// <remarks>
		/// The document is read as a stream, so a deep or long one is refused as soon as it passes a limit. Its document type
		/// is skipped and nothing outside the document is loaded, so a document that relies on entities it declares, or isn't
		/// well-formed XML, is refused too.
		/// </remarks>
		/// <param name="Data">The SVG document.</param>
		/// <returns>If the document is well-formed, has at least one element, and is within the limits.</returns>
		public static bool IsAcceptableSvgStructure(byte[] Data)
		{
			XmlReaderSettings Settings = new()
			{
				DtdProcessing = DtdProcessing.Ignore,
				XmlResolver = null,
				MaxCharactersFromEntities = maxSvgEntityCharacters,
				IgnoreComments = true,
				IgnoreProcessingInstructions = true,
				IgnoreWhitespace = true
			};

			int Elements = 0;
			int Uses = 0;

			try
			{
				using MemoryStream Input = new(Data, false);
				using XmlReader Reader = XmlReader.Create(Input, Settings);

				while (Reader.Read())
				{
					if (Reader.NodeType != XmlNodeType.Element)
						continue;

					Elements++;
					if (Reader.Depth > MaxSvgDepth || Elements > MaxSvgElements)
						return false;

					if (string.Equals(Reader.LocalName, "use", StringComparison.OrdinalIgnoreCase))
					{
						Uses++;
						if (Uses > MaxSvgUses)
							return false;
					}
				}
			}
			catch (XmlException)
			{
				return false;
			}

			return Elements > 0;
		}

		/// <summary>
		/// Reads a download to its end, unless it grows past a limit.
		/// </summary>
		/// <param name="Source">The download.</param>
		/// <param name="MaxBytes">The most bytes it may have.</param>
		/// <param name="Cancel">Stops the reading.</param>
		/// <returns>The bytes, or null when there are more than <paramref name="MaxBytes"/>. Reading stops as soon as the
		/// limit is passed.</returns>
		public static async Task<byte[]?> ReadAtMostAsync(Stream Source, int MaxBytes, CancellationToken Cancel)
		{
			using MemoryStream Collected = new();
			byte[] Chunk = new byte[readChunkBytes];
			int Read;

			while ((Read = await Source.ReadAsync(Chunk, Cancel)) > 0)
			{
				if (Collected.Length + Read > MaxBytes)
					return null;

				Collected.Write(Chunk, 0, Read);
			}

			return Collected.ToArray();
		}
	}
}
