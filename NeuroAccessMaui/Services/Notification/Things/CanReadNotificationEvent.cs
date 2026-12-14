using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.UI.Pages.Things.CanRead;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Sensor;
using Waher.Things;
using Waher.Things.SensorData;

namespace NeuroAccessMaui.Services.Notification.Things
{
	/// <summary>
	/// Contains information about a request to read a thing.
	/// </summary>
	public class CanReadNotificationEvent : ThingNotificationEvent
	{
		/// <summary>
		/// Fields requested
		/// </summary>
		public string[]? Fields { get; set; }

		/// <summary>
		/// All fields available
		/// </summary>
		public string[]? AllFields { get; set; }

		/// <summary>
		/// Field types requested.
		/// </summary>
		public FieldType FieldTypes { get; set; }

		/// <summary>
		/// Opens the event.
		/// </summary>
		/// <returns>The navigation task.</returns>
		public override async Task OpenAsync()
		{
			string ThingName = await ContactInfo.GetFriendlyName(this.BareJid);
			string RemoteName = await ContactInfo.GetFriendlyName(this.RemoteJid);

			await ServiceRef.NavigationService.GoToAsync(nameof(CanReadPage), new CanReadNavigationArgs(this, ThingName, RemoteName));
		}

		/// <summary>
		/// Gets available fields for a thing.
		/// </summary>
		/// <param name="BareJid">Bare JID</param>
		/// <param name="Thing">Thing reference</param>
		/// <returns>Array of available field names, or null if not able.</returns>
		public static async Task<string[]?> GetAvailableFieldNamesAsync(string BareJid, ThingReference Thing)
		{
			try
			{
				RosterItem? Item = ServiceRef.XmppService.GetRosterItem(BareJid);
				if (Item is null || !Item.HasLastPresence || !Item.LastPresence.IsOnline)
					return null;

				SensorDataClientRequest Request = await ServiceRef.XmppService.RequestSensorReadout(Item.LastPresenceFullJid, [Thing], FieldType.All);
				TaskCompletionSource<bool> Done = new(TaskCreationOptions.RunContinuationsAsynchronously);
				SortedSet<string> Fields = [];

				Task OnFieldsReceivedAsync(object? Sender, IEnumerable<Field> NewFields)
				{
					lock (Fields)
					{
						foreach (Field Field in NewFields)
							Fields.Add(Field.Name);
					}

					return Task.CompletedTask;
				}

				Task OnStateChangedAsync(object? Sender, SensorDataReadoutState NewState)
				{
					if (NewState is SensorDataReadoutState.Done or SensorDataReadoutState.Cancelled or SensorDataReadoutState.Failure)
						Done.TrySetResult(NewState == SensorDataReadoutState.Done);

					return Task.CompletedTask;
				}

				Request.OnFieldsReceived += OnFieldsReceivedAsync;
				Request.OnStateChanged += OnStateChangedAsync;
				try
				{
					if (!await Done.Task.WaitAsync(TimeSpan.FromSeconds(30)))
						return null;

					lock (Fields)
						return [.. Fields];
				}
				finally
				{
					Request.OnStateChanged -= OnStateChangedAsync;
					Request.OnFieldsReceived -= OnFieldsReceivedAsync;
				}
			}
			catch (Exception)
			{
				return null;
			}
		}
	}
}
