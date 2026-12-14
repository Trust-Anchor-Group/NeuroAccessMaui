using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model;

namespace NeuroAccessMaui.UnitTests.Contracts;

/// <summary>Checks what the list of contracts shows in place of its rows: loading, empty, no matches, offline or an error.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ContractListStatesTests
{
	/// <summary>Existing rows take priority over search and synchronization status.</summary>
	[TestMethod]
	public void Test_01_CachedRowsRemainVisible()
	{
		Assert.AreEqual(ContractListState.List, ContractListStates.Evaluate(new() { RowCount = 1, IsSearching = true }));
		Assert.AreEqual(ContractListState.List, ContractListStates.Evaluate(new() { RowCount = 1, IsSyncing = true }));
		Assert.AreEqual(ContractListState.List, ContractListStates.Evaluate(new() { RowCount = 1, SyncFailed = true }));
	}

	/// <summary>Distinguishes local read failures, searches and completed empty lists.</summary>
	[TestMethod]
	public void Test_02_NoRows_LocalState()
	{
		Assert.AreEqual(ContractListState.Loading, ContractListStates.Evaluate(new()));
		Assert.AreEqual(ContractListState.Failed, ContractListStates.Evaluate(new() { HasLoaded = true, LoadFailed = true }));
		Assert.AreEqual(ContractListState.NoMatches, ContractListStates.Evaluate(new() { HasLoaded = true, IsSearching = true, CanSync = true }));
		Assert.AreEqual(ContractListState.Empty, ContractListStates.Evaluate(new() { HasLoaded = true }));
		Assert.AreEqual(ContractListState.Empty, ContractListStates.Evaluate(new() { HasLoaded = true, CanSync = true, HasSynced = true }));
	}

	/// <summary>Distinguishes a pending first sync from an offline or failed one.</summary>
	/// <param name="Internet">Whether a network is available.</param>
	/// <param name="Connected">Whether the server is connected.</param>
	/// <param name="Connecting">Whether a connection attempt is in progress.</param>
	/// <param name="WasOffline">Whether the offline state was already displayed.</param>
	/// <param name="Failed">Whether the sync failed.</param>
	/// <param name="Expected">State to show before the first successful sync.</param>
	[TestMethod]
	[DataRow(false, false, true, false, false, ContractListState.Offline)]
	[DataRow(true, false, false, false, true, ContractListState.Offline)]
	[DataRow(true, false, true, false, false, ContractListState.Loading)]
	[DataRow(true, false, true, true, false, ContractListState.Offline)]
	[DataRow(true, true, false, false, true, ContractListState.Failed)]
	[DataRow(true, true, false, false, false, ContractListState.Loading)]
	public void Test_03_FirstSync(bool Internet, bool Connected, bool Connecting, bool WasOffline, bool Failed, ContractListState Expected)
	{
		Assert.AreEqual(Expected, ContractListStates.Evaluate(new()
		{
			HasLoaded = true,
			CanSync = true,
			HasInternet = Internet,
			IsConnected = Connected,
			IsConnecting = Connecting,
			WasOffline = WasOffline,
			SyncFailed = Failed
		}));
	}

	/// <summary>The first sync keeps the loading indicator while the connection changes.</summary>
	[TestMethod]
	public void Test_04_FirstSync_InProgress()
	{
		Assert.AreEqual(ContractListState.Loading, ContractListStates.Evaluate(new() { HasLoaded = true, CanSync = true, IsSyncing = true }));
	}
}
