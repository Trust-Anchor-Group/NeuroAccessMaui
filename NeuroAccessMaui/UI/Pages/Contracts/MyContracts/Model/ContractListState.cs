namespace NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model
{
	/// <summary>
	/// What the list of contracts shows: its rows, or a state in their place.
	/// </summary>
	public enum ContractListState
	{
		/// <summary>
		/// The contracts are being read, from the phone or from the server.
		/// </summary>
		Loading,

		/// <summary>
		/// The list has rows to show.
		/// </summary>
		List,

		/// <summary>
		/// There are no contracts to show.
		/// </summary>
		Empty,

		/// <summary>
		/// A search found no contracts.
		/// </summary>
		NoMatches,

		/// <summary>
		/// The phone is offline, and no contracts are saved on it, so the list can't say if there are any.
		/// </summary>
		Offline,

		/// <summary>
		/// The contracts could not be read.
		/// </summary>
		Failed
	}
}
