namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// Decides what a list in the wallet shows while it is loaded from the server.
	/// </summary>
	public static class WalletLoadStates
	{
		/// <summary>
		/// Decides what a list shows.
		/// </summary>
		/// <param name="IsLoading">If the list is being loaded now.</param>
		/// <param name="HasLoaded">If the list has been loaded at least once.</param>
		/// <param name="HasFailed">If the last load failed.</param>
		/// <param name="IsConnected">If the phone is connected to the server.</param>
		/// <param name="Count">The number of items the list has.</param>
		/// <returns>The state to show. Items already loaded are always shown, also while the list loads again or the phone
		/// is offline. A list that loaded empty stays empty when the phone goes offline.</returns>
		public static WalletLoadState Evaluate(bool IsLoading, bool HasLoaded, bool HasFailed, bool IsConnected, int Count)
		{
			if (Count > 0)
				return WalletLoadState.Loaded;

			if (IsLoading)
				return WalletLoadState.Loading;

			if (HasLoaded && !HasFailed)
				return WalletLoadState.Empty;

			if (!IsConnected)
				return WalletLoadState.Offline;

			if (HasFailed)
				return WalletLoadState.Failed;

			return WalletLoadState.Loading;
		}

		/// <summary>
		/// Decides if what a list or the balance shows is only the last that is known, since the phone is offline.
		/// </summary>
		/// <param name="IsLoading">If it is being loaded now. While it loads, the phone may still be connecting.</param>
		/// <param name="IsConnected">If the phone is connected to the server.</param>
		/// <param name="Count">The number of items shown.</param>
		/// <returns>If something is shown, it isn't loading, and the phone is offline.</returns>
		public static bool IsLastKnown(bool IsLoading, bool IsConnected, int Count)
		{
			return Count > 0 && !IsLoading && !IsConnected;
		}
	}
}
