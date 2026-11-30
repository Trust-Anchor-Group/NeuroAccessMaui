using System.Globalization;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Contracts;

namespace NeuroAccessMaui.UI.Controls.Xml.Model
{
	/// <summary>
	/// The rules for the small pictures the details of XML show for base64 that holds a picture: how large a picture is
	/// read and drawn, what it is called, and what screen readers say about it.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. A picture has no limit on its shape: it is fitted whole inside
	/// its box.
	/// </remarks>
	public static class XmlPictures
	{
		/// <summary>
		/// How many times its drawn size a small picture is read at, so it stays sharp on the phone's screen.
		/// </summary>
		public const int ReadScale = 3;

		/// <summary>
		/// Fits a picture whole inside a box, keeping its shape and never making it larger than it is.
		/// </summary>
		/// <param name="Width">The picture's width.</param>
		/// <param name="Height">The picture's height.</param>
		/// <param name="MaxWidth">The box's width.</param>
		/// <param name="MaxHeight">The box's height.</param>
		/// <returns>The size inside the box, at least 1 by 1, or zeros when a size is missing.</returns>
		public static (int Width, int Height) Fit(int Width, int Height, int MaxWidth, int MaxHeight)
		{
			if (Width <= 0 || Height <= 0 || MaxWidth <= 0 || MaxHeight <= 0)
				return (0, 0);

			double Scale = Math.Min(1, Math.Min((double)MaxWidth / Width, (double)MaxHeight / Height));

			return (Math.Clamp((int)Math.Round(Width * Scale), 1, MaxWidth), Math.Clamp((int)Math.Round(Height * Scale), 1, MaxHeight));
		}

		/// <summary>
		/// Gets the name of a kind of picture, as people know it, such as "PNG".
		/// </summary>
		/// <param name="Format">The kind of picture.</param>
		/// <returns>The name, or an empty string for a kind the details don't show.</returns>
		public static string FormatName(LogoFormat Format)
		{
			return Format switch
			{
				LogoFormat.Png => "PNG",
				LogoFormat.Jpeg => "JPEG",
				LogoFormat.Gif => "GIF",
				LogoFormat.WebP => "WebP",
				_ => string.Empty
			};
		}

		/// <summary>
		/// Gets the content type of a kind of picture, such as <c>image/png</c>.
		/// </summary>
		/// <param name="Format">The kind of picture.</param>
		/// <returns>The content type, or <c>application/octet-stream</c> for a kind the details don't show.</returns>
		public static string ContentType(LogoFormat Format)
		{
			return Format switch
			{
				LogoFormat.Png => "image/png",
				LogoFormat.Jpeg => "image/jpeg",
				LogoFormat.Gif => "image/gif",
				LogoFormat.WebP => "image/webp",
				_ => "application/octet-stream"
			};
		}

		/// <summary>
		/// Writes what screen readers say about a picture, such as "Image, PNG, 400 by 300, 74 KB".
		/// </summary>
		/// <param name="Template">The words, with the kind, the width, the height and the size as <c>{0}</c> to <c>{3}</c>.</param>
		/// <param name="Format">The kind of picture.</param>
		/// <param name="Width">The picture's width, in pixels.</param>
		/// <param name="Height">The picture's height, in pixels.</param>
		/// <param name="Size">The picture's size, in bytes.</param>
		/// <param name="Culture">The user's language and formats.</param>
		/// <returns>The words.</returns>
		public static string Describe(string Template, LogoFormat Format, int Width, int Height, long Size, CultureInfo Culture)
		{
			return string.Format(Culture, Template, FormatName(Format), Width.ToString(Culture), Height.ToString(Culture),
				ContractFileRules.FormatSize(Size, Culture));
		}
	}
}
