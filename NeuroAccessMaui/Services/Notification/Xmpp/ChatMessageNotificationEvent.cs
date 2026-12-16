namespace NeuroAccessMaui.Services.Notification.Xmpp
{
	/// <summary>
	/// Contains information about an incoming chat message.
	/// </summary>
	public class ChatMessageNotificationEvent : XmppNotificationEvent
	{
		/// <summary>
		/// ID of message object being updated
		/// </summary>
		public string? ReplaceObjectId { get; set; }
	}
}
