namespace NeuroAccessMaui.Services.Notification.Wallet
{
	/// <summary>
	/// Abstract base class for token notification events.
	/// </summary>
	[Obsolete("Token notifications are stored as notification records. Kept so that events stored by earlier versions can be loaded and deleted. Remove in a later release.")]
	public abstract class TokenNotificationEvent : WalletNotificationEvent
	{
		/// <summary>
		/// Token ID
		/// </summary>
		public string? TokenId { get; set; }

		/// <summary>
		/// Category of token
		/// </summary>
		public string? TokenCategory { get; set; }

		/// <summary>
		/// Friendly Name of token
		/// </summary>
		public string? FriendlyName { get; set; }

		/// <summary>
		/// XML of token.
		/// </summary>
		public string? TokenXml { get; set; }
	}
}
