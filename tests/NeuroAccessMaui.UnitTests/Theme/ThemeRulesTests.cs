using System.Globalization;
using System.Xml.Linq;
using NeuroAccessMaui.Services.Theme;

namespace NeuroAccessMaui.UnitTests.Theme;

/// <summary>
/// Checks the theme's decisions: which icons the phone's system bars get, and which colours a theme dictionary holds, so a
/// switch between light and dark updates every view at once.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class ThemeRulesTests
{
	private const string xamlNamespace = "http://schemas.microsoft.com/winfx/2009/xaml";

	/// <summary>Uses dark icons on the bundled light background, and on white.</summary>
	[TestMethod]
	public void Test_01_LightBackground_DarkIcons()
	{
		Assert.IsTrue(UsesDarkIcons("#f5f6f7"));
		Assert.IsTrue(UsesDarkIcons("#ffffff"));
	}

	/// <summary>Uses light icons on the bundled dark background, and on black.</summary>
	[TestMethod]
	public void Test_02_DarkBackground_LightIcons()
	{
		Assert.IsFalse(UsesDarkIcons("#161617"));
		Assert.IsFalse(UsesDarkIcons("#000000"));
	}

	/// <summary>Picks the icons by contrast, not by the theme's name: a dark teal gets light icons, a mid grey dark ones.</summary>
	[TestMethod]
	public void Test_03_BrandBackground_IconsByContrast()
	{
		Assert.IsFalse(UsesDarkIcons("#0a715f"));
		Assert.IsTrue(UsesDarkIcons("#808080"));
	}

	/// <summary>Gives white a luminance of 1 and black 0, and clamps channels outside 0 to 1.</summary>
	[TestMethod]
	public void Test_04_RelativeLuminance_Ends()
	{
		Assert.AreEqual(1d, ThemeRules.RelativeLuminance(1, 1, 1), 1e-9);
		Assert.AreEqual(0d, ThemeRules.RelativeLuminance(0, 0, 0), 1e-9);
		Assert.AreEqual(1d, ThemeRules.RelativeLuminance(2, 2, 2), 1e-9);
		Assert.AreEqual(0d, ThemeRules.RelativeLuminance(-1, -1, -1), 1e-9);
	}

	/// <summary>Keeps the theme's own colours and fills in every key it leaves out from the base.</summary>
	[TestMethod]
	public void Test_05_ComposePalette_OverlayWins_BaseFillsMissing()
	{
		Dictionary<string, object> Base = new()
		{
			["SurfaceBackgroundWL"] = "light background",
			["ContentPrimaryWL"] = "light text"
		};
		Dictionary<string, object> Overlay = new()
		{
			["SurfaceBackgroundWL"] = "brand background",
			["BrandOnlyKey"] = "brand extra"
		};

		Dictionary<string, object> Palette = ThemeRules.ComposePalette(Base, Overlay);

		Assert.AreEqual(3, Palette.Count);
		Assert.AreEqual("brand background", Palette["SurfaceBackgroundWL"]);
		Assert.AreEqual("light text", Palette["ContentPrimaryWL"]);
		Assert.AreEqual("brand extra", Palette["BrandOnlyKey"]);
	}

	/// <summary>Copies the base into a new dictionary when the theme has no colours of its own, such as a palette that failed to load.</summary>
	[TestMethod]
	public void Test_06_ComposePalette_NoOverlay_CopiesBase()
	{
		Dictionary<string, object> Base = new() { ["ContentPrimaryWL"] = "light text" };

		Dictionary<string, object> Palette = ThemeRules.ComposePalette(Base, null);

		Assert.AreNotSame(Base, Palette);
		Assert.AreEqual(1, Palette.Count);
		Assert.AreEqual("light text", Palette["ContentPrimaryWL"]);
	}

	/// <summary>
	/// The bundled light and dark themes define the same colour keys. The theme service relies on it: a key only in the
	/// light theme would keep its dark colour on views after a switch from dark to light, until they are shown again.
	/// </summary>
	[TestMethod]
	public void Test_07_BundledThemes_SameKeys()
	{
		Dictionary<string, string> Light = ReadColors("Light.xaml");
		Dictionary<string, string> Dark = ReadColors("Dark.xaml");

		Assert.IsTrue(Light.Count > 0);
		CollectionAssert.AreEquivalent(Light.Keys.ToList(), Dark.Keys.ToList());
	}

	/// <summary>Gives the bundled light theme dark bar icons and the bundled dark theme light ones.</summary>
	[TestMethod]
	public void Test_08_BundledBackgrounds_IconsMatchTheme()
	{
		Assert.IsTrue(UsesDarkIcons(ReadColors("Light.xaml")["SurfaceBackgroundWL"]));
		Assert.IsFalse(UsesDarkIcons(ReadColors("Dark.xaml")["SurfaceBackgroundWL"]));
	}

	/// <summary>Ignores a provider palette's values for the logo's colours, which are the brand mark's own.</summary>
	[TestMethod]
	public void Test_09_ComposePalette_LogoColoursNotOverridden()
	{
		Dictionary<string, object> Base = new() { ["ContentPrimaryWL"] = "light text" };
		Dictionary<string, object> Overlay = new()
		{
			["ContentPrimaryWL"] = "brand text",
			["LogoGreen"] = "#000000",
			["LogoBlue"] = "#000000",
			["LogoPurple"] = "#000000",
			["LogoYellow"] = "#000000"
		};

		Dictionary<string, object> Palette = ThemeRules.ComposePalette(Base, Overlay);

		Assert.AreEqual("brand text", Palette["ContentPrimaryWL"]);
		Assert.IsFalse(Palette.ContainsKey("LogoGreen"));
		Assert.IsFalse(Palette.ContainsKey("LogoBlue"));
		Assert.IsFalse(Palette.ContainsKey("LogoPurple"));
		Assert.IsFalse(Palette.ContainsKey("LogoYellow"));
	}

	private static bool UsesDarkIcons(string Hex)
	{
		(double Red, double Green, double Blue) = ParseHex(Hex);
		return ThemeRules.UsesDarkIcons(Red, Green, Blue);
	}

	/// <summary>Reads a colour written as #rrggbb or #aarrggbb, as the theme files write them, into channels from 0 to 1.</summary>
	private static (double Red, double Green, double Blue) ParseHex(string Hex)
	{
		string Digits = Hex.Trim().TrimStart('#');
		if (Digits.Length == 8)
			Digits = Digits[2..];

		Assert.AreEqual(6, Digits.Length, "Unexpected colour: " + Hex);

		return (Channel(Digits, 0), Channel(Digits, 2), Channel(Digits, 4));
	}

	private static double Channel(string Digits, int Start)
	{
		return int.Parse(Digits.Substring(Start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255d;
	}

	/// <summary>Reads the colours of a bundled theme file, by key.</summary>
	private static Dictionary<string, string> ReadColors(string FileName)
	{
		XDocument Document = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Theme", "Sources", FileName));
		XName KeyName = XName.Get("Key", xamlNamespace);
		Dictionary<string, string> Colors = new(StringComparer.Ordinal);

		foreach (XElement Element in Document.Root!.Elements())
		{
			string? Key = (string?)Element.Attribute(KeyName);
			if (Key is not null && Element.Name.LocalName == "Color")
				Colors[Key] = Element.Value;
		}

		return Colors;
	}
}
