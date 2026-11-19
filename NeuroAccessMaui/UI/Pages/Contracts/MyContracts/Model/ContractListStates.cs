namespace NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model
{
	/// <summary>
	/// Decides what the list of contracts shows: its rows, or loading, empty, no matches, offline or an error.
	/// </summary>
	/// <remarks>
	/// The rules, in order:
	/// <list type="number">
	/// <item><description>Rows are always shown, also while the list loads again, after an error, or offline.</description></item>
	/// <item><description>Before the contracts on the phone have been read, the list is loading.</description></item>
	/// <item><description>If reading the contracts on the phone failed, the list says so.</description></item>
	/// <item><description>A search without matches says that it found nothing.</description></item>
	/// <item><description>A list that doesn't read from the server, or has read from it, is empty.</description></item>
	/// <item><description>Otherwise the list waits for the server before it says there are no contracts: it is loading
	/// while it reads or connects, offline without internet or a connection, and failed when the read stopped while
	/// connected.</description></item>
	/// </list>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class ContractListStates
	{
		/// <summary>
		/// Decides what the list shows.
		/// </summary>
		/// <param name="Facts">What the list knows.</param>
		/// <returns>The state to show.</returns>
		public static ContractListState Evaluate(ContractListFacts Facts)
		{
			if (Facts.RowCount > 0)
				return ContractListState.List;

			if (!Facts.HasLoaded)
				return ContractListState.Loading;

			if (Facts.LoadFailed)
				return ContractListState.Failed;

			if (Facts.IsSearching)
				return ContractListState.NoMatches;

			if (!Facts.CanSync || Facts.HasSynced)
				return ContractListState.Empty;

			if (Facts.IsSyncing)
				return ContractListState.Loading;

			if (!Facts.HasInternet)
				return ContractListState.Offline;

			if (!Facts.IsConnected)
				return Facts.WasOffline || !Facts.IsConnecting ? ContractListState.Offline : ContractListState.Loading;

			if (Facts.SyncFailed)
				return ContractListState.Failed;

			return ContractListState.Loading;
		}
	}
}
