using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UnitTests.Wallet;

/// <summary>Checks what the wallet's history and lists of payment services show while they load.</summary>
[TestClass, TestCategory("Unit")]
public sealed class WalletLoadStatesTests
{
	/// <summary>Keeps visible items through reloads and distinguishes empty, offline and failed loads.</summary>
	/// <param name="IsLoading">If the list is being loaded now.</param>
	/// <param name="HasLoaded">If the list has been loaded at least once.</param>
	/// <param name="HasFailed">If the last load failed.</param>
	/// <param name="IsConnected">If the phone is connected to the server.</param>
	/// <param name="Count">The number of items the list has.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(false, true, false, true, 3, WalletLoadState.Loaded)]
	[DataRow(true, true, false, true, 3, WalletLoadState.Loaded)]
	[DataRow(false, true, true, false, 3, WalletLoadState.Loaded)]
	[DataRow(true, false, false, true, 0, WalletLoadState.Loading)]
	[DataRow(true, false, true, false, 0, WalletLoadState.Loading)]
	[DataRow(false, true, false, true, 0, WalletLoadState.Empty)]
	[DataRow(false, true, false, false, 0, WalletLoadState.Empty)]
	[DataRow(false, false, false, false, 0, WalletLoadState.Offline)]
	[DataRow(false, false, true, false, 0, WalletLoadState.Offline)]
	[DataRow(false, true, true, false, 0, WalletLoadState.Offline)]
	[DataRow(false, false, true, true, 0, WalletLoadState.Failed)]
	[DataRow(false, true, true, true, 0, WalletLoadState.Failed)]
	[DataRow(false, false, false, true, 0, WalletLoadState.Loading)]
	public void Test_01_Evaluate(bool IsLoading, bool HasLoaded, bool HasFailed, bool IsConnected, int Count, WalletLoadState Expected)
	{
		Assert.AreEqual(Expected, WalletLoadStates.Evaluate(IsLoading, HasLoaded, HasFailed, IsConnected, Count));
	}

	/// <summary>Says that what is shown is only the last known once nothing loads and the phone is offline.</summary>
	[TestMethod]
	public void Test_07_IsLastKnown_ShownOffline()
	{
		Assert.IsTrue(WalletLoadStates.IsLastKnown(false, false, 1));
		Assert.IsFalse(WalletLoadStates.IsLastKnown(true, false, 1));
		Assert.IsFalse(WalletLoadStates.IsLastKnown(false, true, 1));
		Assert.IsFalse(WalletLoadStates.IsLastKnown(false, false, 0));
	}
}
