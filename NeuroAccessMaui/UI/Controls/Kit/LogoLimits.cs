namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The limits that keep a logo from the web small: how long its download may take, which logos are shown, how large the
	/// picture is that a <see cref="LogoStrip"/> shows, and how many pictures are kept.
	/// </summary>
	/// <remarks>
	/// <para>
	/// A logo is held to the limits every picture from outside is held to (see <see cref="ImageLimits"/>), and also to a
	/// shape: one that is too wide or too tall can't be shown in the strip. It is read into a small picture, at most
	/// <see cref="OutputMaxWidth"/> by <see cref="OutputMaxHeight"/> pixels, about three times the size it is drawn at, and
	/// only that picture is kept and shown.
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
		/// How many times wider than high a logo may be.
		/// </summary>
		public const double MaxWidthRatio = 32;

		/// <summary>
		/// How many times higher than wide a logo may be.
		/// </summary>
		public const double MaxHeightRatio = 8;

		/// <summary>
		/// The height of the tallest picture made of a logo, in pixels: about three times its height in the strip.
		/// </summary>
		public const int OutputMaxHeight = 192;

		/// <summary>
		/// The width of the widest picture made of a logo, in pixels.
		/// </summary>
		public const int OutputMaxWidth = 1536;

		/// <summary>
		/// The most logo pictures kept while the app runs.
		/// </summary>
		public const int MaxKeptLogos = 64;

		/// <summary>
		/// The most bytes of logo pictures kept while the app runs: 16 MiB.
		/// </summary>
		public const long MaxKeptBytes = 16 * 1024 * 1024;

		/// <summary>
		/// The size of each piece a download is read in.
		/// </summary>
		private const int readChunkBytes = 16 * 1024;

		/// <summary>
		/// How long a logo may take to download.
		/// </summary>
		public static readonly TimeSpan FetchTimeout = TimeSpan.FromSeconds(60);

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
		/// Checks if the length a web server gives for a logo is within <see cref="ImageLimits.MaxFileBytes"/>.
		/// </summary>
		/// <param name="ContentLength">The length, in bytes, or null when the server doesn't give one. The download is then
		/// stopped if it grows past the limit.</param>
		/// <returns>If the logo may be downloaded.</returns>
		public static bool IsAcceptableLength(long? ContentLength)
		{
			return ContentLength is null || ImageLimits.IsAcceptableFileSize(ContentLength.Value);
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
