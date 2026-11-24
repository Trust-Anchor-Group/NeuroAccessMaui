namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The kinds of image a logo can be, as <see cref="LogoRules.FormatOf"/> tells them from the image's first bytes.
	/// </summary>
	public enum LogoFormat
	{
		/// <summary>
		/// Not an image read as a logo, such as a web page or a format the app doesn't read.
		/// </summary>
		Unknown,

		/// <summary>
		/// A PNG image.
		/// </summary>
		Png,

		/// <summary>
		/// A JPEG image.
		/// </summary>
		Jpeg,

		/// <summary>
		/// A GIF image. Only its first frame is shown.
		/// </summary>
		Gif,

		/// <summary>
		/// A WebP image.
		/// </summary>
		WebP,

		/// <summary>
		/// An SVG document, drawn as an image.
		/// </summary>
		Svg
	}
}
