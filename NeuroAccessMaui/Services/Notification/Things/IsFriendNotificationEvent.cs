using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.UI.Pages.Things.IsFriend;

namespace NeuroAccessMaui.Services.Notification.Things
{
	/// <summary>
	/// Contains information about a request to become "friends", i.e. subscribe to presence.
	/// </summary>
	public class IsFriendNotificationEvent : ProvisioningNotificationEvent
	{
		/// <summary>
		/// Opens the event.
		/// </summary>
		/// <returns>The navigation task.</returns>
		public override async Task OpenAsync()
		{
			string ThingName = await ContactInfo.GetFriendlyName(this.BareJid);
			string RemoteName = await ContactInfo.GetFriendlyName(this.RemoteJid);

			await ServiceRef.NavigationService.GoToAsync(nameof(IsFriendPage), new IsFriendNavigationArgs(this, ThingName, RemoteName));
		}
	}
}
