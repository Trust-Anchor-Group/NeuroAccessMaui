using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Pages.Identity;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Abuse;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Events;

namespace NeuroAccessMaui.Services.Contacts
{
	/// <summary>
	/// Requests from people who want to add the user as a contact. They wait here, and in a notification, until the user
	/// answers them. The server sends unanswered requests again each time the app connects, so they are kept in memory only.
	/// </summary>
	public static class ContactRequests
	{
		private static readonly Dictionary<string, ContactRequest> pending = new(StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// Raised when a request has arrived or has been answered.
		/// </summary>
		public static event EventHandler? Changed;

		/// <summary>
		/// Drops requests tied to a closed XMPP session.
		/// </summary>
		internal static void Clear()
		{
			lock (pending)
				pending.Clear();

			RaiseChanged();
		}

		/// <summary>
		/// The requests that wait for an answer, oldest first.
		/// </summary>
		public static IReadOnlyList<ContactRequest> Pending
		{
			get
			{
				lock (pending)
				{
					return [.. pending.Values.OrderBy(Request => Request.Received)];
				}
			}
		}

		/// <summary>
		/// Finds the request from a chat address.
		/// </summary>
		/// <param name="ChatAddress">The chat address.</param>
		/// <returns>The request, if one waits.</returns>
		public static ContactRequest? Find(string? ChatAddress)
		{
			if (string.IsNullOrEmpty(ChatAddress))
				return null;

			lock (pending)
			{
				return pending.TryGetValue(ChatAddress, out ContactRequest? Request) ? Request : null;
			}
		}

		/// <summary>
		/// Adds a request that has arrived, and a notification about it.
		/// </summary>
		/// <param name="Request">The request.</param>
		public static async Task AddAsync(ContactRequest Request)
		{
			lock (pending)
			{
				pending[Request.ChatAddress] = Request;
			}

			RaiseChanged();

			try
			{
				NotificationIntent Intent = new()
				{
					Channel = Constants.PushChannels.Messages,
					Title = ServiceRef.Localizer[nameof(AppResources.ContactRequestWantsToAddYou), Request.Name],
					Body = ServiceRef.Localizer[nameof(AppResources.ContactRequestNotificationBody)],
					Action = NotificationAction.OpenPresenceRequest,
					EntityId = Request.ChatAddress,
					CorrelationId = CorrelationId(Request.ChatAddress),
					Presentation = NotificationPresentation.RenderAndStore
				};

				await Notifications.AddAsync(Intent, NotificationSource.Xmpp, null, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Accepts a request. The person becomes a contact, the request is answered and removed, and then a request is sent
		/// back, so both can chat and see when the other is online.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <returns>The contact.</returns>
		public static async Task<Contact> AcceptAsync(ContactRequest Request)
		{
			await Request.Request.Accept();

			Contact Contact = await ContactStore.AddOrUpdateAsync(Request.ChatAddress, Request.Identity, Request.Name);
			if (Contact.IsBlocked || Contact.StoppedSharing)
			{
				Contact.IsBlocked = false;
				Contact.StoppedSharing = false;
				await ContactStore.SaveAsync(Contact, Contact.GetCard());
			}

			await RemoveAsync(Request.ChatAddress);

			// Asked last, so the contact is saved and the request answered whatever the user then decides.
			await AskBackAsync(Request);
			return Contact;
		}

		/// <summary>
		/// Notes the user's yes to becoming contacts with someone who asked for the user's ID, as the user shares it with them,
		/// so that their contact request is accepted without asking (<see cref="ContactPairings"/>). The yes also lets them see
		/// again when the user is online, if the user had stopped that before. A request from them that already waits is
		/// accepted at once.
		/// </summary>
		/// <param name="ChatAddress">Their chat address.</param>
		/// <param name="LegalId">The ID number of the ID that came with their request for the user's ID.</param>
		/// <param name="SharedId">The ID number of the user's ID, which the user shares with them.</param>
		public static async Task PairAsync(string ChatAddress, string LegalId, string SharedId)
		{
			Contact? Existing = await ContactStore.FindByChatAddressAsync(ChatAddress);
			if (Existing is not null && Existing.StoppedSharing)
			{
				Existing.StoppedSharing = false;
				await ContactStore.SaveAsync(Existing, Existing.GetCard());
			}

			await ContactPairings.AddAsync(ChatAddress, LegalId, SharedId);
			await AcceptWaitingIfPairedAsync(ChatAddress);
		}

		/// <summary>
		/// Accepts a request that waits, if the user has said yes to it meanwhile, as in <see cref="TryAcceptPairedAsync"/>. A
		/// request and the user's yes can arrive in either order, so this runs when either has arrived.
		/// </summary>
		/// <param name="ChatAddress">The chat address the request comes from.</param>
		public static async Task AcceptWaitingIfPairedAsync(string ChatAddress)
		{
			ContactRequest? Waiting = Find(ChatAddress);
			if (Waiting is not null)
				await TryAcceptPairedAsync(Waiting.Request, Waiting.ChatAddress, Waiting.Identity, Waiting.Name);
		}

		/// <summary>
		/// Accepts a request without asking when the user said yes to it when sharing their ID with the person: it comes from
		/// the same chat address, with the same ID, checked and current, within a day (<see cref="ContactPairingRules"/>). The
		/// yes is used once. The person becomes a contact, any notification about the request goes, and a request is sent
		/// back, so both see when the other is online. If the user has since stopped letting them see when the user is online,
		/// the request waits for the user.
		/// </summary>
		/// <param name="Request">The request from the network.</param>
		/// <param name="ChatAddress">The chat address it comes from.</param>
		/// <param name="CheckedIdentity">The ID that came with it, only if the app has checked it, or null.</param>
		/// <param name="Name">Their name.</param>
		/// <returns>If the request was accepted. Otherwise it waits for the user.</returns>
		public static async Task<bool> TryAcceptPairedAsync(PresenceEventArgs Request, string ChatAddress, LegalIdentity? CheckedIdentity,
			string Name)
		{
			Contact? Existing = await ContactStore.FindByChatAddressAsync(ChatAddress);
			if (Existing is not null && Existing.StoppedSharing)
				return false;

			ContactPairing? Pairing = await ContactPairings.TakeAsync(ChatAddress, CheckedIdentity);
			if (Pairing is null)
				return false;

			try
			{
				await Request.Accept();
				await ContactStore.AddOrUpdateAsync(ChatAddress, CheckedIdentity, Name);
			}
			catch (Exception Ex)
			{
				// The request then waits for the user, as any other.
				ServiceRef.LogService.LogException(Ex);
				return false;
			}

			await RemoveAsync(ChatAddress);

			if (!SharesBothWays(ChatAddress))
				await OwnIdActions.SendContactRequestAfterShareAsync(ChatAddress, Pairing.SharedId);

			return true;
		}

		/// <summary>
		/// Adds someone who has shared their ID after the user asked for it and to add them as a contact, and sends them a
		/// contact request. Their app accepts it without asking, as they said yes when they shared, so both see when the other
		/// is online. Nothing is saved or sent unless their ID is found authentic now, is valid now, and has a chat address.
		/// The request goes only while the user still has the ID that asked for theirs; otherwise the user can send one with
		/// the switch on the contact card.
		/// </summary>
		/// <param name="Identity">Their ID, as it came with their answer: the ID the user asked for.</param>
		/// <param name="SharedId">The ID number of the user's ID, which the request for their ID carried.</param>
		/// <returns>The contact, or null when their ID can't be used.</returns>
		public static async Task<Contact?> AddSharedAsync(LegalIdentity Identity, string SharedId)
		{
			ArgumentNullException.ThrowIfNull(Identity);

			string? ChatAddress = Identity[Constants.XmppProperties.Jid];
			if (string.IsNullOrEmpty(ChatAddress) || !ReceivedIdCheck.IsCurrent(Identity) ||
				(await ReceivedIdCheck.CheckAsync(Identity)).Check != IdCheck.Checked)
			{
				return null;
			}

			Contact Card = await ContactStore.AddOrUpdateAsync(ChatAddress, Identity, null);

			if (!SharesBothWays(ChatAddress) && await OwnIdActions.SendContactRequestAfterShareAsync(ChatAddress, SharedId))
			{
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ContactRequestSent), Card.DisplayName]);
			}

			return Card;
		}

		/// <summary>
		/// Gets if the user already sees when someone is online, so no request needs to go to them.
		/// </summary>
		/// <param name="ChatAddress">Their chat address.</param>
		/// <returns>If the user already sees it.</returns>
		private static bool SharesBothWays(string ChatAddress)
		{
			RosterItem? Item = ServiceRef.XmppService.GetRosterItem(ChatAddress);
			return Item is not null && (Item.State == SubscriptionState.To || Item.State == SubscriptionState.Both);
		}

		/// <summary>
		/// The second half of accepting a request: the person may now see when the user is online, and a request is sent back,
		/// so that the user may also see when they are online. Their app accepts the request sent back without asking, so one
		/// tap connects both ways. Each side can later stop sharing with the switches on the contact card.
		/// </summary>
		/// <param name="Request">The request that was accepted.</param>
		/// <remarks>
		/// <para>
		/// The other half is <see cref="IsAcceptedWithoutAsking"/>, which accepts the request sent back.
		/// </para>
		/// <para>
		/// The request sent back carries the user's whole ID, so it goes through
		/// <see cref="OwnIdActions.SendContactRequestAsync"/>, which first lists what the person gets and asks the user to
		/// confirm who they are. The sheet names the person by the ID that came with their request only when that ID's own
		/// chat address is theirs, or else by their whole chat address. It waits its turn if another share is open. If the user
		/// stops there, the person may still see when the user is online, and nothing is sent back; the user can ask later with
		/// the switch on the contact card.
		/// </para>
		/// </remarks>
		private static async Task AskBackAsync(ContactRequest Request)
		{
			RosterItem? Item = ServiceRef.XmppService.GetRosterItem(Request.ChatAddress);
			if (Item is null || (Item.State != SubscriptionState.To && Item.State != SubscriptionState.Both))
				await OwnIdActions.SendContactRequestAsync(Request.ChatAddress, OwnIdActions.CheckedNameOf(Request.Identity, Request.ChatAddress),
					null, true);
		}

		/// <summary>
		/// If a request is accepted without asking the user: it is the request sent back by someone who accepted the user's own
		/// request, or it comes from someone the user already shares with. This is the other half of
		/// <see cref="AskBackAsync"/>. If the user has stopped letting the person see when they are online, the
		/// request waits for the user to answer it.
		/// </summary>
		/// <param name="Item">The person's entry in the user's list on the server, if any.</param>
		/// <param name="Contact">The person's contact, if any.</param>
		/// <returns>If the request is accepted without asking.</returns>
		public static bool IsAcceptedWithoutAsking(RosterItem? Item, Contact? Contact)
		{
			if (Contact is not null && Contact.StoppedSharing)
				return false;

			return Item is not null && (Item.State != SubscriptionState.None || Item.PendingSubscription == PendingSubscription.Subscribe);
		}

		/// <summary>
		/// Turns down a request and blocks the person, so later requests from them are turned down without asking. If a reason
		/// is given, the person is also reported to the server.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <param name="Reason">Why the person is reported, or null to only block them.</param>
		public static async Task BlockAsync(ContactRequest Request, ReportingReason? Reason)
		{
			await Request.Request.Decline();

			Contact Contact = await ContactStore.FindByChatAddressAsync(Request.ChatAddress) ??
				await ContactStore.AddOrUpdateAsync(Request.ChatAddress, null, Request.Name);

			if (!Contact.IsBlocked)
			{
				Contact.IsBlocked = true;
				await ContactStore.SaveAsync(Contact, Contact.GetCard());
			}

			if (Reason.HasValue)
				await ServiceRef.XmppService.ReportAsync(Request.ChatAddress, Reason.Value);

			await RemoveAsync(Request.ChatAddress);
		}

		/// <summary>
		/// Removes a request, and its notification, when it has been answered. A yes the user gave to it before it came
		/// (<see cref="PairAsync"/>) goes too.
		/// </summary>
		/// <param name="ChatAddress">The chat address it came from.</param>
		public static async Task RemoveAsync(string ChatAddress)
		{
			bool Removed;

			lock (pending)
			{
				Removed = pending.Remove(ChatAddress);
			}

			if (Removed)
				RaiseChanged();

			try
			{
				string Correlation = CorrelationId(ChatAddress);
				IReadOnlyList<NotificationRecord> Records = await Notifications.GetAsync(new NotificationQuery()
				{
					Channels = [Constants.PushChannels.Messages]
				}, CancellationToken.None);

				string[] Ids = [.. Records.Where(Record => Record.CorrelationId == Correlation).Select(Record => Record.Id)];
				if (Ids.Length > 0)
					await Notifications.DeleteAsync(Ids, CancellationToken.None);

				await ContactPairings.RemoveAsync(ChatAddress);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		private static INotificationServiceV2 Notifications => ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();

		/// <summary>
		/// What ties the notification about a request to the request, so the notification goes when the request is answered.
		/// </summary>
		private static string CorrelationId(string ChatAddress)
		{
			return "ContactRequest:" + ChatAddress.ToLowerInvariant();
		}

		private static void RaiseChanged()
		{
			try
			{
				Changed?.Invoke(null, EventArgs.Empty);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}
	}
}
