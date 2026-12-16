using NeuroAccessMaui.UI.Pages.Main;

namespace NeuroAccessMaui.UnitTests.Navigation;

/// <summary>Checks the order of the main tabs and how a requested tab is found.</summary>
[TestClass, TestCategory("Unit")]
public sealed class MainTabKeysTests
{
	/// <summary>Shows Home, Wallet, Scan, Contacts and Chats, with Scan in the middle, and neither an Apps nor a Contracts tab.</summary>
	[TestMethod]
	public void Test_01_Order_FiveTabsScanInTheMiddle()
	{
		CollectionAssert.AreEqual(
			new[] { MainTabKeys.Home, MainTabKeys.Wallet, MainTabKeys.Scan, MainTabKeys.Contacts, MainTabKeys.Chats },
			MainTabKeys.Order.ToArray());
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

	/// <summary>Resolves tab keys and falls back to valid indexes when appropriate.</summary>
	/// <param name="Key">The requested tab's key, if any. Case is ignored.</param>
	/// <param name="Index">The requested tab's index, if any.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(MainTabKeys.Home, null, 0)]
	[DataRow("Wallet", null, 1)]
	[DataRow(MainTabKeys.Contacts, 1, 3)]
	[DataRow("CHATS", null, 4)]
	[DataRow(MainTabKeys.Scan, null, null)]
	[DataRow(null, 2, null)]
	[DataRow(MainTabKeys.Scan, 1, 1)]
	[DataRow("apps", null, null)]
	[DataRow("apps", 4, 4)]
	[DataRow("  ", 0, 0)]
	[DataRow(null, null, null)]
	[DataRow(null, -1, null)]
	[DataRow(null, 5, null)]
	[DataRow(MainTabKeys.Contracts, null, null)]
	[DataRow("Contracts", 3, null)]
	[DataRow(" CONTRACTS ", 0, null)]
	public void Test_03_Resolve(string? Key, int? Index, int? Expected)
	{
		Assert.AreEqual(Expected, MainTabKeys.Resolve(Key, Index));
	}

	/// <summary>Opens the contracts page only for the key of the old Contracts tab, ignoring case and spaces.</summary>
	[TestMethod]
	public void Test_08_OpensContracts_OnlyOldContractsKey()
	{
		Assert.IsTrue(MainTabKeys.OpensContracts(MainTabKeys.Contracts));
		Assert.IsTrue(MainTabKeys.OpensContracts(" Contracts "));
		Assert.IsFalse(MainTabKeys.OpensContracts(MainTabKeys.Contacts));
		Assert.IsFalse(MainTabKeys.OpensContracts(MainTabKeys.Home));
		Assert.IsFalse(MainTabKeys.OpensContracts(string.Empty));
		Assert.IsFalse(MainTabKeys.OpensContracts(null));
	}
}
