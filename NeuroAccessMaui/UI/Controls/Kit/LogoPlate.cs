namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The plate a logo is shown on in a <see cref="LogoStrip"/>, so it stands out in light and dark mode alike.
	/// </summary>
	public enum LogoPlate
	{
		/// <summary>
		/// A quiet plate that follows the theme: while the logo loads, or when its tone can't be told.
		/// </summary>
		Neutral,

		/// <summary>
		/// A light plate, for a mostly dark logo, or for a logo with a light background of its own.
		/// </summary>
		Light,

		/// <summary>
		/// A dark plate, for a mostly light logo such as a white one, or for a logo with a dark background of its own.
		/// </summary>
		Dark
	}
}
