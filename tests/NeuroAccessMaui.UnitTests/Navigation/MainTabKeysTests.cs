using NeuroAccessMaui.UI.Pages.Main;

namespace NeuroAccessMaui.UnitTests.Navigation;

/// <summary>Checks the order of the main tabs and how a requested tab is found.</summary>
[TestClass, TestCategory("Unit")]
public sealed class MainTabKeysTests
{
	/// <summary>Shows Home, Wallet, Scan, Contracts and Chats, with Scan in the middle and no Apps tab.</summary>
	[TestMethod]
	public void Test_01_Order_FiveTabsScanInTheMiddle()
	{
		CollectionAssert.AreEqual(
			new[] { MainTabKeys.Home, MainTabKeys.Wallet, MainTabKeys.Scan, MainTabKeys.Contracts, MainTabKeys.Chats },
			MainTabKeys.Order.ToArray());
		Assert.AreEqual(MainTabKeys.Scan, MainTabKeys.Order[MainTabKeys.Order.Count / 2]);
		CollectionAssert.DoesNotContain(MainTabKeys.Order.ToArray(), "apps");
	}

	/// <summary>Treats only Scan as an action, ignoring case.</summary>
	[TestMethod]
	public void Test_02_IsAction_OnlyScan()
	{
		Assert.IsTrue(MainTabKeys.IsAction(MainTabKeys.Scan));
		Assert.IsTrue(MainTabKeys.IsAction("SCAN"));
		Assert.IsFalse(MainTabKeys.IsAction(MainTabKeys.Home));
		Assert.IsFalse(MainTabKeys.IsAction(MainTabKeys.Chats));
		Assert.IsFalse(MainTabKeys.IsAction(null));
	}

	/// <summary>Finds a content tab by its key, ignoring case, before looking at the index.</summary>
	[TestMethod]
	public void Test_03_Resolve_Key_FindsTabIgnoringCase()
	{
		Assert.AreEqual((int?)0, MainTabKeys.Resolve(MainTabKeys.Home, null));
		Assert.AreEqual((int?)1, MainTabKeys.Resolve("Wallet", null));
		Assert.AreEqual((int?)3, MainTabKeys.Resolve(MainTabKeys.Contracts, 1));
		Assert.AreEqual((int?)4, MainTabKeys.Resolve("CHATS", null));
	}

	/// <summary>Never selects Scan, by key or by index, since it opens the scanner rather than a page.</summary>
	[TestMethod]
	public void Test_04_Resolve_Scan_NotSelected()
	{
		Assert.IsNull(MainTabKeys.Resolve(MainTabKeys.Scan, null));
		Assert.IsNull(MainTabKeys.Resolve(null, 2));
		Assert.AreEqual((int?)1, MainTabKeys.Resolve(MainTabKeys.Scan, 1));
	}

	/// <summary>Falls back on the index for an unknown or retired key, such as the old Apps tab.</summary>
	[TestMethod]
	public void Test_05_Resolve_UnknownKey_UsesIndex()
	{
		Assert.IsNull(MainTabKeys.Resolve("apps", null));
		Assert.AreEqual((int?)4, MainTabKeys.Resolve("apps", 4));
		Assert.AreEqual((int?)0, MainTabKeys.Resolve("  ", 0));
	}

	/// <summary>Leaves the selection alone for an index outside the bar or no request at all.</summary>
	[TestMethod]
	public void Test_06_Resolve_OutOfRange_Null()
	{
		Assert.IsNull(MainTabKeys.Resolve(null, null));
		Assert.IsNull(MainTabKeys.Resolve(null, -1));
		Assert.IsNull(MainTabKeys.Resolve(null, MainTabKeys.Order.Count));
	}
}
