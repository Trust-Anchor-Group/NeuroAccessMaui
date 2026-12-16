using NeuroAccessMaui.Services.Notification.Xmpp;

namespace NeuroAccessMaui.Services.Notification.Things
{
	/// <summary>
	/// Abstract base class of provisioning notification events.
	/// </summary>
	public abstract class ProvisioningNotificationEvent : XmppNotificationEvent
	{
		/// <summary>
		/// JID of remote entity wishing to perform a task.
		/// </summary>
		public string? RemoteJid { get; set; }

		/// <summary>
		/// Question Key
		/// </summary>
		public string? Key { get; set; }

		/// <summary>
		/// Provisioning Service sending the question.
		/// </summary>
		public string? ProvisioningService { get; set; }

		/// <summary>
		/// Provisioning requests stay available until answered.
		/// </summary>
		public override bool DeleteWhenOpened => false;

		/// <summary>
		/// Opens the stored request for the user's decision.
		/// </summary>
		/// <returns>The navigation task.</returns>
		public abstract Task OpenAsync();
	}
}
