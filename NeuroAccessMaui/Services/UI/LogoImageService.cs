using NeuroAccessMaui.UI.Controls.Kit;
using SkiaSharp;
using Svg.Skia;
using SvgDocumentLoadOptions = Svg.SvgDocumentLoadOptions;
using SvgExternalResourcePolicy = Svg.SvgExternalResourcePolicy;
using SvgParameters = Svg.Model.SvgParameters;
using SvgProcessingMode = Svg.SvgProcessingMode;

namespace NeuroAccessMaui.Services.UI
{
	/// <summary>
	/// Loads logos from the web, reads each into a small picture, and picks the plate each logo stands out best on.
	/// </summary>
	/// <remarks>
	/// <para>
	/// A logo is downloaded with a limit on its bytes, recognised by its first bytes, and refused before it is read when it
	/// has too many pixels or an odd shape, or, for an SVG document, nests too deep or has too many elements (see
	/// <see cref="LogoLimits"/>). A PNG, JPEG, GIF or WebP image is read at the smallest size its format allows and drawn
	/// down to the picture's size; an SVG document is drawn without loading anything it refers to. Only the small PNG
	/// picture is kept and shown: the phone never reads the original image.
	/// </para>
	/// <para>
	/// Loads of the same address that overlap share one download, a few logos are downloaded and fewer read at a time, and
	/// the pictures are kept while the app runs within a limit (see <see cref="LogoMemory"/>). An address whose logo
	/// couldn't be loaded is not tried again for a while: long when the failure will last, such as a missing or broken
	/// logo, and briefly when it may pass, such as a timeout or a network error. The plate is picked by
	/// <see cref="LogoRules.PlateFor"/>.
	/// </para>
	/// </remarks>
	public sealed class LogoImageService : ILogoImageService
	{
		/// <summary>
		/// The most logos kept.
		/// </summary>
		private const int maxKeptLogos = 32;

		/// <summary>
		/// The most bytes of logos kept: 4 MiB.
		/// </summary>
		private const long maxKeptBytes = 4 * 1024 * 1024;

		/// <summary>
		/// The most logos downloaded at the same time.
		/// </summary>
		private const int maxParallelDownloads = 4;

		/// <summary>
		/// The most logos read at the same time.
		/// </summary>
		private const int maxParallelReads = 2;

		/// <summary>
		/// How long a logo may take to download.
		/// </summary>
		private static readonly TimeSpan fetchTimeout = TimeSpan.FromSeconds(30);

		/// <summary>
		/// The client logos are downloaded with. One is shared by the whole app, as HTTP clients are meant to be.
		/// </summary>
		private static readonly HttpClient httpClient = new() { Timeout = fetchTimeout };

		/// <summary>
		/// Lets only a few logos be downloaded at the same time, so their buffers stay small. One is shared by the whole app.
		/// </summary>
		private static readonly SemaphoreSlim downloadGate = new(maxParallelDownloads, maxParallelDownloads);

		/// <summary>
		/// Lets only a few logos be read at the same time, so their memory stays small. One is shared by the whole app.
		/// </summary>
		private static readonly SemaphoreSlim readGate = new(maxParallelReads, maxParallelReads);

		private readonly object synchObject = new();
		private readonly LogoMemory memory = new(maxKeptLogos, maxKeptBytes);
		private readonly Dictionary<string, Task<(LogoImage? Logo, bool IsLasting)>> loading = new(StringComparer.Ordinal);

		/// <inheritdoc/>
		public async Task<LogoImage?> LoadAsync(string Url)
		{
			if (!LogoRules.IsWebAddress(Url))
				return null;

			Task<(LogoImage? Logo, bool IsLasting)>? Load;

			lock (this.synchObject)
			{
				if (this.memory.TryGet(Url, out LogoImage? Known))
					return Known;

				if (this.memory.HasFailedRecently(Url, DateTime.UtcNow))
					return null;

				if (!this.loading.TryGetValue(Url, out Load))
				{
					Load = Task.Run(() => FetchAsync(Url));
					this.loading[Url] = Load;
				}
			}

			(LogoImage? Logo, bool IsLasting) = await Load;

			lock (this.synchObject)
			{
				if (this.loading.TryGetValue(Url, out Task<(LogoImage? Logo, bool IsLasting)>? Current) &&
					ReferenceEquals(Current, Load))
				{
					this.loading.Remove(Url);

					if (Logo is null)
					{
						TimeSpan Wait = IsLasting ? LogoLimits.LastingFailureWait : LogoLimits.PassingFailureWait;
						this.memory.RememberFailure(Url, DateTime.UtcNow, Wait);
					}
					else
						this.memory.Remember(Url, Logo);
				}
			}

			return Logo;
		}

		/// <summary>
		/// Downloads a logo and reads it into a small picture. It never throws: a logo that can't be downloaded or read
		/// gives null, with whether the failure will last.
		/// </summary>
		/// <remarks>
		/// A timeout, a network error or a server error may pass soon. A refusal by the server, a logo that is not an image
		/// or is out of bounds, and one that can't be read will last.
		/// </remarks>
		/// <param name="Url">The logo's web address.</param>
		/// <returns>The logo, or null and whether the failure will last.</returns>
		private static async Task<(LogoImage? Logo, bool IsLasting)> FetchAsync(string Url)
		{
			try
			{
				byte[]? Data;
				bool IsLasting;

				await downloadGate.WaitAsync();
				try
				{
					(Data, IsLasting) = await DownloadAsync(new Uri(Url));
				}
				catch (Exception Ex) when (Ex is HttpRequestException or OperationCanceledException or IOException)
				{
					ServiceRef.LogService.LogWarning("A logo couldn't be downloaded: " + Ex.Message);
					return (null, false);
				}
				finally
				{
					downloadGate.Release();
				}

				if (Data is null)
					return (null, IsLasting);

				LogoFormat Format = LogoRules.FormatOf(Data);
				if (Format == LogoFormat.Unknown)
					return (null, true);

				await readGate.WaitAsync();
				try
				{
					return (Format == LogoFormat.Svg ? ReadSvg(Data) : ReadImage(Data), true);
				}
				finally
				{
					readGate.Release();
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return (null, true);
			}
		}

		/// <summary>
		/// Downloads a logo, refusing one whose length is past <see cref="LogoLimits.MaxDownloadBytes"/> and stopping one
		/// that grows past it.
		/// </summary>
		/// <param name="Address">The logo's web address.</param>
		/// <returns>The bytes, or null when the server refused the logo or it was empty or too large, and whether such a
		/// failure will last: a server error may pass, the rest will last.</returns>
		private static async Task<(byte[]? Data, bool IsLasting)> DownloadAsync(Uri Address)
		{
			using CancellationTokenSource Deadline = new(fetchTimeout);
			using HttpResponseMessage Response = await httpClient.GetAsync(Address, HttpCompletionOption.ResponseHeadersRead,
				Deadline.Token);

			if (!Response.IsSuccessStatusCode)
				return (null, LogoLimits.IsLastingStatus((int)Response.StatusCode));

			if (!LogoLimits.IsAcceptableLength(Response.Content.Headers.ContentLength))
				return (null, true);

			using Stream Body = await Response.Content.ReadAsStreamAsync(Deadline.Token);
			byte[]? Data = await LogoLimits.ReadAtMostAsync(Body, LogoLimits.MaxDownloadBytes, Deadline.Token);

			if (Data is null || Data.Length == 0)
				return (null, true);

			return (Data, true);
		}

		/// <summary>
		/// Reads a PNG, JPEG, GIF or WebP image into a small picture. Its size is read from its header first, and an image
		/// with too many pixels or an odd shape is refused before its pixels are read. The image is read at the smallest
		/// size its format allows that is still at least the picture's size.
		/// </summary>
		/// <param name="Data">The encoded image.</param>
		/// <returns>The logo, or null when the image is refused or can't be read.</returns>
		private static LogoImage? ReadImage(byte[] Data)
		{
			using SKData Encoded = SKData.CreateCopy(Data);
			using SKCodec? Codec = SKCodec.Create(Encoded);

			if (Codec is null)
				return null;

			SKImageInfo Info = Codec.Info;
			if (!LogoLimits.IsAcceptablePixelCount(Info.Width, Info.Height))
				return null;

			(int Width, int Height) = LogoLimits.OutputSize(Info.Width, Info.Height, false);
			if (Width <= 0 || Height <= 0)
				return null;

			float Scale = Math.Min(1f, Math.Max((float)Width / Info.Width, (float)Height / Info.Height));
			SKSizeI ReadSize = Codec.GetScaledDimensions(Scale);
			SKImageInfo ReadInfo = Info.WithSize(ReadSize.Width, ReadSize.Height)
				.WithColorType(SKColorType.Rgba8888)
				.WithAlphaType(SKAlphaType.Premul);

			// A format that can't be read at a smaller size is read at full size, which the pixel limit keeps small enough.
			using SKBitmap? Decoded = SKBitmap.Decode(Codec, ReadInfo) ??
				SKBitmap.Decode(Codec, Info.WithColorType(SKColorType.Rgba8888).WithAlphaType(SKAlphaType.Premul));

			if (Decoded is null)
				return null;

			using SKImage Source = SKImage.FromBitmap(Decoded);
			using SKBitmap Picture = NewPicture(Width, Height);

			using (SKCanvas Canvas = new(Picture))
			{
				Canvas.Clear(SKColors.Transparent);
				// Mipmaps keep a large reduction smooth.
				Canvas.DrawImage(Source, SKRect.Create(0, 0, Decoded.Width, Decoded.Height), SKRect.Create(0, 0, Width, Height),
					new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
			}

			return ToLogo(Picture);
		}

		/// <summary>
		/// Draws an SVG logo into a small picture. Nothing the document refers to is loaded: no external images, styles,
		/// elements or entities. A document that is too large, nests too deep, has too many elements or <c>use</c>
		/// elements, has no size or has an odd shape is refused before it is drawn.
		/// </summary>
		/// <param name="Data">The SVG document.</param>
		/// <returns>The logo, or null when the document is refused or can't be drawn.</returns>
		private static LogoImage? ReadSvg(byte[] Data)
		{
			if (Data.Length > LogoLimits.MaxSvgBytes || !LogoLimits.IsAcceptableSvgStructure(Data))
				return null;

			using SKSvg Document = new();

			using (MemoryStream Input = new(Data))
			{
				Document.Load(Input, SecureSvgParameters());
			}

			SKPicture? Drawing = Document.Picture;
			if (Drawing is null)
				return null;

			SKRect Bounds = Drawing.CullRect;
			(int Width, int Height) = LogoLimits.OutputSize(Bounds.Width, Bounds.Height, true);
			if (Width <= 0 || Height <= 0)
				return null;

			using SKBitmap Picture = NewPicture(Width, Height);

			using (SKCanvas Canvas = new(Picture))
			{
				Canvas.Clear(SKColors.Transparent);
				Canvas.Scale(Width / Bounds.Width, Height / Bounds.Height);
				Canvas.Translate(-Bounds.Left, -Bounds.Top);
				Canvas.DrawPicture(Drawing);
			}

			return ToLogo(Picture);
		}

		/// <summary>
		/// The settings an SVG logo is loaded with: static drawing only, and nothing outside the document is loaded.
		/// </summary>
		/// <returns>The settings.</returns>
		private static SvgParameters SecureSvgParameters()
		{
			SvgDocumentLoadOptions Options = new()
			{
				ExternalResources = SvgExternalResourcePolicy.Disabled,
				ProcessingMode = SvgProcessingMode.SecureStatic
			};

			return new SvgParameters(null, null) { LoadOptions = Options };
		}

		/// <summary>
		/// Makes an empty picture to draw a logo in.
		/// </summary>
		/// <param name="Width">The width, in pixels.</param>
		/// <param name="Height">The height, in pixels.</param>
		/// <returns>The picture.</returns>
		private static SKBitmap NewPicture(int Width, int Height)
		{
			return new SKBitmap(new SKImageInfo(Width, Height, SKColorType.Rgba8888, SKAlphaType.Premul));
		}

		/// <summary>
		/// Picks a drawn picture's plate and encodes it as PNG, the only form of the logo that is kept and shown.
		/// </summary>
		/// <param name="Picture">The picture, with premultiplied red, green, blue and alpha.</param>
		/// <returns>The logo, or null when the picture can't be encoded.</returns>
		private static LogoImage? ToLogo(SKBitmap Picture)
		{
			LogoPlate Plate = LogoRules.PlateFor(Picture.GetPixelSpan(), Picture.Width, Picture.Height, Picture.RowBytes, true);

			using SKData? Png = Picture.Encode(SKEncodedImageFormat.Png, 100);
			if (Png is null)
				return null;

			return new LogoImage(Png.ToArray(), Picture.Width, Picture.Height, Plate);
		}
	}
}
