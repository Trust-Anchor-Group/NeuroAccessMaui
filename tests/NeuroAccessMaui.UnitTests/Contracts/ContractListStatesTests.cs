using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model;

namespace NeuroAccessMaui.UnitTests.Contracts;

/// <summary>Checks what the list of contracts shows in place of its rows: loading, empty, no matches, offline or an error.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ContractListStatesTests
{
	/// <summary>Shows rows that exist, also while loading again, after an error, offline, or while searching.</summary>
	[TestMethod]
	public void Test_01_WithRows_List()
	{
		Assert.AreEqual(ContractListState.List, ContractListStates.Evaluate(Synced(Rows: 2)));
		Assert.AreEqual(ContractListState.List, ContractListStates.Evaluate(Waiting(Rows: 1, IsSyncing: true)));
		Assert.AreEqual(ContractListState.List, ContractListStates.Evaluate(Waiting(Rows: 1, HasInternet: false, IsConnected: false)));
		Assert.AreEqual(ContractListState.List, ContractListStates.Evaluate(Waiting(Rows: 1, SyncFailed: true)));
		Assert.AreEqual(ContractListState.List, ContractListStates.Evaluate(Synced(Rows: 1, IsSearching: true)));
	}

	/// <summary>Is loading before the contracts on the phone have been read.</summary>
	[TestMethod]
	public void Test_02_BeforeFirstRead_Loading()
	{
		ContractListFacts Facts = new()
		{
			HasLoaded = false,
			CanSync = true,
			HasInternet = false
		};

		Assert.AreEqual(ContractListState.Loading, ContractListStates.Evaluate(Facts));
	}

	/// <summary>Says the contracts could not be read when reading those on the phone failed.</summary>
	[TestMethod]
	public void Test_03_ReadFailed_Failed()
	{
		ContractListFacts Facts = new()
		{
			HasLoaded = true,
			LoadFailed = true,
			CanSync = true,
			HasSynced = true,
			HasInternet = true,
			IsConnected = true
		};

		Assert.AreEqual(ContractListState.Failed, ContractListStates.Evaluate(Facts));
	}

	/// <summary>Says a search found nothing, before waiting for the server.</summary>
	[TestMethod]
	public void Test_04_SearchWithoutRows_NoMatches()
	{
		Assert.AreEqual(ContractListState.NoMatches, ContractListStates.Evaluate(Synced(Rows: 0, IsSearching: true)));
		Assert.AreEqual(ContractListState.NoMatches, ContractListStates.Evaluate(Waiting(Rows: 0, IsSearching: true, IsSyncing: true)));
	}

	/// <summary>Is empty at once when the list doesn't read from the server, such as a list to pick a contract from.</summary>
	[TestMethod]
	public void Test_05_NothingToSync_Empty()
	{
		ContractListFacts Facts = new()
		{
			HasLoaded = true,
			CanSync = false,
			HasInternet = false
		};

		Assert.AreEqual(ContractListState.Empty, ContractListStates.Evaluate(Facts));
	}

	/// <summary>Is empty once the server has been read, also after the phone goes offline.</summary>
	[TestMethod]
	public void Test_06_SyncedWithoutRows_Empty()
	{
		Assert.AreEqual(ContractListState.Empty, ContractListStates.Evaluate(Synced(Rows: 0)));
		Assert.AreEqual(ContractListState.Empty, ContractListStates.Evaluate(Synced(Rows: 0, HasInternet: false, IsConnected: false)));
	}

	/// <summary>Is loading while the server is read, instead of saying there are no contracts.</summary>
	[TestMethod]
	public void Test_07_Syncing_Loading()
	{
		Assert.AreEqual(ContractListState.Loading, ContractListStates.Evaluate(Waiting(Rows: 0, IsSyncing: true)));
	}

	/// <summary>Is offline without internet, when nothing has been read from the server.</summary>
	[TestMethod]
	public void Test_08_NoInternet_Offline()
	{
		Assert.AreEqual(ContractListState.Offline, ContractListStates.Evaluate(Waiting(Rows: 0, HasInternet: false, IsConnected: false)));
		Assert.AreEqual(ContractListState.Offline, ContractListStates.Evaluate(Waiting(Rows: 0, HasInternet: false, IsConnected: false, IsConnecting: true)));
	}

	/// <summary>Is offline when the app isn't connected and isn't trying to connect.</summary>
	[TestMethod]
	public void Test_09_NotConnectedNotTrying_Offline()
	{
		Assert.AreEqual(ContractListState.Offline, ContractListStates.Evaluate(Waiting(Rows: 0, IsConnected: false, IsConnecting: false)));
	}

	/// <summary>Is loading while the app connects, but stays offline once it said so, while the app tries again.</summary>
	[TestMethod]
	public void Test_10_Connecting_LoadingUnlessOfflineBefore()
	{
		Assert.AreEqual(ContractListState.Loading, ContractListStates.Evaluate(Waiting(Rows: 0, IsConnected: false, IsConnecting: true)));
		Assert.AreEqual(ContractListState.Offline, ContractListStates.Evaluate(Waiting(Rows: 0, IsConnected: false, IsConnecting: true, WasOffline: true)));
	}

	/// <summary>Says the contracts could not be read when the read from the server stopped while connected.</summary>
	[TestMethod]
	public void Test_11_SyncFailedConnected_Failed()
	{
		Assert.AreEqual(ContractListState.Failed, ContractListStates.Evaluate(Waiting(Rows: 0, SyncFailed: true)));
	}

	/// <summary>Is offline rather than failed when the read stopped because the connection was lost.</summary>
	[TestMethod]
	public void Test_12_SyncFailedDisconnected_Offline()
	{
		Assert.AreEqual(ContractListState.Offline, ContractListStates.Evaluate(Waiting(Rows: 0, SyncFailed: true, IsConnected: false, IsConnecting: false)));
	}

	/// <summary>Is loading when connected and the read from the server is about to start.</summary>
	[TestMethod]
	public void Test_13_ConnectedBeforeSync_Loading()
	{
		Assert.AreEqual(ContractListState.Loading, ContractListStates.Evaluate(Waiting(Rows: 0)));
	}

	private static ContractListFacts Synced(int Rows, bool IsSearching = false, bool HasInternet = true, bool IsConnected = true)
	{
		return new ContractListFacts()
		{
			HasLoaded = true,
			RowCount = Rows,
			IsSearching = IsSearching,
			CanSync = true,
			HasSynced = true,
			HasInternet = HasInternet,
			IsConnected = IsConnected
		};
	}

	private static ContractListFacts Waiting(int Rows, bool IsSearching = false, bool IsSyncing = false, bool SyncFailed = false,
		bool HasInternet = true, bool IsConnected = true, bool IsConnecting = false, bool WasOffline = false)
	{
		return new ContractListFacts()
		{
			HasLoaded = true,
			RowCount = Rows,
			IsSearching = IsSearching,
			CanSync = true,
			HasSynced = false,
			IsSyncing = IsSyncing,
			SyncFailed = SyncFailed,
			HasInternet = HasInternet,
			IsConnected = IsConnected,
			IsConnecting = IsConnecting,
			WasOffline = WasOffline
		};
	}
}
