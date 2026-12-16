using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.Services.UI
{
	/// <summary>
	/// A logo loaded from the web: a small picture of it, the picture's size, and the plate it stands out best on.
	/// </summary>
	/// <param name="Data">The small PNG picture made of the logo, within the limits of <see cref="LogoLimits"/>.</param>
	/// <param name="PixelWidth">The picture's width, in pixels. It has the logo's real shape.</param>
	/// <param name="PixelHeight">The picture's height, in pixels.</param>
	/// <param name="Plate">The plate the logo stands out best on.</param>
	public sealed class LogoImage(byte[] Data, int PixelWidth, int PixelHeight, LogoPlate Plate)
	{
		/// <summary>
		/// The small PNG picture made of the logo. It is the only form of the logo that is kept and shown.
		/// </summary>
		public byte[] Data { get; } = Data;

		/// <summary>
		/// The image's width, in pixels.
		/// </summary>
		public int PixelWidth { get; } = PixelWidth;

		/// <summary>
		/// The image's height, in pixels.
		/// </summary>
		public int PixelHeight { get; } = PixelHeight;

		/// <summary>
		/// The plate the logo stands out best on.
		/// </summary>
		public LogoPlate Plate { get; } = Plate;
	}
}
