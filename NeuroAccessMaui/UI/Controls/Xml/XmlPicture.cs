using System.Globalization;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Controls.Xml.Model;
using SkiaSharp;

namespace NeuroAccessMaui.UI.Controls.Xml
{
	/// <summary>
	/// The small picture the details of XML show for a value that holds a picture, read at about three times the size it
	/// is drawn at, with the plate it stands out best on and what screen readers say about it.
	/// </summary>
	public sealed class XmlPicture
	{
		private readonly byte[] png;
		private ImageSource? source;

		/// <summary>
		/// Creates a small picture.
		/// </summary>
		/// <param name="Png">The small picture, encoded as PNG.</param>
		/// <param name="Width">The picture's own width, in pixels.</param>
		/// <param name="Height">The picture's own height, in pixels.</param>
		/// <param name="Plate">The plate the picture stands out best on.</param>
		/// <param name="Spoken">What screen readers say about the picture, such as "Image, PNG, 400 by 300, 74 KB".</param>
		private XmlPicture(byte[] Png, int Width, int Height, LogoPlate Plate, string Spoken)
		{
			this.png = Png;
			this.Width = Width;
			this.Height = Height;
			this.Plate = Plate;
			this.Spoken = Spoken;
		}

		/// <summary>
		/// The picture's own width, in pixels.
		/// </summary>
		public int Width { get; }

		/// <summary>
		/// The picture's own height, in pixels.
		/// </summary>
		public int Height { get; }

		/// <summary>
		/// The plate the picture stands out best on.
		/// </summary>
		public LogoPlate Plate { get; }

		/// <summary>
		/// What screen readers say about the picture, such as "Image, PNG, 400 by 300, 74 KB".
		/// </summary>
		public string Spoken { get; }

		/// <summary>
		/// The small picture to draw. Each view that draws it reads it from the bytes again, so the source can be shared.
		/// </summary>
		public ImageSource Source => this.source ??= ImageSource.FromStream(() => new MemoryStream(this.png, false));

		/// <summary>
		/// Reads the small picture of a value off the main thread, one picture at a time across the app. It never throws.
		/// </summary>
		/// <param name="Value">The value, which holds a picture.</param>
		/// <param name="MaxWidth">The width of the box the picture is drawn in.</param>
		/// <param name="MaxHeight">The height of the box the picture is drawn in.</param>
		/// <param name="Template">What screen readers say, with the kind, the width, the height and the size as <c>{0}</c> to
		/// <c>{3}</c>.</param>
		/// <param name="Culture">The user's language and formats.</param>
		/// <returns>The small picture, or null when the picture is outside the limits of <see cref="ImageLimits"/> or can't
		/// be read.</returns>
		public static async Task<XmlPicture?> ReadAsync(XmlValue Value, int MaxWidth, int MaxHeight, string Template, CultureInfo Culture)
		{
			try
			{
				return await ImageReader.RunAsync(() => Read(Value, MaxWidth, MaxHeight, Template, Culture));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		/// <summary>
		/// Decodes a value's base64 and reads the picture in it into a small picture that fits
		/// <see cref="XmlPictures.ReadScale"/> times the box it is drawn in.
		/// </summary>
		/// <param name="Value">The value.</param>
		/// <param name="MaxWidth">The width of the box the picture is drawn in.</param>
		/// <param name="MaxHeight">The height of the box the picture is drawn in.</param>
		/// <param name="Template">What screen readers say.</param>
		/// <param name="Culture">The user's language and formats.</param>
		/// <returns>The small picture, or null when the picture is refused or can't be read.</returns>
		private static XmlPicture? Read(XmlValue Value, int MaxWidth, int MaxHeight, string Template, CultureInfo Culture)
		{
			byte[] Data = Convert.FromBase64String(Value.CopyText);
			if (!ImageLimits.IsAcceptableFileSize(Data.Length))
				return null;

			(SKBitmap? Read, int Width, int Height) = ImageReader.ReadFitted(Data, (SourceWidth, SourceHeight) =>
				XmlPictures.Fit(SourceWidth, SourceHeight, MaxWidth * XmlPictures.ReadScale, MaxHeight * XmlPictures.ReadScale));

			if (Read is null)
				return null;

			using SKBitmap Picture = Read;
			LogoPlate Plate = LogoRules.PlateFor(Picture.GetPixelSpan(), Picture.Width, Picture.Height, Picture.RowBytes, true);

			using SKData? Png = Picture.Encode(SKEncodedImageFormat.Png, 100);
			if (Png is null)
				return null;

			string Spoken = XmlPictures.Describe(Template, Value.PictureFormat, Width, Height, Data.Length, Culture);
			return new XmlPicture(Png.ToArray(), Width, Height, Plate, Spoken);
		}
	}
}
