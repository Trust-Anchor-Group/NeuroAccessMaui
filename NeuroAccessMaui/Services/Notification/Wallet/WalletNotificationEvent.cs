namespace NeuroAccessMaui.Services.Notification.Wallet
{
	/// <summary>
	/// Abstract base class for wallet notification events.
	/// </summary>
	public abstract class WalletNotificationEvent : NotificationEvent
	{
		/// <summary>
		/// Timestamp
		/// </summary>
		public DateTime Timestamp { get; set; }
	}
}
