namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// Works out how much of the wallet's balance can still be used.
	/// </summary>
	/// <remarks>
	/// A payment code is signed on the phone. The server does not hold its money, so the balance still includes it until
	/// the recipient uses the code. That money is promised, so it can't be cashed out or paid again. Money the server
	/// reserves is held apart already, and is not part of the balance. The phone lists a code for a day after it expired,
	/// but the code can't be used any more then, so it no longer counts as waiting.
	/// </remarks>
	public static class WalletBalances
	{
		/// <summary>
		/// Adds up the payment codes that still wait to be picked up: those that haven't expired, in the wallet's currency.
		/// </summary>
		/// <param name="Codes">The payment codes the phone keeps.</param>
		/// <param name="Currency">The wallet's currency, or null or empty when it isn't known. Then every code counts.</param>
		/// <param name="Now">The current local time.</param>
		/// <returns>The total.</returns>
		public static decimal WaitingTotal(IEnumerable<PendingCode> Codes, string? Currency, DateTime Now)
		{
			decimal Total = 0;

			foreach (PendingCode Code in Codes)
			{
				if (WalletEntryDisplay.HasExpired(Code.Expires, Now))
					continue;

				if (!string.IsNullOrEmpty(Currency) && !string.IsNullOrEmpty(Code.Currency) &&
					!string.Equals(Currency, Code.Currency, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}

				Total += Code.Amount;
			}

			return Total;
		}

		/// <summary>
		/// Works out the amount that can be used: the balance, less the payment codes waiting to be picked up.
		/// </summary>
		/// <param name="Balance">The balance the server reports.</param>
		/// <param name="BalanceCurrency">The balance's currency, or null or empty when it isn't known.</param>
		/// <param name="PendingAmount">The total of the payment codes waiting to be picked up.</param>
		/// <param name="PendingCurrency">The currency of the payment codes, or null or empty when it isn't known.</param>
		/// <returns>The amount that can be used, never below zero. Codes in another currency than the balance's are not
		/// taken from it.</returns>
		public static decimal Available(decimal Balance, string? BalanceCurrency, decimal PendingAmount, string? PendingCurrency)
		{
			if (PendingAmount <= 0)
				return Math.Max(0, Balance);

			if (!string.IsNullOrEmpty(BalanceCurrency) && !string.IsNullOrEmpty(PendingCurrency) &&
				!string.Equals(BalanceCurrency, PendingCurrency, StringComparison.OrdinalIgnoreCase))
			{
				return Math.Max(0, Balance);
			}

			return Math.Max(0, Balance - PendingAmount);
		}
	}
}
