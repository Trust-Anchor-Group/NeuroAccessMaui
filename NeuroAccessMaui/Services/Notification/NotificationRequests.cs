using System.Text.Json;

namespace NeuroAccessMaui.Services.Notification
{
	/// <summary>
	/// Decides what a stored notification asks the user, if anything, how long it waits for an answer, where the notification
	/// list shows it, and what removing it does. Home's Needs you, the notification list and the request pages all use it, so
	/// they agree.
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
		/// How long a website's sign-in request can be answered after it came. The server that makes a sign-in code forgets
		/// it five minutes after it made it, so an older request can't sign anyone in.
		/// </summary>
		public static readonly TimeSpan SignInLifetime = TimeSpan.FromMinutes(5);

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
		/// and the page of a question about one of the user's things marks the questions its answer covers. A website's
		/// sign-in request also leaves once it has expired, see <see cref="ExpiresAt"/>.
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
		/// Gets if the notification list, and Needs you on Home, show a stored notification: a notice until the user removes
		/// it, and a request while it waits for an answer, unless the user removed it. A request that is answered, declined
		/// or has expired is no longer listed. Its record is kept, so a later copy of the request, and the pages that show
		/// requests where they live, still find it.
		/// </summary>
		/// <param name="Kind">What the notification asks.</param>
		/// <param name="State">The notification's state.</param>
		/// <param name="IsDismissed">If the user has removed it from the list.</param>
		/// <returns>If it is listed.</returns>
		public static bool IsListed(NotificationRequestKind Kind, NotificationState State, bool IsDismissed)
		{
			if (IsDismissed)
				return false;

			return Kind == NotificationRequestKind.None || State != NotificationState.Consumed;
		}

		/// <summary>
		/// Gets what removing a notification from the list does: a notice is deleted, and a request is only hidden. A hidden
		/// request is not answered, and whoever asked is not told. It can still be answered where it lives, see
		/// <see cref="PlaceOf"/>, and an answer there still marks it.
		/// </summary>
		/// <param name="Kind">What the notification asks.</param>
		/// <returns>What removing it does.</returns>
		public static NotificationDismissal DismissalOf(NotificationRequestKind Kind)
		{
			return Kind == NotificationRequestKind.None ? NotificationDismissal.Delete : NotificationDismissal.Hide;
		}

		/// <summary>
		/// Gets if removing a notification asks the user first: it does for a request that still waits for an answer, and
		/// says what happens to the request. A notice is removed at once, with Undo.
		/// </summary>
		/// <param name="Kind">What the notification asks.</param>
		/// <param name="State">The notification's state.</param>
		/// <returns>If removing it asks first.</returns>
		public static bool AsksBeforeDismissing(NotificationRequestKind Kind, NotificationState State)
		{
			return IsWaiting(Kind, State);
		}

		/// <summary>
		/// Gets where a request can still be answered once the user has removed it from the notification list.
		/// </summary>
		/// <param name="Kind">What the notification asks.</param>
		/// <returns>The place, or <see cref="NotificationRequestPlace.NotificationsOnly"/> when there is none.</returns>
		public static NotificationRequestPlace PlaceOf(NotificationRequestKind Kind)
		{
			return Kind switch
			{
				NotificationRequestKind.ContractInvitation or
				NotificationRequestKind.ContractAccess => NotificationRequestPlace.Contracts,
				NotificationRequestKind.ContactRequest => NotificationRequestPlace.Contacts,
				NotificationRequestKind.ThingAccess => NotificationRequestPlace.Things,
				_ => NotificationRequestPlace.NotificationsOnly
			};
		}

		/// <summary>
		/// Gets if a request the user removed from the list stays removed when a copy of it comes again, such as a push after
		/// the message, or a contact request the server sends again each time the app connects. The copy is then dropped.
		/// That holds only while the removed request still waits, and only for a copy from the same one who asked:
		/// <list type="bullet">
		/// <item>Once the removed request is answered, a copy is a new request, for example the same person asking again for
		/// access to the same thing, which must show and wait again.</item>
		/// <item>A copy from someone else is another request that only shares the ID, for example a real invitation to a
		/// contract after a forged one to the same contract was removed. It must not stay hidden with it.</item>
		/// </list>
		/// </summary>
		/// <param name="Hidden">The removed request, as described by <see cref="Describe"/>.</param>
		/// <param name="HiddenState">The removed request's state.</param>
		/// <param name="Incoming">The copy that came, as described by <see cref="Describe"/>.</param>
		/// <returns>If the copy is dropped and the removed request stays hidden.</returns>
		public static bool StaysHiddenWhenRepeated(NotificationRequest? Hidden, NotificationState HiddenState, NotificationRequest? Incoming)
		{
			if (Hidden is null || Incoming is null || Hidden.Kind != Incoming.Kind || !IsWaiting(Hidden.Kind, HiddenState))
				return false;

			// An unknown sender on either side can't be shown to be the same, so the copy shows.
			if (Hidden.RequestorAddress is null || Incoming.RequestorAddress is null)
				return false;

			return string.Equals(BareAddressOf(Hidden.RequestorAddress), BareAddressOf(Incoming.RequestorAddress),
				StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets if a stored notification may be pruned when there are too many: anything but a request that still waits for
		/// the user's answer, so others can't push a request out of Needs you, or out of where it lives, by sending many. A
		/// request the user removed from the list that lives nowhere else can no longer be answered, so it may be pruned.
		/// </summary>
		/// <param name="Kind">What the notification asks.</param>
		/// <param name="State">The notification's state.</param>
		/// <param name="IsDismissed">If the user has removed it from the list.</param>
		/// <returns>If it may be pruned.</returns>
		public static bool IsPrunable(NotificationRequestKind Kind, NotificationState State, bool IsDismissed)
		{
			if (!IsWaiting(Kind, State))
				return true;

			return IsDismissed && PlaceOf(Kind) == NotificationRequestPlace.NotificationsOnly;
		}

		/// <summary>
		/// Gets if a notification is a website's sign-in request: a request to sign in the form a server's sign-in gives,
		/// whose petition ID is what it asks to sign, in Base64 for URLs.
		/// </summary>
		/// <remarks>
		/// Anyone can choose a petition ID, so the form says nothing about who asks. It is only used to let the request
		/// expire, which can only take the sender's own request out of Needs you sooner.
		/// </remarks>
		/// <param name="Action">The notification's action, as stored.</param>
		/// <param name="Channel">The notification's channel.</param>
		/// <param name="CorrelationId">The notification's correlation ID: the petition ID.</param>
		/// <param name="ExtrasJson">The notification's extras.</param>
		/// <returns>If it is a website's sign-in request.</returns>
		public static bool IsWebsiteSignIn(string? Action, string? Channel, string? CorrelationId, string? ExtrasJson)
		{
			// Only petitions can be sign-ins, so the extras of other notifications are not read.
			if (string.IsNullOrWhiteSpace(Action) || !Enum.TryParse(Action.Trim(), true, out NotificationAction Parsed) ||
				Parsed != NotificationAction.OpenPetition)
			{
				return false;
			}

			IReadOnlyDictionary<string, string> Extras = ParseExtras(ExtrasJson);
			if (Classify(Action, Channel, Extras) != NotificationRequestKind.Signature)
				return false;

			string? PetitionId = ValueOf(Extras, PetitionIdKey) ?? NonEmpty(CorrelationId);
			string? Content = ValueOf(Extras, ContentToSignKey);

			if (PetitionId is null || Content is null)
				return false;

			return string.Equals(PetitionId, ToBase64Url(Content), StringComparison.Ordinal);
		}

		/// <summary>
		/// Gets when a request stops waiting by itself, because it can no longer be answered: a website's sign-in request
		/// <see cref="SignInLifetime"/> after it came. Every other request waits until it is answered.
		/// </summary>
		/// <param name="Action">The notification's action, as stored.</param>
		/// <param name="Channel">The notification's channel.</param>
		/// <param name="CorrelationId">The notification's correlation ID.</param>
		/// <param name="ExtrasJson">The notification's extras.</param>
		/// <param name="ReceivedUtc">When the notification came, in UTC.</param>
		/// <returns>When it expires, in UTC, or null if it waits until it is answered.</returns>
		public static DateTime? ExpiresAt(string? Action, string? Channel, string? CorrelationId, string? ExtrasJson, DateTime ReceivedUtc)
		{
			if (!IsWebsiteSignIn(Action, Channel, CorrelationId, ExtrasJson))
				return null;

			return ReceivedUtc > DateTime.MaxValue - SignInLifetime ? DateTime.MaxValue : ReceivedUtc + SignInLifetime;
		}

		/// <summary>
		/// Gets if a request has expired: it can no longer be answered, so it leaves Needs you as if answered. See
		/// <see cref="ExpiresAt"/>.
		/// </summary>
		/// <param name="Action">The notification's action, as stored.</param>
		/// <param name="Channel">The notification's channel.</param>
		/// <param name="CorrelationId">The notification's correlation ID.</param>
		/// <param name="ExtrasJson">The notification's extras.</param>
		/// <param name="ReceivedUtc">When the notification came, in UTC.</param>
		/// <param name="UtcNow">The time now, in UTC.</param>
		/// <returns>If it has expired.</returns>
		public static bool HasExpired(string? Action, string? Channel, string? CorrelationId, string? ExtrasJson, DateTime ReceivedUtc,
			DateTime UtcNow)
		{
			DateTime? Expires = ExpiresAt(Action, Channel, CorrelationId, ExtrasJson, ReceivedUtc);
			return Expires.HasValue && UtcNow >= Expires.Value;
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
		/// Turns Base64 into Base64 for URLs, without padding, the form a server's sign-in gives its petition IDs.
		/// </summary>
		/// <param name="Base64">The text in Base64.</param>
		/// <returns>The same bytes in Base64 for URLs.</returns>
		private static string ToBase64Url(string Base64)
		{
			return Base64.TrimEnd('=').Replace('+', '-').Replace('/', '_');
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
