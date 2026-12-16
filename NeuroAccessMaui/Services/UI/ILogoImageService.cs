using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.Services.UI
{
	/// <summary>
	/// Loads logos from the web for <see cref="LogoStrip"/>, and tells which plate each logo stands out best on.
	/// </summary>
	public interface ILogoImageService
	{
		/// <summary>
		/// Loads a logo into a small picture, within the limits of <see cref="ImageLimits"/> and <see cref="LogoLimits"/>, and
		/// reads its pixels to pick its plate. The work is done off the main thread. The picture is kept for the address, so a
		/// logo is loaded and read once, and an address whose logo couldn't be loaded is not tried again for a while.
		/// </summary>
		/// <param name="Url">The logo's web address.</param>
		/// <returns>The logo, or null when the address is not a web address, or the logo can't be loaded, is refused or can't
		/// be read.</returns>
		Task<LogoImage?> LoadAsync(string Url);
	}
}
