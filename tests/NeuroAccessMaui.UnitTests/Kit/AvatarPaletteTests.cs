using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UnitTests.Kit;

/// <summary>Checks that avatars get the same tint for the same key, every time the app starts.</summary>
[TestClass, TestCategory("Unit")]
public sealed class AvatarPaletteTests
{
	/// <summary>Pins the hash, so a person's colour does not change between app versions or runs.</summary>
	[TestMethod]
	public void Test_01_KnownKeys_StableIndexes()
	{
		Assert.AreEqual(4, AvatarPalette.IndexFor("anna@example.org"));
		Assert.AreEqual(2, AvatarPalette.IndexFor("lucas@example.org"));
		Assert.AreEqual(3, AvatarPalette.IndexFor("maria@example.org"));
		Assert.AreEqual(0, AvatarPalette.IndexFor("x"));
		Assert.AreEqual(2, AvatarPalette.IndexFor("Åsa"));
	}

	/// <summary>Ignores case, since addresses are not case sensitive.</summary>
	[TestMethod]
	public void Test_02_Case_Ignored()
	{
		Assert.AreEqual(AvatarPalette.IndexFor("anna@example.org"), AvatarPalette.IndexFor("ANNA@Example.ORG"));
	}

	/// <summary>Gives the first tint for a missing key.</summary>
	[TestMethod]
	public void Test_03_MissingKey_FirstTint()
	{
		Assert.AreEqual(0, AvatarPalette.IndexFor(null));
		Assert.AreEqual(0, AvatarPalette.IndexFor(string.Empty));
		Assert.AreEqual(Tint.Teal, AvatarPalette.TintFor(null));
	}

	/// <summary>Uses every tint but red, which means danger, and spreads keys over all of them.</summary>
	[TestMethod]
	public void Test_04_Palette_AllTintsButRed()
	{
		CollectionAssert.AreEquivalent(new[] { Tint.Teal, Tint.Blue, Tint.Orange, Tint.Purple, Tint.Grey }, AvatarPalette.Tints.ToArray());

		HashSet<Tint> Used = [];
		for (int i = 0; i < 200; i++)
			Used.Add(AvatarPalette.TintFor("person" + i.ToString(System.Globalization.CultureInfo.InvariantCulture) + "@example.org"));

		Assert.AreEqual(AvatarPalette.Tints.Count, Used.Count);
	}

	/// <summary>Names the theme keys that Light.xaml and Dark.xaml define for each tint.</summary>
	[TestMethod]
	public void Test_05_TintKeys_MatchThemeKeys()
	{
		Assert.AreEqual("TintTealbgWL", TintKeys.Background(Tint.Teal));
		Assert.AreEqual("TintRedContentWL", TintKeys.Content(Tint.Red));
	}
}
