namespace NeuroAccessMaui.Services.Theme
{
	/// <summary>
	/// Decisions the theme makes from colour values: which icons the phone's system bars need.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. Colour channels are given from 0 to 1, as MAUI colours hold them.
	/// </remarks>
	public static class ThemeRules
	{
		/// <summary>
		/// The relative luminance of white plus the flare term of the contrast ratio, so black and white icons are compared
		/// on the same scale.
		/// </summary>
		private const double whiteContrastTerm = 1.05;

		/// <summary>
		/// The flare term of the contrast ratio, which is also the contrast term of black.
		/// </summary>
		private const double flareTerm = 0.05;

		/// <summary>
		/// Checks whether the system bars need dark icons on a background colour.
		/// </summary>
		/// <remarks>
		/// Picks the icon colour with the higher contrast ratio to the background, so a theme with a dark background in light
		/// mode still gets readable icons.
		/// </remarks>
		/// <param name="Red">Red channel of the background, from 0 to 1.</param>
		/// <param name="Green">Green channel of the background, from 0 to 1.</param>
		/// <param name="Blue">Blue channel of the background, from 0 to 1.</param>
		/// <returns><c>true</c> if dark icons are easier to read than light ones.</returns>
		public static bool UsesDarkIcons(double Red, double Green, double Blue)
		{
			double Luminance = RelativeLuminance(Red, Green, Blue);
			double DarkIconContrast = (Luminance + flareTerm) / flareTerm;
			double LightIconContrast = whiteContrastTerm / (Luminance + flareTerm);

			return DarkIconContrast >= LightIconContrast;
		}

		/// <summary>
		/// Calculates the relative luminance of a colour, as the contrast rules of WCAG define it.
		/// </summary>
		/// <param name="Red">Red channel, from 0 to 1.</param>
		/// <param name="Green">Green channel, from 0 to 1.</param>
		/// <param name="Blue">Blue channel, from 0 to 1.</param>
		/// <returns>The luminance, from 0 for black to 1 for white.</returns>
		public static double RelativeLuminance(double Red, double Green, double Blue)
		{
			return 0.2126 * ToLinear(Red) + 0.7152 * ToLinear(Green) + 0.0722 * ToLinear(Blue);
		}

		/// <summary>
		/// Converts a gamma-encoded sRGB channel to linear light.
		/// </summary>
		/// <param name="Channel">The channel, from 0 to 1. Values outside are clamped.</param>
		/// <returns>The linear value, from 0 to 1.</returns>
		private static double ToLinear(double Channel)
		{
			double Value = Math.Clamp(Channel, 0, 1);

			if (Value <= 0.04045)
				return Value / 12.92;

			return Math.Pow((Value + 0.055) / 1.055, 2.4);
		}
	}
}
