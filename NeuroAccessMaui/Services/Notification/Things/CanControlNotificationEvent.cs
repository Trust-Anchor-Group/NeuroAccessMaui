using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.UI.Pages.Things.CanControl;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.DataForms;
using Waher.Things;

namespace NeuroAccessMaui.Services.Notification.Things
{
	/// <summary>
	/// Contains information about a request to control a thing.
	/// </summary>
	public class CanControlNotificationEvent : ThingNotificationEvent
	{
		/// <summary>
		/// Parameters requested
		/// </summary>
		public string[]? Parameters { get; set; }

		/// <summary>
		/// All parameters available
		/// </summary>
		public string[]? AllParameters { get; set; }

		/// <summary>
		/// Opens the event.
		/// </summary>
		/// <returns>The navigation task.</returns>
		public override async Task OpenAsync()
		{
			string ThingName = await ContactInfo.GetFriendlyName(this.BareJid);
			string RemoteName = await ContactInfo.GetFriendlyName(this.RemoteJid);

			await ServiceRef.NavigationService.GoToAsync(nameof(CanControlPage), new CanControlNavigationArgs(this, ThingName, RemoteName));
		}

		/// <summary>
		/// Gets available parameters for a thing.
		/// </summary>
		/// <param name="BareJid">Bare JID</param>
		/// <param name="Thing">Thing reference</param>
		/// <returns>Array of available parameter names, or null if not able.</returns>
		public static async Task<string[]?> GetAvailableParameterNamesAsync(string BareJid, ThingReference Thing)
		{
			try
			{
				RosterItem? Item = ServiceRef.XmppService.GetRosterItem(BareJid);
				if (Item is null || !Item.HasLastPresence || !Item.LastPresence.IsOnline)
					return null;

				TaskCompletionSource<DataForm?> FormTask = new(TaskCreationOptions.RunContinuationsAsynchronously);
				ServiceRef.XmppService.GetControlForm(Item.LastPresenceFullJid,
					System.Globalization.CultureInfo.CurrentCulture.TwoLetterISOLanguageName,
					(Sender, Response) =>
					{
						FormTask.TrySetResult(Response.Ok ? Response.Form : null);
						return Task.CompletedTask;
					}, null, [Thing]);

				DataForm? Form = await FormTask.Task.WaitAsync(TimeSpan.FromSeconds(30));
				if (Form is null)
					return null;

				SortedSet<string> Parameters = [];
				foreach (Field Field in Form.Fields)
				{
					if (!Field.ReadOnly && !string.IsNullOrEmpty(Field.Var))
						Parameters.Add(Field.Var);
				}

				return [.. Parameters];
			}
			catch (Exception)
			{
				return null;
			}
		}
	}
}
