using System.Drawing;
using System.Runtime.CompilerServices;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using NeuroAccessMaui.Services.Theme;

namespace NeuroAccessMaui.UnitTests.Theme
{
	/// <summary>Checks provider colour parsing, the permitted resource keys and contrast in both themes.</summary>
	[TestClass, TestCategory("Unit")]
	public sealed class ProviderBrandTests
	{
		/// <summary>Legacy palettes, unqualified attributes and malformed colours leave the bundled theme intact.</summary>
		[TestMethod]
		public void Test_01_Read_RequiresNamespacedOpaqueRgb()
		{
			foreach (string Attributes in new[] { "", "accent='#123456'", "b:accentDark='#222222'", "b:accent='#123'", "b:accent='#ff234567'", "b:accent='#12 345'", "b:accent='red'" })
				Assert.IsNull(Read(Attributes), Attributes);
		}

		/// <summary>The Chile descriptor supplies separate action colours, separators and a dark background.</summary>
		[TestMethod]
		public void Test_02_Chile_UsesSeparateThemes()
		{
			ProviderBrand? Brand = Read("b:accent='#0032A0' b:accentDark='#154BC1' b:accentTextDark='#F5F6F7' b:backgroundDark='#001D29' b:divider='#DA291C' b:dividerDark='#EC5045'");
			Assert.IsNotNull(Brand);
			Dictionary<string, Color> Light = Palette(Brand, false);
			Dictionary<string, Color> Dark = Palette(Brand, true);
			Assert.AreEqual(0x0032a0, Light["ButtonAccessPrimarybgWL"].ToArgb() & 0xffffff);
			Assert.AreEqual(0x001d29, Dark["SurfaceBackgroundWL"].ToArgb() & 0xffffff);
			Assert.AreEqual(0xf5f6f7, Dark["ContentAccessWL"].ToArgb() & 0xffffff);
			Assert.AreNotEqual(Light["ButtonAccessPrimarybgWL"], Dark["ButtonAccessPrimarybgWL"]);
			Assert.IsFalse(Light.ContainsKey("SurfaceBackgroundWL"));
			Assert.IsTrue(Light["SurfaceDividerWL"].R > Light["SurfaceDividerWL"].B);
			Assert.IsTrue(Dark["SurfaceDividerWL"].R > Dark["SurfaceDividerWL"].B);
		}

		/// <summary>Bad optional attributes fall back independently and a bright background cannot break dark mode.</summary>
		[TestMethod]
		public void Test_03_Read_IgnoresUnsafeOverrides()
		{
			ProviderBrand? Brand = Read("b:accent='#0032a0' b:accentDark='bad' b:divider='#12345Z' b:backgroundDark='#ffffff' b:TnPDangerbgWL='#000000'");
			Assert.IsNotNull(Brand);
			ProviderBrand? Default = Read("b:accent='#0032a0'");
			Assert.IsNotNull(Default);
			CollectionAssert.AreEquivalent(Palette(Default, true).ToArray(), Palette(Brand, true).ToArray());
		}

		/// <summary>Every approved override exists in the bundled theme and status colours stay local.</summary>
		[TestMethod]
		public void Test_04_Overrides_OnlyKnownBrandResources()
		{
			ProviderBrand? Brand = Read("b:accent='#ffff00' b:backgroundDark='#001d29' b:divider='#123456'");
			Assert.IsNotNull(Brand);
			foreach (bool Dark in new[] { false, true })
			{
				Dictionary<string, Color> Bundled = Theme(Dark);
				foreach (string Key in Palette(Brand, Dark).Keys)
				{
					Assert.IsTrue(Bundled.ContainsKey(Key), Key);
					Assert.IsTrue(new[] { "ButtonAccess", "ContentAccess", "ContentLink", "InputFieldsAccentContentAccess", "NavMenu", "Surface", "TintBrand" }
						.Any(Prefix => Key.StartsWith(Prefix, StringComparison.Ordinal)), Key);
				}
			}
		}

		/// <summary>Tests the full four-bit RGB range including black, white and saturated accents.</summary>
		[TestMethod]
		public void Test_05_Palette_ContrastsOnBundledSurfaces()
		{
			foreach (bool Dark in new[] { false, true })
			{
				Dictionary<string, Color> Colors = Theme(Dark);
				Color Page = Colors["SurfaceBackgroundWL"];
				Color Card = Colors["SurfaceElevation1WL"];
				Color Raised = Colors["SurfaceElevation2WL"];
				for (int i = 0; i < 4096; i++)
				{
					Color Seed = Color.FromArgb((i >> 8) * 17, ((i >> 4) & 15) * 17, (i & 15) * 17);
					ProviderBrand Brand = new(Seed, null, null, null, null, null);
					Dictionary<string, Color> Overrides = Brand.CreatePalette(Dark, Page, Card, Raised);
					Color Button = Overrides["ButtonAccessPrimarybgWL"];
					Color Text = Overrides["ContentAccessWL"];
					Assert.IsTrue(Contrast(Button, Overrides["ButtonAccessPrimaryContentWL"]) >= 4.5);
					Assert.IsTrue(Contrast(Text, Overrides["ButtonAccessSecondarybgWL"]) >= 4.5);
					foreach (Color Surface in new[] { Page, Card, Raised })
					{
						Assert.IsTrue(Contrast(Button, Surface) >= 3);
						Assert.IsTrue(Contrast(Text, Surface) >= 4.5);
					}
				}
			}
		}

		/// <summary>V2 clients can validate the extended descriptor, and a V2-only file still uses bundled colours.</summary>
		[TestMethod]
		public void Test_06_Schemas_PreserveV2Compatibility()
		{
			XmlDocument Doc = Descriptor("b:accent='#0032A0'");
			Doc.Schemas.Add(null, SchemaPath("NeuroAccessBrandingV2.xsd"));
			Doc.Validate(null);
			Doc.Schemas.Add(null, SchemaPath(ProviderBrand.SchemaFile));
			Doc.Validate(null);
			Assert.IsNotNull(ProviderBrand.Read(Doc.DocumentElement!));

			XmlDocument Legacy = Descriptor("");
			Legacy.DocumentElement!.RemoveAttribute("xmlns:b");
			Legacy.Schemas = Doc.Schemas;
			Legacy.Validate(null);
			Assert.IsNull(ProviderBrand.Read(Legacy.DocumentElement));
		}

		/// <summary>Each recognised colour is validated even though V2 allows foreign attributes.</summary>
		[TestMethod]
		public void Test_07_Schemas_RejectInvalidBrandColours()
		{
			XmlSchemaSet Schemas = new() { XmlResolver = null };
			Schemas.Add(null, SchemaPath("NeuroAccessBrandingV2.xsd"));
			Schemas.Add(null, SchemaPath(ProviderBrand.SchemaFile));
			foreach (string Attribute in new[] { "accent", "accentDark", "accentTextDark", "backgroundDark", "divider", "dividerDark" })
			{
				XmlDocument Doc = Descriptor($"b:{Attribute}='#12345Z'");
				Doc.Schemas = Schemas;
				Assert.Throws<XmlSchemaException>(() => Doc.Validate(null), Attribute);
			}
		}

		private static string SchemaPath(string FileName, [CallerFilePath] string Source = "")
		{
			return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Source)!, "..", "..", "..", "NeuroAccessMaui", "Resources", "Raw", "Schemas", FileName));
		}

		private static ProviderBrand? Read(string Attributes) => ProviderBrand.Read(Descriptor(Attributes).DocumentElement!);

		private static XmlDocument Descriptor(string Attributes)
		{
			XmlDocument Doc = new() { XmlResolver = null };
			Doc.LoadXml($"""
				<BrandingDescriptor xmlns="https://paiwise.tagroot.io/Schema/NeuroAccessBrandingV2.xsd"
					xmlns:b="https://paiwise.tagroot.io/Schema/NeuroAccessBrandingV3.xsd" {Attributes}>
					<Version major="1" minor="0"/>
					<ColorPalettes><ColorsUri theme="light">https://example.org/colors.xaml</ColorsUri></ColorPalettes>
				</BrandingDescriptor>
				""");
			return Doc;
		}

		private static Dictionary<string, Color> Palette(ProviderBrand Brand, bool Dark)
		{
			Dictionary<string, Color> Colors = Theme(Dark);
			return Brand.CreatePalette(Dark, Colors["SurfaceBackgroundWL"], Colors["SurfaceElevation1WL"], Colors["SurfaceElevation2WL"]);
		}

		private static Dictionary<string, Color> Theme(bool Dark)
		{
			XDocument Document = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Theme", "Sources", Dark ? "Dark.xaml" : "Light.xaml"));
			XName Key = XName.Get("Key", "http://schemas.microsoft.com/winfx/2009/xaml");
			return Document.Root!.Elements().Where(Element => Element.Name.LocalName == "Color")
				.ToDictionary(Element => Element.Attribute(Key)!.Value, Element => Color.FromArgb(255, Color.FromArgb(Convert.ToInt32(Element.Value[^6..], 16))));
		}

		private static double Contrast(Color First, Color Second)
		{
			double a = ThemeRules.RelativeLuminance(First.R / 255d, First.G / 255d, First.B / 255d);
			double b = ThemeRules.RelativeLuminance(Second.R / 255d, Second.G / 255d, Second.B / 255d);
			return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
		}
	}
}
