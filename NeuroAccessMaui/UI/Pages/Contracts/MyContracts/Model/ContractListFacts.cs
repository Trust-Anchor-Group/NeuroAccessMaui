namespace NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model
{
	/// <summary>
	/// What the list of contracts knows when it decides what to show, see <see cref="Evaluate"/>.
	/// </summary>
	public sealed class ContractListFacts
	{
		/// <summary>
		/// If the contracts saved on the phone have been read at least once.
		/// </summary>
		public bool HasLoaded { get; init; }

		/// <summary>
		/// If the last read of the contracts saved on the phone failed.
		/// </summary>
		public bool LoadFailed { get; init; }

		/// <summary>
		/// How many rows the list has.
		/// </summary>
		public int RowCount { get; init; }

		/// <summary>
		/// If a search is applied.
		/// </summary>
		public bool IsSearching { get; init; }

		/// <summary>
		/// If the list reads the user's contracts from the server. Lists for picking a contract, and users without an ID,
		/// only show what is saved on the phone.
		/// </summary>
		public bool CanSync { get; init; }

		/// <summary>
		/// If the contracts have been read from the server since the list opened, or recently enough that it was skipped.
		/// </summary>
		public bool HasSynced { get; init; }

		/// <summary>
		/// If the contracts are being read from the server now.
		/// </summary>
		public bool IsSyncing { get; init; }

		/// <summary>
		/// If the last read from the server stopped before it was done.
		/// </summary>
		public bool SyncFailed { get; init; }

		/// <summary>
		/// If the phone reports internet access.
		/// </summary>
		public bool HasInternet { get; init; }

		/// <summary>
		/// If the app is connected to the server.
		/// </summary>
		public bool IsConnected { get; init; }

		/// <summary>
		/// If the app is on its way to connecting to the server.
		/// </summary>
		public bool IsConnecting { get; init; }

		/// <summary>
		/// If the list showed <see cref="ContractListState.Offline"/> last time, so a new attempt to connect doesn't make it
		/// flip back to loading.
		/// </summary>
		public bool WasOffline { get; init; }

		/// <summary>
		/// Decides what the list shows.
		/// </summary>
		/// <returns>The state to show.</returns>
		public ContractListState Evaluate()
		{
			if (this.RowCount > 0)
				return ContractListState.List;

			if (!this.HasLoaded)
				return ContractListState.Loading;

			if (this.LoadFailed)
				return ContractListState.Failed;

			if (this.IsSearching)
				return ContractListState.NoMatches;

			if (!this.CanSync || this.HasSynced)
				return ContractListState.Empty;

			if (this.IsSyncing)
				return ContractListState.Loading;

			if (!this.HasInternet)
				return ContractListState.Offline;

			if (!this.IsConnected)
				return this.WasOffline || !this.IsConnecting ? ContractListState.Offline : ContractListState.Loading;

			if (this.SyncFailed)
				return ContractListState.Failed;

			return ContractListState.Loading;
		}
	}
}
