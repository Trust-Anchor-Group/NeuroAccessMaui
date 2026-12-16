using EDaler;
using Waher.Persistence;

namespace NeuroAccessMaui.Services.Notification.Wallet
{
	/// <summary>
	/// Stores a balance change from an earlier version of the app.
	/// </summary>
	public class BalanceNotificationEvent : WalletNotificationEvent
	{
		/// <summary>
		/// Amount
		/// </summary>
		public decimal Amount { get; set; }

		/// <summary>
		/// Amount reserved
		/// </summary>
		public decimal Reserved { get; set; }

		/// <summary>
		/// Currency
		/// </summary>
		public CaseInsensitiveString? Currency { get; set; }

		/// <summary>
		/// Account event
		/// </summary>
		public AccountEvent? Event { get; set; }
	}
}
