namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The rules a <see cref="LogoStrip"/> follows to show a logo of any shape: which addresses it loads, what kind of image
	/// it has been sent, how big it draws the logo, and which plate the logo stands out best on.
	/// </summary>
	/// <remarks>
	/// The rules have no MAUI dependencies, so they can be tested on their own. <see cref="ImageLimits"/> and
	/// <see cref="LogoLimits"/> hold the limits that keep a logo small.
	/// </remarks>
	public static class LogoRules
	{
		/// <summary>
		/// The relative luminance above which a colour counts as light. At this luminance black and white give the same
		/// contrast, so a lighter colour stands out more on a dark plate, and a darker one on a light plate.
		/// </summary>
		public const double LightLuminance = 0.179;

		/// <summary>
		/// The relative luminance at or below which a logo's own background counts as black, about that of #303030. Only
		/// such a background is put on the dark plate; a white or coloured one goes on the light plate.
		/// </summary>
		public const double BlackLuminance = 0.03;

		/// <summary>
		/// The average opacity of a logo's outermost pixels from which the logo may have a background of its own.
		/// </summary>
		public const double OpaqueEdge = 0.9;

		/// <summary>
		/// The average opacity of all of a logo's pixels from which the logo may have a background of its own. A transparent
		/// logo with a thin frame along its edges stays below it.
		/// </summary>
		public const double OpaqueCoverage = 0.9;

		/// <summary>
		/// The smallest average opacity a logo must have for its tone to be told. Below it the logo is all but invisible.
		/// </summary>
		public const double MinimumCoverage = 0.01;

		/// <summary>
		/// The most pixels sampled along each side of a logo. Larger logos are sampled at an even step.
		/// </summary>
		private const int samplesPerSide = 64;

		/// <summary>
		/// The number of bytes of a pixel in RGBA order, one byte each for red, green, blue and alpha.
		/// </summary>
		private const int bytesPerPixel = 4;

		/// <summary>
		/// How far into an SVG document its <c>&lt;svg</c> element is looked for.
		/// </summary>
		private const int svgSniffBytes = 4096;

		/// <summary>
		/// Checks if a logo's address is a web address the strip can load: an absolute http or https address.
		/// </summary>
		/// <param name="Url">The address, or null.</param>
		/// <returns>If the address can be loaded.</returns>
		public static bool IsWebAddress(string? Url)
		{
			if (string.IsNullOrWhiteSpace(Url) || !Uri.TryCreate(Url, UriKind.Absolute, out Uri? Address))
				return false;

			return Address.Scheme == Uri.UriSchemeHttps || Address.Scheme == Uri.UriSchemeHttp;
		}

		/// <summary>
		/// Checks if a width and height describe a logo, so it can be sized before it loads.
		/// </summary>
		/// <param name="Width">The width, in pixels, or 0 when it is not known.</param>
		/// <param name="Height">The height, in pixels, or 0 when it is not known.</param>
		/// <returns>If both are above zero.</returns>
		public static bool HasSize(int Width, int Height)
		{
			return Width > 0 && Height > 0;
		}

		/// <summary>
		/// Fits a logo whole inside a box, keeping its shape: a wide logo fills the box's width up to its height, and a tall
		/// or square one fills the height. The logo is scaled up or down, never cropped or stretched.
		/// </summary>
		/// <param name="Width">The logo's width, in any unit.</param>
		/// <param name="Height">The logo's height, in the same unit.</param>
		/// <param name="MaxWidth">The box's width. It may be infinite when only the height limits the logo.</param>
		/// <param name="MaxHeight">The box's height.</param>
		/// <returns>The logo's width and height in the box, or zeros when a size is missing or not a number.</returns>
		public static (double Width, double Height) Fit(double Width, double Height, double MaxWidth, double MaxHeight)
		{
			// The comparisons are written so that a size that is not a number also counts as missing.
			if (!(Width > 0) || !(Height > 0) || !(MaxWidth > 0) || !(MaxHeight > 0))
				return (0, 0);

			double Scale = Math.Min(MaxWidth / Width, MaxHeight / Height);
			return (Width * Scale, Height * Scale);
		}

		/// <summary>
		/// Tells what kind of image a logo is from its first bytes, whatever its address or content type says.
		/// </summary>
		/// <remarks>
		/// PNG, JPEG, GIF and WebP images are told by their signatures. An SVG document is text that starts, after an optional
		/// byte order mark and white space, with an XML declaration, a comment, an SVG document type or the <c>&lt;svg</c>
		/// element itself, and has an <c>&lt;svg</c> element in its first few kilobytes.
		/// </remarks>
		/// <param name="Data">The logo's bytes, or their start.</param>
		/// <returns>The kind of image, or <see cref="LogoFormat.Unknown"/> for anything else, such as a web page.</returns>
		public static LogoFormat FormatOf(ReadOnlySpan<byte> Data)
		{
			if (Data.StartsWith(PngSignature))
				return LogoFormat.Png;

			if (Data.StartsWith(JpegSignature))
				return LogoFormat.Jpeg;

			if (Data.StartsWith("GIF87a"u8) || Data.StartsWith("GIF89a"u8))
				return LogoFormat.Gif;

			if (Data.Length >= 12 && Data.StartsWith("RIFF"u8) && Data.Slice(8, 4).SequenceEqual("WEBP"u8))
				return LogoFormat.WebP;

			return IsSvgText(Data) ? LogoFormat.Svg : LogoFormat.Unknown;
		}

		/// <summary>
		/// Picks the plate a logo stands out best on, from its pixels.
		/// </summary>
		/// <remarks>
		/// <para>
		/// Each pixel counts by its opacity, so transparent pixels don't count, and the plate is decided by what most of the
		/// logo is, not by its average colour, so a little white in a dark logo doesn't send it to the dark plate.
		/// </para>
		/// <para>
		/// A logo that is almost all opaque, out to its outermost pixels, has a background of its own. It gets the dark plate
		/// when most of its edge is black (see <see cref="BlackLuminance"/>), so the plate and the background merge, and
		/// the light plate otherwise, as a white or coloured background, such as a blue app tile, is meant to sit on light.
		/// Any other logo gets the plate of the opposite tone to most of its pixels: a mostly light logo, such as a white
		/// one, gets the dark plate, and a mostly dark or coloured logo the light plate. A logo that is all but invisible gets
		/// the neutral plate.
		/// </para>
		/// <para>
		/// Colours are compared by their relative luminance, from the sRGB values of the pixels, against
		/// <see cref="LightLuminance"/>.
		/// </para>
		/// </remarks>
		/// <param name="Rgba">The pixels, row by row, four bytes each in the order red, green, blue and alpha.</param>
		/// <param name="Width">The width, in pixels.</param>
		/// <param name="Height">The height, in pixels.</param>
		/// <param name="RowBytes">The number of bytes from the start of one row to the start of the next.</param>
		/// <param name="IsPremultiplied">If the colours are premultiplied by alpha, as in a bitmap that has been drawn on.</param>
		/// <returns>The plate, or <see cref="LogoPlate.Neutral"/> when the pixels don't describe a visible logo.</returns>
		public static LogoPlate PlateFor(ReadOnlySpan<byte> Rgba, int Width, int Height, int RowBytes,
			bool IsPremultiplied = false)
		{
			if (Width <= 0 || Height <= 0 || RowBytes < (long)Width * bytesPerPixel)
				return LogoPlate.Neutral;

			if (Rgba.Length < (long)RowBytes * (Height - 1) + (long)Width * bytesPerPixel)
				return LogoPlate.Neutral;

			int StepX = Math.Max(1, Width / samplesPerSide);
			int StepY = Math.Max(1, Height / samplesPerSide);
			int Samples = 0;
			int EdgeSamples = 0;
			double OpacitySum = 0;
			double LightOpacitySum = 0;
			double EdgeOpacitySum = 0;
			double EdgeBlackOpacitySum = 0;

			for (int y = 0; y < Height; y += StepY)
			{
				bool IsEdgeRow = y == 0 || y + StepY >= Height;

				for (int x = 0; x < Width; x += StepX)
				{
					int i = y * RowBytes + x * bytesPerPixel;
					byte Red = Rgba[i];
					byte Green = Rgba[i + 1];
					byte Blue = Rgba[i + 2];
					byte Alpha = Rgba[i + 3];

					if (IsPremultiplied)
					{
						Red = Unpremultiply(Red, Alpha);
						Green = Unpremultiply(Green, Alpha);
						Blue = Unpremultiply(Blue, Alpha);
					}

					double Opacity = Alpha / 255.0;
					double Luminance = RelativeLuminance(Red, Green, Blue);

					Samples++;
					OpacitySum += Opacity;

					if (Luminance > LightLuminance)
						LightOpacitySum += Opacity;

					if (IsEdgeRow || x == 0 || x + StepX >= Width)
					{
						EdgeSamples++;
						EdgeOpacitySum += Opacity;

						if (Luminance <= BlackLuminance)
							EdgeBlackOpacitySum += Opacity;
					}
				}
			}

			if (OpacitySum < Samples * MinimumCoverage)
				return LogoPlate.Neutral;

			bool HasOwnBackground = OpacitySum >= Samples * OpaqueCoverage && EdgeOpacitySum >= EdgeSamples * OpaqueEdge;
			if (HasOwnBackground)
				return EdgeBlackOpacitySum * 2 > EdgeOpacitySum ? LogoPlate.Dark : LogoPlate.Light;

			return LightOpacitySum * 2 > OpacitySum ? LogoPlate.Dark : LogoPlate.Light;
		}

		/// <summary>
		/// Gets the relative luminance of an sRGB colour, as WCAG defines it: 0 for black and 1 for white.
		/// </summary>
		/// <param name="Red">The red value.</param>
		/// <param name="Green">The green value.</param>
		/// <param name="Blue">The blue value.</param>
		/// <returns>The relative luminance.</returns>
		public static double RelativeLuminance(byte Red, byte Green, byte Blue)
		{
			return 0.2126 * Linear(Red) + 0.7152 * Linear(Green) + 0.0722 * Linear(Blue);
		}

		/// <summary>
		/// The first bytes of a PNG image.
		/// </summary>
		private static ReadOnlySpan<byte> PngSignature => new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

		/// <summary>
		/// The first bytes of a JPEG image.
		/// </summary>
		private static ReadOnlySpan<byte> JpegSignature => new byte[] { 0xFF, 0xD8, 0xFF };

		/// <summary>
		/// The byte order mark UTF-8 text may start with.
		/// </summary>
		private static ReadOnlySpan<byte> Utf8ByteOrderMark => new byte[] { 0xEF, 0xBB, 0xBF };

		/// <summary>
		/// Checks if bytes are the text of an SVG document.
		/// </summary>
		/// <param name="Data">The bytes.</param>
		/// <returns>If they start like an SVG document and have an <c>&lt;svg</c> element near the start.</returns>
		private static bool IsSvgText(ReadOnlySpan<byte> Data)
		{
			ReadOnlySpan<byte> Text = Data.StartsWith(Utf8ByteOrderMark) ? Data[Utf8ByteOrderMark.Length..] : Data;

			int Start = 0;
			while (Start < Text.Length && Text[Start] is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n')
				Start++;

			Text = Text[Start..];

			bool StartsLikeSvg = StartsWithIgnoringCase(Text, "<svg"u8) || StartsWithIgnoringCase(Text, "<?xml"u8) ||
				StartsWithIgnoringCase(Text, "<!--"u8) || StartsWithIgnoringCase(Text, "<!doctype svg"u8);

			if (!StartsLikeSvg)
				return false;

			ReadOnlySpan<byte> Head = Text[..Math.Min(Text.Length, svgSniffBytes)];

			for (int i = 0; i + 4 <= Head.Length; i++)
			{
				if (StartsWithIgnoringCase(Head[i..], "<svg"u8))
					return true;
			}

			return false;
		}

		/// <summary>
		/// Checks if bytes start with ASCII text, ignoring the case of letters.
		/// </summary>
		/// <param name="Data">The bytes.</param>
		/// <param name="Prefix">The text, in lower case.</param>
		/// <returns>If the bytes start with the text.</returns>
		private static bool StartsWithIgnoringCase(ReadOnlySpan<byte> Data, ReadOnlySpan<byte> Prefix)
		{
			if (Data.Length < Prefix.Length)
				return false;

			for (int i = 0; i < Prefix.Length; i++)
			{
				byte Value = Data[i];
				if (Value is >= (byte)'A' and <= (byte)'Z')
					Value = (byte)(Value + ('a' - 'A'));

				if (Value != Prefix[i])
					return false;
			}

			return true;
		}

		/// <summary>
		/// Turns a colour channel premultiplied by alpha back into its own value.
		/// </summary>
		/// <param name="Channel">The premultiplied value.</param>
		/// <param name="Alpha">The alpha value.</param>
		/// <returns>The channel's value.</returns>
		private static byte Unpremultiply(byte Channel, byte Alpha)
		{
			if (Alpha == 0)
				return 0;

			return (byte)Math.Min(255, Channel * 255 / Alpha);
		}

		/// <summary>
		/// Turns an sRGB channel value into linear light.
		/// </summary>
		/// <param name="Channel">The channel value.</param>
		/// <returns>The linear value, from 0 to 1.</returns>
		private static double Linear(byte Channel)
		{
			double Value = Channel / 255.0;
			return Value <= 0.04045 ? Value / 12.92 : Math.Pow((Value + 0.055) / 1.055, 2.4);
		}
	}
}
