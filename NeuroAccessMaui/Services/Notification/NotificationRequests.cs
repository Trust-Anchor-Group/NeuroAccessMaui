using System.Text.Json;

namespace NeuroAccessMaui.Services.Notification
{
	/// <summary>
	/// Decides what a stored notification asks the user, if anything, how long it waits for an answer, and where the
	/// notification list shows it. Home's Needs you, the notification list and the request pages all use it, so they agree.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. It reads the action, channel, entity, correlation ID and extras
	/// that the app's producers and push rules put on each notification.
	/// </remarks>
	public static class NotificationRequests
	{
		/// <summary>
		/// The channel of the access requests for things. It equals <c>Constants.PushChannels.Provisioning</c>.
		/// </summary>
		public const string ThingsChannel = "Provisioning";

		/// <summary>
		/// The extra that holds a petition's identifier.
		/// </summary>
		public const string PetitionIdKey = "petitionId";

		/// <summary>
		/// The extra that holds why the one who asks says they ask.
		/// </summary>
		public const string PurposeKey = "purpose";

		/// <summary>
		/// The extra that holds the contract a request is about.
		/// </summary>
		public const string ContractIdKey = "contractId";

		/// <summary>
		/// The extra that holds the ID asked to sign, on signature petitions and peer reviews.
		/// </summary>
		public const string SignatoryIdKey = "signatoryId";

		/// <summary>
		/// The extra that holds what is to be signed, in Base64, on signature petitions and peer reviews.
		/// </summary>
		public const string ContentToSignKey = "contentToSign";

		/// <summary>
		/// The extra that holds the ID of the one who asks.
		/// </summary>
		public const string RequestorIdentityIdKey = "requestorIdentityId";

		/// <summary>
		/// The extra that holds the ID asked to be shown, on requests to see the user's ID.
		/// </summary>
		public const string RequestedIdentityIdKey = "requestedIdentityId";

		/// <summary>
		/// The extra that tells requests of the same action apart, such as an invitation among contract notifications.
		/// </summary>
		public const string KindKey = "kind";

		/// <summary>
		/// The value of <see cref="KindKey"/> on a contract invitation.
		/// </summary>
		public const string InvitationKind = "invitation";

		/// <summary>
		/// The value of <see cref="KindKey"/> on a request to confirm someone's details for their ID application.
		/// </summary>
		public const string PeerReviewKind = "peerReview";

		/// <summary>
		/// The extra that holds who sent a contract invitation.
		/// </summary>
		public const string FromJidKey = "fromJid";

		/// <summary>
		/// The extra that holds the message of a contract invitation.
		/// </summary>
		public const string MessageKey = "message";

		/// <summary>
		/// The extra that holds the sender on a stored push, which has no entity of its own.
		/// </summary>
		public const string FromKey = "from";

		/// <summary>
		/// Decides what a notification asks the user to answer.
		/// </summary>
		/// <param name="Action">The notification's action, as stored: a name from <see cref="NotificationAction"/>.</param>
		/// <param name="Channel">The notification's channel.</param>
		/// <param name="ExtrasJson">The notification's extras, as a JSON object of strings.</param>
		/// <returns>What the notification asks, or <see cref="NotificationRequestKind.None"/> if it only informs.</returns>
		public static NotificationRequestKind Classify(string? Action, string? Channel, string? ExtrasJson)
		{
			return Classify(Action, Channel, ParseExtras(ExtrasJson));
		}

		/// <summary>
		/// Describes what a notification asks the user: the kind of request, who asks, why, and what it is about.
		/// </summary>
		/// <param name="Action">The notification's action, as stored: a name from <see cref="NotificationAction"/>.</param>
		/// <param name="Channel">The notification's channel.</param>
		/// <param name="EntityId">The notification's entity: the address of the one who asks, for petitions and contact
		/// requests, or the contract, for contract notifications.</param>
		/// <param name="CorrelationId">The notification's correlation ID: the petition ID, for petitions.</param>
		/// <param name="ExtrasJson">The notification's extras, as a JSON object of strings.</param>
		/// <returns>The request, or null if the notification only informs.</returns>
		public static NotificationRequest? Describe(string? Action, string? Channel, string? EntityId, string? CorrelationId,
			string? ExtrasJson)
		{
			IReadOnlyDictionary<string, string> Extras = ParseExtras(ExtrasJson);
			NotificationRequestKind Kind = Classify(Action, Channel, Extras);
			string? Purpose = ValueOf(Extras, PurposeKey);
			string? RequestorIdentityId = ValueOf(Extras, RequestorIdentityIdKey);

			switch (Kind)
			{
				case NotificationRequestKind.None:
					return null;

				case NotificationRequestKind.ContractInvitation:
					return new NotificationRequest(Kind, ValueOf(Extras, FromJidKey), null, ValueOf(Extras, MessageKey),
						NonEmpty(EntityId) ?? ValueOf(Extras, ContractIdKey), null);

				case NotificationRequestKind.ContactRequest:
				case NotificationRequestKind.ThingAccess:
					return new NotificationRequest(Kind, NonEmpty(EntityId), null, null, null, null);

				default:
					string? Requestor = NonEmpty(EntityId) ?? ValueOf(Extras, FromKey);
					string? PetitionId = ValueOf(Extras, PetitionIdKey) ?? NonEmpty(CorrelationId);
					string? ContractId = Kind == NotificationRequestKind.ContractAccess ? ValueOf(Extras, ContractIdKey) : null;

					return new NotificationRequest(Kind, Requestor, PetitionId, Purpose, ContractId, RequestorIdentityId);
			}
		}

		/// <summary>
		/// Gets if a request stays under Needs you until it is answered, rather than leaving when it is opened. That needs
		/// every way of answering it to mark it answered: the request pages do it for petitions, the contact requests remove
		/// their notifications when answered, signing a contract marks its invitations answered, declining it removes them,
		/// and the page of a question about one of the user's things marks the questions its answer covers.
		/// </summary>
		/// <param name="Kind">What the notification asks.</param>
		/// <returns>If the request waits until it is answered.</returns>
		public static bool StaysUntilAnswered(NotificationRequestKind Kind)
		{
			return Kind switch
			{
				NotificationRequestKind.IdRequest or
				NotificationRequestKind.Signature or
				NotificationRequestKind.PeerReview or
				NotificationRequestKind.ContractAccess or
				NotificationRequestKind.ContractInvitation or
				NotificationRequestKind.ThingAccess or
				NotificationRequestKind.ContactRequest => true,
				_ => false
			};
		}

		/// <summary>
		/// Gets if an answered request stays answered when a copy of it comes again, for example as a push after the user
		/// answered it in the app. That holds for petitions, whose IDs are never used for another request, and for an
		/// invitation to a contract the user has signed. A contact request is keyed by the person, so a new request from them
		/// must show again.
		/// </summary>
		/// <param name="Kind">What the notification asks.</param>
		/// <returns>If a repeated copy leaves the answered notification as it is.</returns>
		public static bool StaysAnsweredWhenRepeated(NotificationRequestKind Kind)
		{
			return Kind switch
			{
				NotificationRequestKind.IdRequest or
				NotificationRequestKind.Signature or
				NotificationRequestKind.PeerReview or
				NotificationRequestKind.ContractAccess or
				NotificationRequestKind.ContractInvitation => true,
				_ => false
			};
		}

		/// <summary>
		/// Gets if a notification waits for the user's answer, and so is listed under Needs you.
		/// </summary>
		/// <param name="Kind">What the notification asks.</param>
		/// <param name="State">The notification's state.</param>
		/// <returns>If it waits for an answer.</returns>
		public static bool IsWaiting(NotificationRequestKind Kind, NotificationState State)
		{
			return Kind != NotificationRequestKind.None && State != NotificationState.Consumed;
		}

		/// <summary>
		/// Gets if opening a notification answers it. Opening only reads a request that stays until it is answered; anything
		/// else is done with once it is opened.
		/// </summary>
		/// <param name="Kind">What the notification asks.</param>
		/// <returns>If opening it marks it consumed.</returns>
		public static bool OpeningConsumes(NotificationRequestKind Kind)
		{
			return !StaysUntilAnswered(Kind);
		}

		/// <summary>
		/// Gets the part of the notification list that shows a notification: Needs you while a request waits, else Today or
		/// Earlier by the day it came.
		/// </summary>
		/// <param name="Kind">What the notification asks.</param>
		/// <param name="State">The notification's state.</param>
		/// <param name="CreatedLocal">When the notification came, in local time.</param>
		/// <param name="TodayLocal">Today, in local time.</param>
		/// <returns>The section.</returns>
		public static NotificationSection SectionOf(NotificationRequestKind Kind, NotificationState State, DateTime CreatedLocal,
			DateTime TodayLocal)
		{
			if (IsWaiting(Kind, State))
				return NotificationSection.NeedsYou;

			return CreatedLocal.Date >= TodayLocal.Date ? NotificationSection.Today : NotificationSection.Earlier;
		}

		/// <summary>
		/// Gets if a notification is new to the user: neither read nor opened.
		/// </summary>
		/// <param name="State">The notification's state.</param>
		/// <returns>If it is unread.</returns>
		public static bool IsUnread(NotificationState State)
		{
			return State is NotificationState.New or NotificationState.Delivered;
		}

		/// <summary>
		/// Reads a notification's extras.
		/// </summary>
		/// <param name="ExtrasJson">The extras, as a JSON object of strings.</param>
		/// <returns>The extras, with keys compared ignoring case, or none if the text is empty or not such an object.</returns>
		public static IReadOnlyDictionary<string, string> ParseExtras(string? ExtrasJson)
		{
			Dictionary<string, string> Result = new(StringComparer.OrdinalIgnoreCase);

			if (string.IsNullOrWhiteSpace(ExtrasJson))
				return Result;

			try
			{
				Dictionary<string, string>? Parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(ExtrasJson);
				if (Parsed is not null)
				{
					foreach (KeyValuePair<string, string> Pair in Parsed)
						Result[Pair.Key] = Pair.Value;
				}
			}
			catch (JsonException)
			{
				// Extras that are not a JSON object of strings count as none.
			}

			return Result;
		}

		/// <summary>
		/// Decides what a notification asks, from its parsed extras.
		/// </summary>
		/// <param name="Action">The notification's action, as stored.</param>
		/// <param name="Channel">The notification's channel.</param>
		/// <param name="Extras">The notification's extras.</param>
		/// <returns>What the notification asks.</returns>
		private static NotificationRequestKind Classify(string? Action, string? Channel, IReadOnlyDictionary<string, string> Extras)
		{
			if (string.IsNullOrWhiteSpace(Action) || !Enum.TryParse(Action.Trim(), true, out NotificationAction Parsed))
				return NotificationRequestKind.None;

			switch (Parsed)
			{
				case NotificationAction.OpenContract:
					// Other contract notifications tell that a contract was signed, changed or removed.
					return string.Equals(ValueOf(Extras, KindKey), InvitationKind, StringComparison.OrdinalIgnoreCase)
						? NotificationRequestKind.ContractInvitation
						: NotificationRequestKind.None;

				case NotificationAction.OpenPetition:
					// A peer review is a signature petition too, so it is told apart first.
					if (string.Equals(ValueOf(Extras, KindKey), PeerReviewKind, StringComparison.OrdinalIgnoreCase))
						return NotificationRequestKind.PeerReview;

					if (ValueOf(Extras, ContractIdKey) is not null)
						return NotificationRequestKind.ContractAccess;

					if (ValueOf(Extras, SignatoryIdKey) is not null)
						return NotificationRequestKind.Signature;

					return NotificationRequestKind.IdRequest;

				case NotificationAction.OpenPresenceRequest:
					return string.Equals(Channel?.Trim(), ThingsChannel, StringComparison.OrdinalIgnoreCase)
						? NotificationRequestKind.ThingAccess
						: NotificationRequestKind.ContactRequest;

				default:
					return NotificationRequestKind.None;
			}
		}

		/// <summary>
		/// Gets if a stored notification is the request an answer is for: the same correlation ID, the same kind of request,
		/// and the same sender. The correlation ID alone is not enough, because whoever sends a petition chooses its ID, and
		/// could choose the ID of someone else's request to make it look answered. An invitation is about a contract instead,
		/// whose ID the server gives: signing or declining the contract answers every invitation to it, whoever sent it.
		/// </summary>
		/// <param name="Kind">The kind of request that was answered.</param>
		/// <param name="Sender">The address of the one who asked, full or bare. Not used for invitations.</param>
		/// <param name="CorrelationId">The answered request's correlation ID: the petition ID, for petitions.</param>
		/// <param name="RecordAction">The stored notification's action.</param>
		/// <param name="RecordChannel">The stored notification's channel.</param>
		/// <param name="RecordEntityId">The stored notification's entity.</param>
		/// <param name="RecordCorrelationId">The stored notification's correlation ID.</param>
		/// <param name="RecordExtrasJson">The stored notification's extras.</param>
		/// <returns>If the answer is for the stored notification.</returns>
		public static bool IsAnswerFor(NotificationRequestKind Kind, string? Sender, string? CorrelationId, string? RecordAction,
			string? RecordChannel, string? RecordEntityId, string? RecordCorrelationId, string? RecordExtrasJson)
		{
			if (Kind == NotificationRequestKind.None || string.IsNullOrWhiteSpace(CorrelationId) ||
				!string.Equals(NonEmpty(RecordCorrelationId), CorrelationId.Trim(), StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}

			NotificationRequest? Request = Describe(RecordAction, RecordChannel, RecordEntityId, RecordCorrelationId, RecordExtrasJson);
			if (Request is null || Request.Kind != Kind)
				return false;

			if (Kind == NotificationRequestKind.ContractInvitation)
				return string.Equals(Request.ContractId, CorrelationId.Trim(), StringComparison.OrdinalIgnoreCase);

			if (Request.RequestorAddress is null || string.IsNullOrWhiteSpace(Sender))
				return false;

			return string.Equals(BareAddressOf(Request.RequestorAddress), BareAddressOf(Sender), StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets an address without its resource, the part after the first /.
		/// </summary>
		/// <param name="Address">The address.</param>
		/// <returns>The address without its resource, trimmed.</returns>
		private static string BareAddressOf(string Address)
		{
			string Result = Address.Trim();
			int Slash = Result.IndexOf('/');

			return Slash >= 0 ? Result[..Slash] : Result;
		}

		/// <summary>
		/// Gets a value from the extras.
		/// </summary>
		/// <param name="Extras">The extras.</param>
		/// <param name="Key">The value's key.</param>
		/// <returns>The value, trimmed, or null if it is missing or blank.</returns>
		private static string? ValueOf(IReadOnlyDictionary<string, string> Extras, string Key)
		{
			return Extras.TryGetValue(Key, out string? Value) ? NonEmpty(Value) : null;
		}

		/// <summary>
		/// Gets a text, trimmed, unless it is blank.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>The trimmed text, or null if it is missing or blank.</returns>
		private static string? NonEmpty(string? Text)
		{
			return string.IsNullOrWhiteSpace(Text) ? null : Text.Trim();
		}
	}
}
