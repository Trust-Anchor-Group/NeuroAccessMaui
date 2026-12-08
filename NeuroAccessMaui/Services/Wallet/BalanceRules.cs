namespace NeuroAccessMaui.Services.Wallet
{
	/// <summary>
	/// Decides which wallet balance the app keeps when balances arrive from the server.
	/// </summary>
	/// <remarks>
	/// The server sends a new balance after each payment, and the app also asks for it. An answer can arrive after a newer
	/// balance was sent, so the balance with the newest server timestamp is kept.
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
	}
}
