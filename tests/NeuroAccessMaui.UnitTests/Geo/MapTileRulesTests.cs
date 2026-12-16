using NeuroAccessMaui.UI.Controls.Geo;

namespace NeuroAccessMaui.UnitTests.Geo;

/// <summary>
/// Checks the User-Agent the app sends to OpenStreetMap's tile servers: it names the app, its version and where to find
/// its makers, as the tile usage policy asks, and nothing about the phone or the user.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class MapTileRulesTests
{
	/// <summary>Names the app with its version and the project's address.</summary>
	[TestMethod]
	public void Test_01_UserAgentFor_Version_NamesAppVersionAndContact()
	{
		Assert.AreEqual("NeuroAccess/2.10.2 (+https://github.com/Trust-Anchor-Group/NeuroAccessMaui)", MapTileRules.UserAgentFor("2.10.2"));
	}

	/// <summary>Leaves out the version when there is none, rather than sending an empty one.</summary>
	[TestMethod]
	public void Test_02_UserAgentFor_NoVersion_NamesAppOnly()
	{
		Assert.AreEqual("NeuroAccess (+https://github.com/Trust-Anchor-Group/NeuroAccessMaui)", MapTileRules.UserAgentFor(null));
		Assert.AreEqual("NeuroAccess (+https://github.com/Trust-Anchor-Group/NeuroAccessMaui)", MapTileRules.UserAgentFor("  "));
	}

	/// <summary>Keeps only the characters a product version can hold, so the header is always valid.</summary>
	[TestMethod]
	public void Test_03_UserAgentFor_OddVersion_Cleaned()
	{
		Assert.AreEqual("NeuroAccess/2.10.2-beta_1 (+https://github.com/Trust-Anchor-Group/NeuroAccessMaui)", MapTileRules.UserAgentFor(" 2.10.2-beta_1 (x) "));
	}

	/// <summary>Never sends a default that OpenStreetMap blocks, such as the phone's own Dalvik or okhttp names.</summary>
	[TestMethod]
	public void Test_04_UserAgentFor_NeverAPlatformDefault()
	{
		string UserAgent = MapTileRules.UserAgentFor("2.10.2");

		Assert.IsTrue(UserAgent.StartsWith(MapTileRules.ProductName + "/", StringComparison.Ordinal));
		Assert.IsFalse(UserAgent.Contains("Dalvik", StringComparison.OrdinalIgnoreCase));
		Assert.IsFalse(UserAgent.Contains("okhttp", StringComparison.OrdinalIgnoreCase));
		Assert.IsFalse(UserAgent.Contains("user-agent-of", StringComparison.OrdinalIgnoreCase));
	}
}
