using System.Collections.Concurrent;
using System.Globalization;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.Notification;
using Waher.Networking.XMPP;
using Waher.Persistence;

namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// The access requests for things, as the notification records keep them. The records are the one source for requests:
	/// the server's questions are stored with <see cref="CreateIntentAsync"/>, opening one routes to the request page with
	/// <see cref="RouteAsync"/>, and answering one marks every record it answers with <see cref="MarkAnsweredAsync"/>, so the
	/// request leaves Needs you everywhere. A push that told about a question while the phone was offline is only a pointer to
	/// the question's message copy, and <see cref="Start"/> keeps it so.
	/// </summary>
	public static class ThingAccessNotifications
	{
		/// <summary>
		/// How long a push copy is kept after its message copy has come, so a tap on its system notification still finds it.
		/// </summary>
		private static readonly TimeSpan pushCopyGrace = TimeSpan.FromMinutes(10);

		/// <summary>
		/// How long the app waits, connected, for the message copy of a push copy before the push copy counts as lost.
		/// </summary>
		private static readonly TimeSpan lostWait = TimeSpan.FromMinutes(2);

		/// <summary>
		/// How long the app waits, connected, for the message copy of a push copy before the push copy counts as lost.
		/// </summary>
		public static TimeSpan LostWait => lostWait;

		/// <summary>
		/// When the app first saw each push copy while running, by request.
		/// </summary>
		private static readonly ConcurrentDictionary<string, DateTime> firstSeen = new(StringComparer.Ordinal);

		/// <summary>
		/// The answers the server did not confirm in time, by request, while the app runs. Only the same answer can be sent
		/// again for such a request.
		/// </summary>
		private static readonly ConcurrentDictionary<string, ThingAccessAnswer> unconfirmed = new(StringComparer.Ordinal);

		private static readonly SemaphoreSlim tidyLock = new(1, 1);
		private static readonly object connectionLock = new();
		private static DateTime? connectedSinceUtc;
		private static int started;
		private static int tidyPending;

		/// <summary>
		/// Creates the notification for a question the server asks the owner of a thing. Its title names who asks and the
		/// thing, and its extras keep the whole request, so the request page can answer it later.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <returns>The notification to store.</returns>
		public static async Task<NotificationIntent> CreateIntentAsync(ThingAccessRequest Request)
		{
			string RemoteName = await RemoteNameAsync(Request);
			string ThingName = await ThingNameAsync(Request);

			NotificationIntent Intent = new()
			{
				Channel = Constants.PushChannels.Provisioning,
				Title = ServiceRef.Localizer[ThingAccessTexts.TitleKey(Request.Kind), RemoteName, ThingName],
				Body = ServiceRef.Localizer[ThingAccessTexts.BodyKey(Request.Kind)],
				Action = NotificationAction.OpenPresenceRequest,
				EntityId = Request.RemoteJid,
				CorrelationId = Request.CorrelationId,
				Presentation = NotificationPresentation.StoreOnly
			};

			foreach (KeyValuePair<string, string> Extra in Request.ToExtras())
				Intent.Extras[Extra.Key] = Extra.Value;

			return Intent;
		}

		/// <summary>
		/// Starts looking after the push copies of access requests: a push from anyone but the account's provisioning service
		/// is ignored, and a push copy is removed once its message copy has come, so one request is one row in Needs you,
		/// Notifications and My things. Calling it again does nothing.
		/// </summary>
		public static void Start()
		{
			if (Interlocked.Exchange(ref started, 1) == 1)
				return;

			try
			{
				INotificationServiceV2 Service = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
				_ = Service.AddIgnoreFilter(IgnoreUntrustedPush);
				Service.OnNotificationAdded += Service_OnNotificationAdded;

				ServiceRef.XmppService.ConnectionStateChanged += XmppService_ConnectionStateChanged;
				if (ServiceRef.XmppService.IsOnline)
				{
					lock (connectionLock)
					{
						connectedSinceUtc ??= DateTime.UtcNow;
					}
				}
			}
			catch (Exception Ex)
			{
				Interlocked.Exchange(ref started, 0);
				ServiceRef.LogService.LogException(Ex);
				return;
			}

			_ = TidyInTurnAsync();
		}

		/// <summary>
		/// Opens the request page for an access request someone tapped.
		/// </summary>
		/// <remarks>
		/// A push copy opens its message copy, which holds the whole question. Without one yet, the page opens on the push copy
		/// and waits for the rest. A push from anyone but the account's provisioning service is not a request. A request stored
		/// before the app kept its details can't be answered here, although the server may still wait for it, so the user is
		/// told how to let them ask again, and the notification counts as answered.
		/// </remarks>
		/// <param name="Intent">The notification.</param>
		/// <returns>How the notification was routed.</returns>
		public static async Task<NotificationRouteResult> RouteAsync(NotificationIntent Intent)
		{
			ThingAccessRequest? Request = RequestOf(Intent.EntityId, Intent.Extras);

			if (Request is null)
			{
				await ServiceRef.AlertService.ShowNoticeAsync(ServiceRef.Localizer[nameof(AppResources.AlertThingOldRequestTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertThingOldRequestBody)]);

				return NotificationRouteResult.NoLongerWaiting;
			}

			if (Request.IsPushCopy)
			{
				if (!IsTrusted(Request))
				{
					await ServiceRef.AlertService.ShowNoticeAsync(ServiceRef.Localizer[nameof(AppResources.AlertNotificationRequestGoneTitle)],
						ServiceRef.Localizer[nameof(AppResources.PetitionNoLongerAvailable)]);

					return NotificationRouteResult.NoLongerWaiting;
				}

				Request = await FindMessageCopyAsync(Request) ?? Request;
			}

			DateTime? AskedAt = await FindAskedAtAsync(Request);

			await ServiceRef.NavigationService.GoToAsync(nameof(ThingAccessPage), new ThingAccessNavigationArgs(Request, AskedAt));
			return NotificationRouteResult.Success;
		}

		/// <summary>
		/// Reads the request a notification record holds.
		/// </summary>
		/// <param name="Record">The record.</param>
		/// <returns>The request, or null if the record holds none that can be answered.</returns>
		public static ThingAccessRequest? RequestOf(NotificationRecord Record)
		{
			return ThingAccessRequest.FromExtras(Record.EntityId, NotificationRequests.ParseExtras(Record.ExtrasJson));
		}

		/// <summary>
		/// Gets the access requests that wait for the user's answer, newest first: the records that Needs you lists on the
		/// thing's channel. A request is listed once: a push copy is left out when its message copy has come, and a push from
		/// anyone but the account's provisioning service is left out altogether.
		/// </summary>
		/// <returns>The waiting records.</returns>
		public static async Task<IReadOnlyList<NotificationRecord>> GetWaitingAsync()
		{
			await TidyInTurnAsync();

			IReadOnlyList<NotificationRecord> Records = await GetRecordsAsync();
			List<ThingAccessRequest> MessageCopies = [];
			List<NotificationRecord> Result = [];

			foreach (NotificationRecord Record in Records)
			{
				ThingAccessRequest? Request = RequestOf(Record);
				if (Request is not null && !Request.IsPushCopy)
					MessageCopies.Add(Request);
			}

			foreach (NotificationRecord Record in Records)
			{
				NotificationRequestKind Kind = NotificationRequests.Classify(Record.Action, Record.Channel, Record.ExtrasJson);
				if (!NotificationRequests.IsWaiting(Kind, Record.State))
					continue;

				ThingAccessRequest? Request = RequestOf(Record);
				if (Request is not null && Request.IsPushCopy &&
					(!IsTrusted(Request) || MessageCopies.Exists(Request.IsSameAs)))
				{
					continue;
				}

				Result.Add(Record);
			}

			return [.. Result.OrderByDescending(Record => Record.TimestampCreated)];
		}

		/// <summary>
		/// Finds the message copy of a request, which holds the whole question, if it has come: the newest, waiting or not. The
		/// request page decides from <see cref="IsWaitingAsync"/> if it can still be answered.
		/// </summary>
		/// <param name="Request">The request, usually a push copy.</param>
		/// <returns>The message copy, or null if none has come.</returns>
		public static async Task<ThingAccessRequest?> FindMessageCopyAsync(ThingAccessRequest Request)
		{
			foreach (NotificationRecord Record in await GetRecordsAsync())
			{
				ThingAccessRequest? Other = RequestOf(Record);
				if (Other is not null && !Other.IsPushCopy && Other.IsSameAs(Request))
					return Other;
			}

			return null;
		}

		/// <summary>
		/// Gets if a request still waits for the user's answer: its message copy waits, or, before the message copy has come, a
		/// push copy waits. A request with no record at all does not wait.
		/// </summary>
		/// <remarks>
		/// The server keeps every answer to a rule in order and the first that matches decides, so a second answer to an
		/// answered request would change nothing. The request page sends nothing for a request that does not wait.
		/// </remarks>
		/// <param name="Request">The request.</param>
		/// <returns>If it waits.</returns>
		public static async Task<bool> IsWaitingAsync(ThingAccessRequest Request)
		{
			bool HasMessageCopy = false;
			bool MessageCopyWaits = false;
			bool PushCopyWaits = false;

			foreach (NotificationRecord Record in await GetRecordsAsync())
			{
				ThingAccessRequest? Other = RequestOf(Record);
				if (Other is null || !Other.IsSameAs(Request))
					continue;

				NotificationRequestKind Kind = NotificationRequests.Classify(Record.Action, Record.Channel, Record.ExtrasJson);
				bool Waits = NotificationRequests.IsWaiting(Kind, Record.State);

				if (Other.IsPushCopy)
					PushCopyWaits |= Waits;
				else
				{
					HasMessageCopy = true;
					MessageCopyWaits |= Waits;
				}
			}

			return ThingAccessRules.IsWaiting(HasMessageCopy, MessageCopyWaits, PushCopyWaits);
		}

		/// <summary>
		/// Gets when a push copy whose message copy has not come counts as lost, so the request page stops saying it is on its
		/// way: once the app has been connected for a while, and saw the push copy a while ago.
		/// </summary>
		/// <param name="PushCopy">The push copy.</param>
		/// <returns>When it counts as lost, in UTC, or null while the app is not connected.</returns>
		public static DateTime? LostAtUtc(ThingAccessRequest PushCopy)
		{
			DateTime FirstSeen = firstSeen.GetOrAdd(PushKeyOf(PushCopy), DateTime.UtcNow);
			DateTime? ConnectedSince;

			lock (connectionLock)
			{
				ConnectedSince = connectedSinceUtc;
			}

			return ThingAccessRules.LostAt(FirstSeen, ConnectedSince, lostWait);
		}

		/// <summary>
		/// Keeps an answer the server did not confirm in time, so the page lets the user send only the same answer again until
		/// the request's real state is known.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <param name="Answer">The answer sent.</param>
		public static void RememberUnconfirmed(ThingAccessRequest Request, ThingAccessAnswer Answer)
		{
			unconfirmed[PushKeyOf(Request)] = Answer;
		}

		/// <summary>
		/// Gets the answer to a request that the server did not confirm, if any.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <returns>The answer, or null.</returns>
		public static ThingAccessAnswer? UnconfirmedAnswerOf(ThingAccessRequest Request)
		{
			return unconfirmed.TryGetValue(PushKeyOf(Request), out ThingAccessAnswer? Answer) ? Answer : null;
		}

		/// <summary>
		/// Forgets an unconfirmed answer, once the server has confirmed an answer or the request no longer waits.
		/// </summary>
		/// <param name="Request">The request.</param>
		public static void ForgetUnconfirmed(ThingAccessRequest Request)
		{
			unconfirmed.TryRemove(PushKeyOf(Request), out _);
		}

		/// <summary>
		/// Removes a request without answering it: every record of it, its push copies and its message copy. The server is told
		/// nothing, as with an unanswered request.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <returns>A task that completes when the records are removed.</returns>
		public static async Task RemoveAsync(ThingAccessRequest Request)
		{
			INotificationServiceV2 Service = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
			List<string> Remove = [];

			foreach (NotificationRecord Record in await GetRecordsAsync())
			{
				ThingAccessRequest? Other = RequestOf(Record);
				if (Other is not null && Other.IsSameAs(Request))
					Remove.Add(Record.Id);
			}

			if (Remove.Count > 0)
				await Service.DeleteAsync(Remove, CancellationToken.None);
		}

		/// <summary>
		/// Marks every waiting record that an answer answers, so the requests leave Needs you everywhere: the request itself,
		/// its copies, and the requests of others the answer applies to.
		/// </summary>
		/// <param name="Answered">The request answered.</param>
		/// <param name="Scope">Who the answer applies to.</param>
		/// <returns>A task that completes when the records are marked.</returns>
		public static Task MarkAnsweredAsync(ThingAccessRequest Answered, ThingAccessScope Scope)
		{
			return MarkAnsweredAsync(Answered, Scope, null);
		}

		/// <summary>
		/// Marks every waiting record that an answer answers, as
		/// <see cref="MarkAnsweredAsync(ThingAccessRequest, ThingAccessScope)"/> does, also those of everyone who shows the
		/// token the answer names.
		/// </summary>
		/// <param name="Answered">The request answered.</param>
		/// <param name="Scope">Who the answer applies to.</param>
		/// <param name="Token">The token the answer names, for a token scope, or null.</param>
		/// <returns>A task that completes when the records are marked.</returns>
		public static async Task MarkAnsweredAsync(ThingAccessRequest Answered, ThingAccessScope Scope, string? Token)
		{
			INotificationServiceV2 Service = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
			IReadOnlyList<NotificationRecord> Records = await GetRecordsAsync();
			HashSet<string> Marked = new(StringComparer.Ordinal);

			foreach (NotificationRecord Record in Records)
			{
				if (Record.State == NotificationState.Consumed)
					continue;

				ThingAccessRequest? Other = RequestOf(Record);
				bool Answers = Other is not null
					? Answered.Answers(Other, Scope, Token)
					: Answered.Kind == ThingAccessKind.Connect && string.Equals(Record.CorrelationId, Answered.Key, StringComparison.Ordinal);

				if (Answers)
					await MarkRecordAnsweredAsync(Service, Record, Marked);
			}

			await TidyInTurnAsync();
		}

		/// <summary>
		/// Marks every waiting request the server forgot when the owner reset a thing's access or released it, with the requests
		/// the app kept the way it did before the notification records. Those who asked must ask again. See
		/// <see cref="ThingAccessRules.IsCleared"/> for which requests go. A push copy, which does not say its node, may go on a
		/// guess, so it is deleted rather than marked: marked, it would look answered, and its message copy with it.
		/// </summary>
		/// <param name="Clearing">What the owner did.</param>
		/// <param name="ThingJid">The thing's address.</param>
		/// <param name="NodeId">The node, or empty for the whole thing.</param>
		/// <param name="SourceId">The node's source, or empty.</param>
		/// <param name="Partition">The node's partition, or empty.</param>
		/// <returns>A task that completes when the requests are marked.</returns>
		public static async Task MarkAnsweredForThingAsync(ThingAccessClearing Clearing, string ThingJid, string NodeId, string SourceId, string Partition)
		{
			INotificationServiceV2 Service = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
			HashSet<string> Marked = new(StringComparer.Ordinal);
			List<string> Remove = [];

			foreach (NotificationRecord Record in await GetRecordsAsync())
			{
				ThingAccessRequest? Request = RequestOf(Record);
				if (Request is null || !Request.IsClearedBy(Clearing, ThingJid, NodeId, SourceId, Partition))
					continue;

				if (Request.IsPushCopy)
					Remove.Add(Record.Id);
				else if (Record.State != NotificationState.Consumed)
					await MarkRecordAnsweredAsync(Service, Record, Marked);
			}

			if (Remove.Count > 0)
				await Service.DeleteAsync(Remove, CancellationToken.None);

			await ServiceRef.NotificationService.DeleteResolvedEvents(
				new LegacyThingRequestResolver(Other => Other.IsClearedBy(Clearing, ThingJid, NodeId, SourceId, Partition)));

			await TidyInTurnAsync();
		}

		/// <summary>
		/// Looks after the push copies: a push from anyone but the account's provisioning service is deleted. A push copy whose
		/// message copy has come leaves Needs you at once, as consumed, and is deleted only once it is older than
		/// <see cref="pushCopyGrace"/>, since a tap on its system notification stores it again and then opens it by its ID; the
		/// tap then opens the message copy by the request's key. A request to connect that the user answered from its push
		/// copy, as this phone's answers say, marks its message copy answered.
		/// </summary>
		/// <returns>A task that completes when the push copies are looked after.</returns>
		private static async Task TidyAsync()
		{
			INotificationServiceV2 Service = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
			List<(NotificationRecord Record, ThingAccessRequest Request)> Messages = [];
			List<(NotificationRecord Record, ThingAccessRequest Request)> Pushes = [];

			foreach (NotificationRecord Record in await GetRecordsAsync())
			{
				ThingAccessRequest? Request = RequestOf(Record);

				if (Request is null)
					continue;
				else if (Request.IsPushCopy)
					Pushes.Add((Record, Request));
				else
					Messages.Add((Record, Request));
			}

			List<string> Remove = [];
			HashSet<string> Marked = new(StringComparer.Ordinal);
			DateTime Now = DateTime.UtcNow;

			foreach ((NotificationRecord Record, ThingAccessRequest Request) Push in Pushes)
			{
				if (!IsTrusted(Push.Request))
				{
					Remove.Add(Push.Record.Id);
					continue;
				}

				firstSeen.TryAdd(PushKeyOf(Push.Request), Now);

				if (!Messages.Exists(Message => Message.Request.IsSameAs(Push.Request)))
					continue;

				if (ThingAccessRules.MayDeletePushCopy(Push.Record.TimestampCreated, Now, pushCopyGrace))
					Remove.Add(Push.Record.Id);
				else if (Push.Record.State != NotificationState.Consumed)
					await Service.MarkConsumedAsync(Push.Record.Id, CancellationToken.None);
			}

			foreach ((NotificationRecord Record, ThingAccessRequest Request) Message in Messages)
			{
				if (Message.Request.Kind != ThingAccessKind.Connect || Message.Record.State == NotificationState.Consumed)
					continue;

				ThingAccessDecision? Decision = await ThingAccessDecision.FindForAsync(Message.Request);
				if (Decision is not null && string.Equals(Decision.Key, Message.Request.Key, StringComparison.Ordinal))
					await MarkRecordAnsweredAsync(Service, Message.Record, Marked);
			}

			if (Remove.Count > 0)
				await Service.DeleteAsync(Remove, CancellationToken.None);
		}

		/// <summary>
		/// Gets the key a request is known by while the app runs, the same for its push copy and its message copy: its
		/// question, key, thing and the one who asks.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <returns>The key.</returns>
		private static string PushKeyOf(ThingAccessRequest Request)
		{
			return string.Join("|", Request.Question, Request.Key, ThingAccessRequest.BareJidOf(Request.ThingJid).ToLowerInvariant(),
				ThingAccessRequest.BareJidOf(Request.RemoteJid).ToLowerInvariant());
		}

		/// <summary>
		/// Notes when the app connected, so a push copy whose message copy never comes can count as lost.
		/// </summary>
		/// <param name="Sender">The XMPP service.</param>
		/// <param name="NewState">The connection's new state.</param>
		/// <returns>A completed task.</returns>
		private static Task XmppService_ConnectionStateChanged(object? Sender, XmppState NewState)
		{
			lock (connectionLock)
			{
				if (NewState == XmppState.Connected)
					connectedSinceUtc ??= DateTime.UtcNow;
				else
					connectedSinceUtc = null;
			}

			return Task.CompletedTask;
		}

		/// <summary>
		/// Marks a record answered: by its kind and its sender as well as its correlation ID, so an answer can never mark
		/// someone else's request, or, for a record without a correlation ID such as a push copy, on its own.
		/// </summary>
		/// <param name="Service">The notification service.</param>
		/// <param name="Record">The record.</param>
		/// <param name="Marked">The correlation IDs already marked, which are not marked again.</param>
		/// <returns>A task that completes when the record is marked.</returns>
		private static async Task MarkRecordAnsweredAsync(INotificationServiceV2 Service, NotificationRecord Record, HashSet<string> Marked)
		{
			string? Sender = NotificationRequests.Describe(Record.Action, Record.Channel, Record.EntityId, Record.CorrelationId,
				Record.ExtrasJson)?.RequestorAddress;

			if (!string.IsNullOrEmpty(Record.CorrelationId) && Sender is not null)
			{
				if (Marked.Add(Record.CorrelationId))
					await Service.MarkAnsweredAsync(NotificationRequestKind.ThingAccess, Sender, Record.CorrelationId, CancellationToken.None);
			}
			else
				await Service.MarkConsumedAsync(Record.Id, CancellationToken.None);
		}

		/// <summary>
		/// Gets if a push copy comes from the account's own provisioning service, as the push rules now say.
		/// </summary>
		/// <param name="Request">The push copy.</param>
		/// <returns>If it can be trusted.</returns>
		private static bool IsTrusted(ThingAccessRequest Request)
		{
			return ThingAccessRules.IsFromOwnService(Request.Sender, ServiceRef.TagProfile.ProvisioningJid);
		}

		/// <summary>
		/// Keeps a pushed access request from anyone but the account's provisioning service from being stored, shown or opened.
		/// </summary>
		/// <param name="Intent">A notification that comes.</param>
		/// <returns>What to ignore of it.</returns>
		private static NotificationFilterDecision IgnoreUntrustedPush(NotificationIntent Intent)
		{
			if (!string.Equals(Intent.Channel, Constants.PushChannels.Provisioning, StringComparison.OrdinalIgnoreCase))
				return NotificationFilterDecision.None;

			ThingAccessRequest? Request = RequestOf(Intent.EntityId, Intent.Extras);
			if (Request is null || !Request.IsPushCopy || IsTrusted(Request))
				return NotificationFilterDecision.None;

			return new NotificationFilterDecision(true, true, true);
		}

		/// <summary>
		/// Tidies the push copies when a record on the channel of the access requests comes, changes or goes, since a message
		/// copy may have come for a push copy.
		/// </summary>
		/// <param name="Sender">The notification service.</param>
		/// <param name="Args">The record.</param>
		/// <returns>A completed task; tidying goes on in the background.</returns>
		private static Task Service_OnNotificationAdded(object? Sender, NotificationRecordEventArgs Args)
		{
			if (string.Equals(Args.Record.Channel, Constants.PushChannels.Provisioning, StringComparison.OrdinalIgnoreCase))
				_ = TidyInTurnAsync();

			return Task.CompletedTask;
		}

		/// <summary>
		/// Tidies the push copies, one tidy at a time, and logs what goes wrong.
		/// </summary>
		/// <remarks>
		/// A call returns at once when another call already waits for its turn, since that one has not read the records yet and
		/// will see every change made so far.
		/// </remarks>
		/// <returns>A task that completes when the push copies are tidied, or at once when a tidy already waits.</returns>
		private static async Task TidyInTurnAsync()
		{
			if (Interlocked.Exchange(ref tidyPending, 1) == 1)
				return;

			await tidyLock.WaitAsync();
			try
			{
				Interlocked.Exchange(ref tidyPending, 0);
				await TidyAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				tidyLock.Release();
			}
		}

		/// <summary>
		/// Gets the name of the one who asks: the name the user knows them by, or their address.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <returns>The name.</returns>
		public static async Task<string> RemoteNameAsync(ThingAccessRequest Request)
		{
			try
			{
				return await ContactInfo.GetFriendlyName(new CaseInsensitiveString(ThingAccessRequest.BareJidOf(Request.RemoteJid)));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return ThingAccessRequest.BareJidOf(Request.RemoteJid);
			}
		}

		/// <summary>
		/// Gets the name of the thing asked about: its name in the app, or else its address.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <returns>The name.</returns>
		public static async Task<string> ThingNameAsync(ThingAccessRequest Request)
		{
			try
			{
				return await ContactInfo.GetFriendlyName(new CaseInsensitiveString(Request.ThingJid), Request.SourceId, Request.Partition,
					Request.NodeId);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return Request.ThingJid;
			}
		}

		/// <summary>
		/// Finds when a request was made: when its newest record came.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <returns>The time, in UTC, or null if no record of it is found.</returns>
		public static async Task<DateTime?> FindAskedAtAsync(ThingAccessRequest Request)
		{
			try
			{
				foreach (NotificationRecord Record in await GetRecordsAsync())
				{
					ThingAccessRequest? Other = RequestOf(Record);
					if (Other is not null && Request.IsSameAs(Other))
						return Record.TimestampCreated;
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			return null;
		}

		/// <summary>
		/// Says when a request came, as Home and the notification list do: the time today, "Yesterday", the weekday in the
		/// last week, or else the date.
		/// </summary>
		/// <param name="Utc">When it came, in UTC.</param>
		/// <returns>The text, or empty if it is not known.</returns>
		public static string TimeTextOf(DateTime Utc)
		{
			if (Utc == DateTime.MinValue)
				return string.Empty;

			CultureInfo Culture = LocalizationManager.Current.CurrentCulture;
			DateTime Local = DateTime.SpecifyKind(Utc, DateTimeKind.Utc).ToLocalTime();

			return ThingAccessRules.AskedDayOf(Local, DateTime.Today) switch
			{
				ThingAskedDay.Today => Local.ToString("t", Culture),
				ThingAskedDay.Yesterday => ServiceRef.Localizer[nameof(AppResources.Yesterday)].Value,
				ThingAskedDay.ThisWeek => Local.ToString("dddd", Culture),
				_ => Local.ToString("d", Culture)
			};
		}

		/// <summary>
		/// Reads the request an opened notification holds.
		/// </summary>
		/// <param name="EntityId">The notification's entity.</param>
		/// <param name="Extras">The notification's extras.</param>
		/// <returns>The request, or null if the notification holds none that can be answered.</returns>
		private static ThingAccessRequest? RequestOf(string? EntityId, IReadOnlyDictionary<string, string> Extras)
		{
			Dictionary<string, string> IgnoringCase = new(StringComparer.OrdinalIgnoreCase);

			foreach (KeyValuePair<string, string> Extra in Extras)
				IgnoringCase[Extra.Key] = Extra.Value;

			return ThingAccessRequest.FromExtras(EntityId, IgnoringCase);
		}

		/// <summary>
		/// Gets the stored notifications on the channel of the access requests, newest first.
		/// </summary>
		/// <returns>The records.</returns>
		private static Task<IReadOnlyList<NotificationRecord>> GetRecordsAsync()
		{
			INotificationServiceV2 Service = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();

			return Service.GetAsync(new NotificationQuery()
			{
				Channels = [Constants.PushChannels.Provisioning]
			}, CancellationToken.None);
		}
	}
}
