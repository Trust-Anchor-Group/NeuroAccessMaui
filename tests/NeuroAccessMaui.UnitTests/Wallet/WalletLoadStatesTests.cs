using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UnitTests.Wallet;

/// <summary>Checks what the wallet's history and lists of payment services show while they load.</summary>
[TestClass, TestCategory("Unit")]
public sealed class WalletLoadStatesTests
{
	/// <summary>Shows items already loaded, also while loading again, after a failed reload, or offline.</summary>
	[TestMethod]
	public void Test_01_WithItems_Loaded()
	{
		Assert.AreEqual(WalletLoadState.Loaded, WalletLoadStates.Evaluate(false, true, false, true, 3));
		Assert.AreEqual(WalletLoadState.Loaded, WalletLoadStates.Evaluate(true, true, false, true, 3));
		Assert.AreEqual(WalletLoadState.Loaded, WalletLoadStates.Evaluate(false, true, true, false, 3));
	}

	/// <summary>Shows the loading state while the first load runs.</summary>
	[TestMethod]
	public void Test_02_FirstLoad_Loading()
	{
		Assert.AreEqual(WalletLoadState.Loading, WalletLoadStates.Evaluate(true, false, false, true, 0));
		Assert.AreEqual(WalletLoadState.Loading, WalletLoadStates.Evaluate(true, false, true, false, 0));
	}

	/// <summary>Shows the empty state for a list that loaded empty, also after the phone goes offline.</summary>
	[TestMethod]
	public void Test_03_LoadedEmpty_Empty()
	{
		Assert.AreEqual(WalletLoadState.Empty, WalletLoadStates.Evaluate(false, true, false, true, 0));
		Assert.AreEqual(WalletLoadState.Empty, WalletLoadStates.Evaluate(false, true, false, false, 0));
	}

	/// <summary>Says the phone is offline when nothing could be loaded without a connection.</summary>
	[TestMethod]
	public void Test_04_NothingLoadedOffline_Offline()
	{
		Assert.AreEqual(WalletLoadState.Offline, WalletLoadStates.Evaluate(false, false, false, false, 0));
		Assert.AreEqual(WalletLoadState.Offline, WalletLoadStates.Evaluate(false, false, true, false, 0));
		Assert.AreEqual(WalletLoadState.Offline, WalletLoadStates.Evaluate(false, true, true, false, 0));
	}

	/// <summary>Shows the error state when a load failed while connected.</summary>
	[TestMethod]
	public void Test_05_FailedConnected_Failed()
	{
		Assert.AreEqual(WalletLoadState.Failed, WalletLoadStates.Evaluate(false, false, true, true, 0));
		Assert.AreEqual(WalletLoadState.Failed, WalletLoadStates.Evaluate(false, true, true, true, 0));
	}

	/// <summary>Shows the loading state before the first load has started.</summary>
	[TestMethod]
	public void Test_06_NotStarted_Loading()
	{
		Assert.AreEqual(WalletLoadState.Loading, WalletLoadStates.Evaluate(false, false, false, true, 0));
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
