namespace NeuroAccessMaui.Services.Notification.Identities
{
	/// <summary>
	/// Notification event for signature responses.
	/// </summary>
	public class SignatureResponseNotificationEvent : IdentityNotificationEvent
	{
		/// <summary>
		/// Response
		/// </summary>
		public bool Response { get; set; }
	}
}
