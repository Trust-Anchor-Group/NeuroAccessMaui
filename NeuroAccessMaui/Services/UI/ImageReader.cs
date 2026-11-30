using NeuroAccessMaui.UI.Controls.Kit;
using SkiaSharp;

namespace NeuroAccessMaui.Services.UI
{
	/// <summary>
	/// Reads PNG, JPEG, GIF and WebP pictures from outside into small pictures, within the limits of
	/// <see cref="ImageLimits"/>, and one at a time across the app, so the memory a large picture takes stays bounded.
	/// </summary>
	/// <remarks>
	/// The payment logos and the pictures inside XML are read here. A picture's size is read from its header first, and
	/// one with too many pixels is refused before its pixels are read. It is read at the smallest size its format allows
	/// that is still at least the size asked for, and never at more than <see cref="ImageLimits.MaxReadPixels"/> pixels.
	/// </remarks>
	public static class ImageReader
	{
		/// <summary>
		/// Lets one picture be read at a time across the app.
		/// </summary>
		private static readonly SemaphoreSlim readGate = new(1, 1);

		/// <summary>
		/// Runs the reading of a picture off the main thread, once no other picture is being read.
		/// </summary>
		/// <typeparam name="T">What the reading gives.</typeparam>
		/// <param name="Read">Reads the picture.</param>
		/// <returns>What the reading gave.</returns>
		public static async Task<T> RunAsync<T>(Func<T> Read)
		{
			await readGate.WaitAsync();
			try
			{
				return await Task.Run(Read);
			}
			finally
			{
				readGate.Release();
			}
		}

		/// <summary>
		/// Reads a PNG, JPEG, GIF or WebP picture into a smaller picture of the size <paramref name="Fit"/> gives for it,
		/// turned upright as its camera orientation says. The picture is refused when it has too many pixels, before its
		/// pixels are read. Call it inside <see cref="RunAsync{T}"/>.
		/// </summary>
		/// <param name="Data">The encoded picture.</param>
		/// <param name="Fit">Gives the size of the smaller picture from the picture's own width and height, upright, or zeros
		/// to refuse it.</param>
		/// <returns>The smaller picture, with premultiplied red, green, blue and alpha, or null when the picture is refused or
		/// can't be read; and the picture's own width and height, upright, or zeros when its header can't be read.</returns>
		public static (SKBitmap? Picture, int Width, int Height) ReadFitted(byte[] Data, Func<int, int, (int Width, int Height)> Fit)
		{
			using SKData Encoded = SKData.CreateCopy(Data);
			using SKCodec? Codec = SKCodec.Create(Encoded);

			if (Codec is null)
				return (null, 0, 0);

			SKImageInfo Info = Codec.Info;
			SKEncodedOrigin Origin = Codec.EncodedOrigin;
			bool Turned = TurnsQuarter(Origin);
			int UprightWidth = Turned ? Info.Height : Info.Width;
			int UprightHeight = Turned ? Info.Width : Info.Height;

			if (!ImageLimits.IsAcceptableSourcePixels(Info.Width, Info.Height, ImageLimits.ReadsScaled(Data)))
				return (null, UprightWidth, UprightHeight);

			(int Width, int Height) = Fit(UprightWidth, UprightHeight);
			if (Width <= 0 || Height <= 0)
				return (null, UprightWidth, UprightHeight);

			// The size the picture is drawn at, as it is stored, before it is turned upright.
			int StoredWidth = Turned ? Height : Width;
			int StoredHeight = Turned ? Width : Height;
			SKSizeI ReadSize = ReadSizeFor(Codec, StoredWidth, StoredHeight);
			SKBitmap? Decoded = null;

			if (ImageLimits.IsAcceptableReadPixels(ReadSize.Width, ReadSize.Height))
				Decoded = SKBitmap.Decode(Codec, WithPixels(Info.WithSize(ReadSize.Width, ReadSize.Height)));

			// A format that can't be read at a smaller size is read at full size, when that is within the limit.
			if (Decoded is null && ImageLimits.IsAcceptableReadPixels(Info.Width, Info.Height))
				Decoded = SKBitmap.Decode(Codec, WithPixels(Info));

			if (Decoded is null)
				return (null, UprightWidth, UprightHeight);

			using (Decoded)
			{
				// An immutable bitmap lends its pixels to the image instead of copying them.
				Decoded.SetImmutable();

				using SKImage Source = SKImage.FromBitmap(Decoded);
				SKBitmap Picture = NewPicture(Width, Height);

				using (SKCanvas Canvas = new(Picture))
				{
					Canvas.Clear(SKColors.Transparent);
					TurnUpright(Canvas, Origin, Width, Height);

					// Mipmaps keep a large reduction smooth.
					Canvas.DrawImage(Source, SKRect.Create(0, 0, Decoded.Width, Decoded.Height),
						SKRect.Create(0, 0, StoredWidth, StoredHeight), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
				}

				return (Picture, UprightWidth, UprightHeight);
			}
		}

		/// <summary>
		/// Finds the smallest size the format can read a picture at that is still at least a size, as some formats, such as
		/// JPEG, only read at some scales.
		/// </summary>
		/// <param name="Codec">The picture's decoder.</param>
		/// <param name="Width">The width needed.</param>
		/// <param name="Height">The height needed.</param>
		/// <returns>The size to read at, at most the picture's own size.</returns>
		private static SKSizeI ReadSizeFor(SKCodec Codec, int Width, int Height)
		{
			SKImageInfo Info = Codec.Info;
			float Scale = Math.Min(1f, Math.Max((float)Width / Info.Width, (float)Height / Info.Height));
			SKSizeI Size = Codec.GetScaledDimensions(Scale);

			// JPEG rounds to the nearest eighth, which can be smaller than asked for.
			while ((Size.Width < Width || Size.Height < Height) && Scale < 1f)
			{
				Scale = Math.Min(1f, Scale + 0.125f);
				Size = Codec.GetScaledDimensions(Scale);
			}

			return Size;
		}

		/// <summary>
		/// Checks if a camera orientation turns a picture a quarter, so its width and height swap when it is upright.
		/// </summary>
		/// <param name="Origin">The orientation.</param>
		/// <returns>If the sides swap.</returns>
		private static bool TurnsQuarter(SKEncodedOrigin Origin)
		{
			return Origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or
				SKEncodedOrigin.LeftBottom;
		}

		/// <summary>
		/// Sets a canvas up so a picture drawn as it is stored comes out upright, as its camera orientation says.
		/// </summary>
		/// <param name="Canvas">The canvas of the upright picture.</param>
		/// <param name="Origin">The picture's camera orientation.</param>
		/// <param name="Width">The upright picture's width.</param>
		/// <param name="Height">The upright picture's height.</param>
		private static void TurnUpright(SKCanvas Canvas, SKEncodedOrigin Origin, int Width, int Height)
		{
			switch (Origin)
			{
				case SKEncodedOrigin.TopRight:
					Canvas.Translate(Width, 0);
					Canvas.Scale(-1, 1);
					break;

				case SKEncodedOrigin.BottomRight:
					Canvas.Translate(Width, Height);
					Canvas.RotateDegrees(180);
					break;

				case SKEncodedOrigin.BottomLeft:
					Canvas.Translate(0, Height);
					Canvas.Scale(1, -1);
					break;

				case SKEncodedOrigin.LeftTop:
					Canvas.RotateDegrees(90);
					Canvas.Scale(1, -1);
					break;

				case SKEncodedOrigin.RightTop:
					Canvas.Translate(Width, 0);
					Canvas.RotateDegrees(90);
					break;

				case SKEncodedOrigin.RightBottom:
					Canvas.Translate(Width, Height);
					Canvas.RotateDegrees(90);
					Canvas.Scale(-1, 1);
					break;

				case SKEncodedOrigin.LeftBottom:
					Canvas.Translate(0, Height);
					Canvas.RotateDegrees(270);
					break;
			}
		}

		/// <summary>
		/// Makes an empty picture to draw in.
		/// </summary>
		/// <param name="Width">The width, in pixels.</param>
		/// <param name="Height">The height, in pixels.</param>
		/// <returns>The picture, with premultiplied red, green, blue and alpha.</returns>
		public static SKBitmap NewPicture(int Width, int Height)
		{
			return new SKBitmap(WithPixels(new SKImageInfo(Width, Height)));
		}

		/// <summary>
		/// Gives a picture's size premultiplied red, green, blue and alpha pixels, the form every picture is read into.
		/// </summary>
		/// <param name="Info">The picture's size and form.</param>
		/// <returns>The size with that form.</returns>
		private static SKImageInfo WithPixels(SKImageInfo Info)
		{
			return Info.WithColorType(SKColorType.Rgba8888).WithAlphaType(SKAlphaType.Premul);
		}
	}
}
