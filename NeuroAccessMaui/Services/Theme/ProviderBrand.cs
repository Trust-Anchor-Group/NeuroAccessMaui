using System.Globalization;
using System.Xml;
using Rgb = System.Drawing.Color;

namespace NeuroAccessMaui.Services.Theme
{
	/// <summary>
	/// Optional colour settings on a BrandingV2 descriptor. Only the app chooses which resources can change.
	/// </summary>
	/// <param name="Accent">Primary action colour, also used in dark mode unless overridden.</param>
	/// <param name="AccentDark">Optional dark action colour.</param>
	/// <param name="AccentTextDark">Optional dark theme foreground for links and selected tabs.</param>
	/// <param name="Divider">Optional colour to tint separators.</param>
	/// <param name="DividerDark">Optional dark theme separator tint.</param>
	/// <param name="BackgroundDark">Optional dark background for the app and its cards.</param>
	internal sealed record ProviderBrand(Rgb Accent, Rgb? AccentDark, Rgb? AccentTextDark, Rgb? Divider, Rgb? DividerDark, Rgb? BackgroundDark)
	{
		/// <summary>Packaged schema for the optional colour attributes on a V2 descriptor.</summary>
		internal const string SchemaFile = "NeuroAccessBrandingV3.xsd";
		private const string brandNamespace = "https://paiwise.tagroot.io/Schema/" + SchemaFile;

		/// <summary>
		/// Reads only opaque RGB literals. Missing or invalid optional values use the normal defaults.
		/// </summary>
		/// <param name="Root">Root of the validated branding descriptor.</param>
		/// <returns>The provider colours, or null for image-only branding.</returns>
		internal static ProviderBrand? Read(XmlElement Root)
		{
			if (ReadColor("accent") is not Rgb Accent)
				return null;

			return new ProviderBrand(Accent, ReadColor("accentDark"), ReadColor("accentTextDark"),
				ReadColor("divider"), ReadColor("dividerDark"), ReadColor("backgroundDark"));

			Rgb? ReadColor(string Name)
			{
				string Value = Root.GetAttribute(Name, brandNamespace);
				if (Value.Length != 7 || Value[0] != '#' || Value.AsSpan(1).ContainsAnyExcept("0123456789abcdefABCDEF"))
					return null;

				int Color = int.Parse(Value.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
				return Rgb.FromArgb(255, Rgb.FromArgb(Color));
			}
		}

		/// <summary>
		/// Builds the small set of colour overrides for one bundled theme. Text must remain legible on both
		/// the surface and the selection tint. Filled controls also need contrast against adjacent surfaces.
		/// </summary>
		/// <param name="Dark">Whether the dark theme is active.</param>
		/// <param name="Background">Bundled page background.</param>
		/// <param name="Card">Bundled card background.</param>
		/// <param name="Raised">Bundled raised surface.</param>
		/// <returns>Approved colour overrides, keyed by local resource name.</returns>
		internal Dictionary<string, Rgb> CreatePalette(bool Dark, Rgb Background, Rgb Card, Rgb Raised)
		{
			Dictionary<string, Rgb> Colors = new(StringComparer.Ordinal);
			// Keep the background close to black so existing status colours and neutral labels still work.
			if (Dark && this.BackgroundDark is Rgb Backdrop && Luminance(Backdrop) <= 0.015)
			{
				Background = Backdrop;
				Card = Mix(Background, Rgb.White, 0.04);
				Raised = Mix(Background, Rgb.White, 0.09);
				Colors["SurfaceBackgroundWL"] = Background;
				Colors["SurfaceElevation1WL"] = Card;
				Colors["SurfaceElevation2WL"] = Raised;
				Colors["SurfaceElevation3WL"] = Raised;
			}

			if ((Dark ? this.DividerDark ?? this.Divider : this.Divider) is Rgb Line)
				Colors["SurfaceDividerWL"] = Mix(Background, Line, Dark ? 0.5 : 0.3);

			Rgb Seed = Dark ? this.AccentDark ?? this.Accent : this.Accent;
			Rgb End = Dark ? Rgb.White : Rgb.Black;
			Rgb Fill = EnsureContrast(Seed, End, 3, Background, Card, Raised);
			Rgb OnFill = ThemeRules.UsesDarkIcons(Fill.R / 255d, Fill.G / 255d, Fill.B / 255d) ? Rgb.Black : Rgb.White;
			Rgb Tint = Mix(Background, Fill, Dark ? 0.23 : 0.15);
			Rgb Text = EnsureContrast(Dark ? this.AccentTextDark ?? Seed : Seed, End, 4.5, Background, Card, Raised, Tint);

			Colors["ButtonAccessPrimarybgWL"] = Fill;
			Colors["ButtonAccessPrimaryContentWL"] = OnFill;
			Colors["ButtonAccessSecondarybgWL"] = Tint;
			Colors["ButtonAccessSecondaryContentWL"] = Text;
			Colors["ButtonAccessTertiaryContentWL"] = Text;
			Colors["ButtonAccessContentPressedWL"] = Text;
			Colors["ButtonAccessContentHoldWL"] = Text;
			Colors["ContentAccessWL"] = Text;
			Colors["ContentLinkWL"] = Text;
			Colors["InputFieldsAccentContentAccessWL"] = Text;
			Colors["NavMenuContentActiveWL"] = Text;
			Colors["NavMenubgActiveWL"] = Tint;
			Colors["TintBrandbgWL"] = Tint;
			Colors["TintBrandContentWL"] = Text;
			return Colors;
		}

		private static double Luminance(Rgb Color) => ThemeRules.RelativeLuminance(Color.R / 255d, Color.G / 255d, Color.B / 255d);

		private static Rgb Mix(Rgb Start, Rgb End, double Amount)
		{
			return Rgb.FromArgb(Channel(Start.R, End.R), Channel(Start.G, End.G), Channel(Start.B, End.B));

			int Channel(int From, int To) => (int)Math.Round(From + (To - From) * Amount);
		}

		/// <summary>
		/// Preserves the original colour when possible, otherwise moves it towards black or white in one percent steps.
		/// </summary>
		/// <param name="Seed">Provider colour.</param>
		/// <param name="End">Black for light themes and white for dark themes.</param>
		/// <param name="Minimum">Minimum contrast ratio.</param>
		/// <param name="Surfaces">Backgrounds on which the colour appears.</param>
		/// <returns>The first shade that passes on all surfaces.</returns>
		private static Rgb EnsureContrast(Rgb Seed, Rgb End, double Minimum, params Rgb[] Surfaces)
		{
			double[] Levels = [.. Surfaces.Select(Luminance)];
			for (int i = 0; i < 100; i++)
			{
				Rgb Candidate = Mix(Seed, End, i / 100d);
				double Level = Luminance(Candidate);
				if (Levels.All(Other => Math.Max(Level, Other) + 0.05 >= Minimum * (Math.Min(Level, Other) + 0.05)))
					return Candidate;
			}

			return End;
		}
	}
}
