namespace NeuroAccessMaui.Services.Theme
{
	/// <summary>
	/// Decisions the theme makes from colour values: which icons the phone's system bars need, and which colours a theme
	/// dictionary holds.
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
		/// The colours of the app's logo. They are the brand mark's own, so a theme never replaces them.
		/// </summary>
		private static readonly HashSet<string> fixedColorKeys = new(StringComparer.Ordinal)
		{
			"LogoGreen",
			"LogoBlue",
			"LogoPurple",
			"LogoYellow"
		};

		/// <summary>
		/// The flare term of the contrast ratio, which is also the contrast term of black.
		/// </summary>
		private const double flareTerm = 0.05;

		/// <summary>
		/// Checks whether the system bars need dark icons on a background colour.
		/// </summary>
		/// <remarks>
		/// Picks the icon colour with the higher contrast ratio to the background, so a provider whose light theme has a dark
		/// background still gets readable icons.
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
		/// Puts together the colours of a theme dictionary: every colour of the base, with the theme's own colours on top.
		/// </summary>
		/// <remarks>
		/// The logo's colours are left out of the theme's own colours, so a provider palette can't recolour the brand mark.
		/// A theme dictionary must hold every key. Adding a merged dictionary tells the views about each colour in it, but
		/// removing one tells them nothing, so a key missing from the new theme would keep showing the old theme's colour
		/// until the view is shown again.
		/// </remarks>
		/// <param name="Base">The full set of colours, such as the bundled light theme.</param>
		/// <param name="Overlay">The theme's own colours, or <c>null</c> if it has none.</param>
		/// <returns>A new dictionary with every key of <paramref name="Base"/> and <paramref name="Overlay"/>.</returns>
		public static Dictionary<string, object> ComposePalette(IEnumerable<KeyValuePair<string, object>> Base,
			IEnumerable<KeyValuePair<string, object>>? Overlay)
		{
			Dictionary<string, object> Result = new(StringComparer.Ordinal);

			foreach (KeyValuePair<string, object> Pair in Base)
				Result[Pair.Key] = Pair.Value;

			if (Overlay is not null)
			{
				foreach (KeyValuePair<string, object> Pair in Overlay)
				{
					if (!fixedColorKeys.Contains(Pair.Key))
						Result[Pair.Key] = Pair.Value;
				}
			}

			return Result;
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
