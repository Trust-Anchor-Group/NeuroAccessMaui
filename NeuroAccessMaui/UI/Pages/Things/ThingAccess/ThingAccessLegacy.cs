using NeuroAccessMaui.Services.Notification.Things;

namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// Reads the access requests the app kept the way it did before the notification records, so they can still be answered
	/// on the access request page.
	/// </summary>
	public static class ThingAccessLegacy
	{
		/// <summary>
		/// Reads the request an older notification event holds.
		/// </summary>
		/// <param name="Event">The event.</param>
		/// <returns>The request, or null if the event lacks what an answer needs.</returns>
		public static ThingAccessRequest? RequestOf(ProvisioningNotificationEvent Event)
		{
			if (string.IsNullOrEmpty(Event.BareJid) || string.IsNullOrEmpty(Event.RemoteJid) || string.IsNullOrEmpty(Event.Key))
				return null;

			return Event switch
			{
				CanReadNotificationEvent Read => new ThingAccessRequest(ThingAccessKind.Read, Event.BareJid, Event.RemoteJid, Event.Key)
				{
					ProvisioningService = Event.ProvisioningService,
					NodeId = Read.NodeId ?? string.Empty,
					SourceId = Read.SourceId ?? string.Empty,
					Partition = Read.PartitionId ?? string.Empty,
					ReadingTypes = (ThingReadingTypes)(int)Read.FieldTypes,
					Fields = Read.Fields
				},
				CanControlNotificationEvent Control => new ThingAccessRequest(ThingAccessKind.Control, Event.BareJid, Event.RemoteJid, Event.Key)
				{
					ProvisioningService = Event.ProvisioningService,
					NodeId = Control.NodeId ?? string.Empty,
					SourceId = Control.SourceId ?? string.Empty,
					Partition = Control.PartitionId ?? string.Empty,
					Parameters = Control.Parameters
				},
				_ => new ThingAccessRequest(ThingAccessKind.Connect, Event.BareJid, Event.RemoteJid, Event.Key)
				{
					ProvisioningService = Event.ProvisioningService
				}
			};
		}

		/// <summary>
		/// Gets the names of the thing's values or settings that an older event learned, if any.
		/// </summary>
		/// <param name="Event">The event.</param>
		/// <returns>The names, or null.</returns>
		public static string[]? AvailableNamesOf(ProvisioningNotificationEvent Event)
		{
			return Event switch
			{
				CanReadNotificationEvent Read => Read.AllFields,
				CanControlNotificationEvent Control => Control.AllParameters,
				_ => null
			};
		}
	}
}
