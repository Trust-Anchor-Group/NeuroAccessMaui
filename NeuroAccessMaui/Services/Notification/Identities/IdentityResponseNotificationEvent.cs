namespace NeuroAccessMaui.Services.Notification.Identities
{
	/// <summary>
	/// Notification event for identity responses.
	/// </summary>
	public class IdentityResponseNotificationEvent : IdentityNotificationEvent
	{
		/// <summary>
		/// Response
		/// </summary>
		public bool Response { get; set; }
	}
}
