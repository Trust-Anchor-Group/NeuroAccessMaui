namespace NeuroAccessMaui.Services.Wallet
{
	/// <summary>
	/// Decides which wallet balance the app keeps when balances arrive from the server.
	/// </summary>
	/// <remarks>
	/// The server sends a new balance after each payment, and the app also asks for it. An answer can arrive after a newer
	/// balance was sent, so the balance with the newest server timestamp is kept. A balance stored on the phone before the
	/// app started is replaced by any balance from the server, which sends its current balance.
	/// </remarks>
	public static class BalanceRules
	{
		/// <summary>
		/// Gets if a balance received from the server replaces the one the app keeps.
		/// </summary>
		/// <param name="Kept">The server timestamp of the balance the app keeps, or null when it keeps none.</param>
		/// <param name="Received">The server timestamp of the balance just received.</param>
		/// <returns>If the received balance is as new as the kept one, or newer.</returns>
		public static bool Replaces(DateTime? Kept, DateTime Received)
		{
			return Kept is null || Received >= Kept.Value;
		}

		/// <summary>
		/// Gets if a balance received from the server replaces the one the app keeps, which may be stored on the phone from
		/// before the app started.
		/// </summary>
		/// <param name="Kept">The server timestamp of the balance the app keeps, or null when it keeps none.</param>
		/// <param name="KeptIsStored">If the balance the app keeps was stored on the phone before the app started.</param>
		/// <param name="Received">The server timestamp of the balance just received.</param>
		/// <returns>If the received balance replaces the kept one: always when the kept one was stored before the app
		/// started, and otherwise when it is as new as the kept one, or newer.</returns>
		public static bool Replaces(DateTime? Kept, bool KeptIsStored, DateTime Received)
		{
			return KeptIsStored || Replaces(Kept, Received);
		}
	}
}
