using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Push;
using Waher.Events;
using Waher.Networking.XMPP;
using Waher.Persistence;
using Waher.Persistence.Filters;

namespace NeuroAccessMaui.Services.Notification
{
	/// <summary>
	/// Redesigned notification service with Waher persistence.
	/// </summary>
	public sealed class NotificationServiceV2 : LoadableService, INotificationServiceV2
	{
		private const int DefaultSchemaVersion = 1;
		private const int MaxPerChannel = 100;
		private const int MaxTotal = 1000;

		/// <summary>
		/// The longest the service waits, while the app runs, to mark a request that expires. Requests that expire later are
		/// marked by <see cref="GetAsync"/> when it next reads them.
		/// </summary>
		private static readonly TimeSpan maxExpiryWait = TimeSpan.FromHours(1);
		private readonly INotificationIntentRouter intentRouter;
		private readonly INotificationFilterRegistry filterRegistry;
		private readonly INotificationRenderer renderer;
		private readonly List<Expectation> expectations = [];
		private readonly Dictionary<string, int> channelCounts = new(StringComparer.OrdinalIgnoreCase);
		private readonly Queue<NotificationIntent> pendingRoutes = new();

		/// <summary>
		/// 1 while the message that an opened request is no longer available waits for the first page, else 0. Set when a tap
		/// that starts the app opens a request that has expired; shown by <see cref="ProcessPendingAsync"/>.
		/// </summary>
		private int noLongerAvailablePending;

		/// <summary>
		/// Initializes a new instance of the <see cref="NotificationServiceV2"/> class.
		/// </summary>
		/// <param name="IntentRouter">Router used to navigate notification intents.</param>
		/// <param name="FilterRegistry">Registry for runtime ignore filters.</param>
		/// <param name="Renderer">Platform notification renderer.</param>
		public NotificationServiceV2(INotificationIntentRouter IntentRouter, INotificationFilterRegistry FilterRegistry, INotificationRenderer Renderer)
		{
			this.intentRouter = IntentRouter;
			this.filterRegistry = FilterRegistry;
			this.renderer = Renderer;
		}

		/// <summary>
		/// Event raised when a notification is added or updated.
		/// </summary>
		public event EventHandlerAsync<NotificationRecordEventArgs>? OnNotificationAdded;

		/// <summary>
		/// Current counts per channel.
		/// </summary>
		public IReadOnlyDictionary<string, int> ChannelCounts
		{
			get
			{
				lock (this.channelCounts)
				{
					return new Dictionary<string, int>(this.channelCounts);
				}
			}
		}

		/// <summary>
		/// Adds a runtime ignore filter. Dispose the handle to remove it.
		/// </summary>
		/// <param name="Predicate">Predicate to decide if an intent should be ignored.</param>
		public IDisposable AddIgnoreFilter(Func<NotificationIntent, NotificationFilterDecision> Predicate)
		{
			return this.filterRegistry.AddFilter(Predicate);
		}

		/// <inheritdoc/>
		public string ComputeId(NotificationIntent Intent, NotificationSource Source)
		{
			return this.ResolveId(Intent, Intent.Channel ?? string.Empty, Source);
		}

		/// <summary>
		/// Loads the service.
		/// </summary>
		/// <param name="IsResuming">If the app is resuming.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		public override async Task Load(bool IsResuming, CancellationToken CancellationToken)
		{
			await base.Load(IsResuming, CancellationToken);
			await this.RebuildChannelCountsAsync(CancellationToken);
		}

		/// <summary>
		/// Adds or updates a notification based on the provided intent.
		/// </summary>
		/// <param name="Intent">Notification intent.</param>
		/// <param name="Source">Origin of the notification.</param>
		/// <param name="RawPayload">Raw payload if available.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		/// <remarks>
		/// Waits for local storage before persisting. Push messages and notification taps can arrive while the process is
		/// still starting, and were lost when storage was not yet initialized.
		/// </remarks>
		public async Task AddAsync(NotificationIntent Intent, NotificationSource Source, string? RawPayload, CancellationToken CancellationToken)
		{
			await App.WaitForCoreAsync(CancellationToken);

			NotificationFilterDecision filterDecision = this.filterRegistry.ShouldIgnore(Intent, false, CancellationToken);
			bool shouldPersist = Intent.Presentation is NotificationPresentation.RenderAndStore or NotificationPresentation.StoreOnly;
			bool shouldRender = Intent.Presentation is NotificationPresentation.RenderAndStore or NotificationPresentation.RenderOnly;
			if (filterDecision.IgnoreStore)
				shouldPersist = false;
			if (filterDecision.IgnoreRender)
				shouldRender = false;
			NotificationRecord Record = this.CreateRecord(Intent, Source, RawPayload);

			if (!shouldPersist)
			{
				this.TrySatisfyExpectations(Record);
				if (shouldRender)
				{
					await this.renderer.RenderAsync(Intent, CancellationToken);
				}
				ServiceRef.LogService.LogInformational(
					"Notification ignored",
					this.BuildLogProperties(Intent, Source, Record.Id)
						.Append(new KeyValuePair<string, object?>("Reason", "IgnoreStoreOrPresentation"))
						.ToArray());
				return;
			}

			NotificationRecord? ExistingRecord = await this.FindMergeTargetAsync(Record);
			if (ExistingRecord is not null && this.AreMergeCompatible(ExistingRecord, Record) && IsAnsweredPetition(ExistingRecord))
			{
				// A later copy of a petition the user has answered, such as its push, must not bring it back.
				ServiceRef.LogService.LogInformational(
					"Notification already answered",
					this.BuildLogProperties(Intent, Source, ExistingRecord.Id).ToArray());
				return;
			}
			else if (ExistingRecord is not null && this.AreMergeCompatible(ExistingRecord, Record) && IsHiddenRequest(ExistingRecord, Record))
			{
				// A later copy of a request the user removed from the list while it still waits, such as its push, or a contact
				// request the server sends again on connecting, must not bring it back. Any other copy is merged below, which
				// lists it again.
				ServiceRef.LogService.LogInformational(
					"Notification already removed",
					this.BuildLogProperties(Intent, Source, ExistingRecord.Id).ToArray());
				return;
			}
			else if (ExistingRecord is not null && this.AreMergeCompatible(ExistingRecord, Record))
			{
				ExistingRecord.TimestampCreated = DateTime.UtcNow;
				ExistingRecord.Title = Record.Title;
				ExistingRecord.Body = Record.Body;
				ExistingRecord.Action = Record.Action;
				ExistingRecord.EntityId = Record.EntityId;
				ExistingRecord.CorrelationId = Record.CorrelationId;
				ExistingRecord.ExtrasJson = Record.ExtrasJson;
				ExistingRecord.RawPayload = Record.RawPayload ?? ExistingRecord.RawPayload;
				ExistingRecord.SchemaVersion = Record.SchemaVersion;
				ExistingRecord.Source = Record.Source;
				ExistingRecord.State = NotificationState.New;
				ExistingRecord.ReadAt = null;
				ExistingRecord.ConsumedAt = null;
				ExistingRecord.DismissedAt = null;
				ExistingRecord.Presentation = Record.Presentation;
				ExistingRecord.DeliveredAt = DateTime.UtcNow;
				ExistingRecord.OccurrenceCount = ExistingRecord.OccurrenceCount > 0 ? ExistingRecord.OccurrenceCount + 1 : 1;

				await Database.Update(ExistingRecord);
				ServiceRef.LogService.LogInformational(
					"Notification merged",
					this.BuildLogProperties(Intent, Source, ExistingRecord.Id)
						.Append(new KeyValuePair<string, object?>("OccurrenceCount", ExistingRecord.OccurrenceCount))
						.ToArray());
				await this.RaiseAdded(ExistingRecord);
				this.ExpireWhenDue(ExistingRecord);
				if (shouldRender)
				{
					await this.renderer.RenderAsync(Intent, CancellationToken);
				}
				return;
			}
			else if (ExistingRecord is not null)
			{
				Record.Id = this.ResolveIdWithSalt(Intent, Source);
			}

			Record.State = NotificationState.Delivered;
			Record.DeliveredAt = DateTime.UtcNow;

			await Database.Insert(Record);
			this.IncrementChannelCount(Record.Channel);
			ServiceRef.LogService.LogInformational(
				"Notification stored",
				this.BuildLogProperties(Intent, Source, Record.Id)
					.Append(new KeyValuePair<string, object?>("OccurrenceCount", Record.OccurrenceCount))
					.ToArray());
			await this.RaiseAdded(Record);
			this.ExpireWhenDue(Record);
			await this.PruneAsync(CancellationToken);
			if (shouldRender)
			{
				await this.renderer.RenderAsync(Intent, CancellationToken);
			}
		}

		/// <summary>
		/// Marks a notification as read without consuming it.
		/// </summary>
		/// <param name="Id">Notification identifier.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		public async Task MarkReadAsync(string Id, CancellationToken CancellationToken)
		{
			NotificationRecord? record = await this.LoadByIdAsync(Id);
			if (record is null)
				return;

			await this.MarkReadCoreAsync(record);
		}

		/// <summary>
		/// Marks a record read, unless it is already read or consumed.
		/// </summary>
		/// <param name="Record">The record.</param>
		private async Task MarkReadCoreAsync(NotificationRecord Record)
		{
			if (Record.State == NotificationState.Consumed || Record.State == NotificationState.Read)
				return;

			Record.State = NotificationState.Read;
			Record.ReadAt = DateTime.UtcNow;
			await Database.Update(Record);
			await this.RaiseAdded(Record);
		}

		/// <inheritdoc/>
		/// <remarks>
		/// Waits for local storage, like <see cref="AddAsync"/>, so a tap that starts the app is not dropped.
		/// </remarks>
		public async Task OpenAsync(string Id, CancellationToken CancellationToken)
		{
			await App.WaitForCoreAsync(CancellationToken);

			NotificationRecord? Record = await this.LoadByIdAsync(Id);
			if (Record is null)
				return;

			await this.MarkOpenedAsync(Record);
			await this.RouteOpenedAsync(Record, CancellationToken);
		}

		/// <inheritdoc/>
		public Task ConsumeAsync(string Id, CancellationToken CancellationToken)
		{
			return this.OpenAsync(Id, CancellationToken);
		}

		/// <inheritdoc/>
		public async Task<bool> OpenEventAsync(string? Channel, NotificationAction Action, string? CorrelationId, string? EntityId,
			CancellationToken CancellationToken)
		{
			if (string.IsNullOrEmpty(Channel) || string.IsNullOrEmpty(CorrelationId))
				return false;

			await App.WaitForCoreAsync(CancellationToken);

			IReadOnlyList<NotificationRecord> Records = await this.GetAsync(new NotificationQuery()
			{
				Channels = [Channel]
			}, CancellationToken);

			string ActionName = Action.ToString();
			NotificationRecord? Newest = null;

			// The records come newest first.
			foreach (NotificationRecord Record in Records)
			{
				if (!string.Equals(Record.Action, ActionName, StringComparison.Ordinal) ||
					!string.Equals(Record.CorrelationId, CorrelationId, StringComparison.OrdinalIgnoreCase) ||
					!IsAbout(Record, EntityId))
				{
					continue;
				}

				Newest ??= Record;
				await this.MarkOpenedAsync(Record);
			}

			if (Newest is null)
				return false;

			await this.RouteOpenedAsync(Newest, CancellationToken);
			return true;
		}

		/// <inheritdoc/>
		public async Task MarkAnsweredAsync(NotificationRequestKind Kind, string? Sender, string CorrelationId, CancellationToken CancellationToken)
		{
			if (Kind == NotificationRequestKind.None || string.IsNullOrEmpty(CorrelationId))
				return;

			await App.WaitForCoreAsync(CancellationToken);

			IEnumerable<NotificationRecord> Records = await Database.Find<NotificationRecord>(
				new FilterFieldEqualTo(nameof(NotificationRecord.CorrelationId), CorrelationId));

			foreach (NotificationRecord Record in Records)
			{
				if (Record.State != NotificationState.Consumed &&
					NotificationRequests.IsAnswerFor(Kind, Sender, CorrelationId, Record.Action, Record.Channel, Record.EntityId,
						Record.CorrelationId, Record.ExtrasJson))
				{
					await this.SetConsumedAsync(Record);
				}
			}
		}

		/// <summary>
		/// Updates a record's state for being opened: a request that stays until it is answered is marked read, anything
		/// else consumed.
		/// </summary>
		/// <param name="Record">The record.</param>
		private async Task MarkOpenedAsync(NotificationRecord Record)
		{
			NotificationRequestKind Kind = NotificationRequests.Classify(Record.Action, Record.Channel, Record.ExtrasJson);

			if (NotificationRequests.OpeningConsumes(Kind))
			{
				if (Record.State != NotificationState.Consumed)
					await this.SetConsumedAsync(Record);
			}
			else
				await this.MarkReadCoreAsync(Record);
		}

		/// <summary>
		/// Routes an opened record to its page. A route that finds the request no longer waiting marks it answered; a route
		/// that comes before the first page is queued.
		/// </summary>
		/// <param name="Record">The record.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		private async Task RouteOpenedAsync(NotificationRecord Record, CancellationToken CancellationToken)
		{
			// A request that can no longer be answered, such as a website's sign-in the server has forgotten, opens no page.
			if (NotificationRequests.HasExpired(Record.Action, Record.Channel, Record.CorrelationId, Record.ExtrasJson,
				Record.TimestampCreated, DateTime.UtcNow))
			{
				if (Record.State != NotificationState.Consumed)
					await this.SetConsumedAsync(Record);

				// A tap that starts the app comes before any page. The message is then shown once the first page is.
				if (!await this.intentRouter.ShowNoLongerAvailableAsync(CancellationToken))
				{
					Interlocked.Exchange(ref this.noLongerAvailablePending, 1);

					// The first page may have appeared, and processed what waits, between the check and now.
					if (ServiceRef.NavigationService.CurrentPage is not null)
						await this.ProcessPendingAsync(CancellationToken);
				}

				return;
			}

			NotificationIntent Intent = this.ToIntent(Record);
			NotificationRouteResult result = await this.intentRouter.RouteAsync(Intent, true, CancellationToken);

			if (result == NotificationRouteResult.NoLongerWaiting)
			{
				NotificationRequest? Request = NotificationRequests.Describe(Record.Action, Record.Channel, Record.EntityId,
					Record.CorrelationId, Record.ExtrasJson);

				if (Request?.RequestorAddress is not null && !string.IsNullOrEmpty(Record.CorrelationId))
					await this.MarkAnsweredAsync(Request.Kind, Request.RequestorAddress, Record.CorrelationId, CancellationToken);

				if (Record.State != NotificationState.Consumed)
					await this.SetConsumedAsync(Record);
			}
			else if (result == NotificationRouteResult.Deferred)
			{
				lock (this.pendingRoutes)
				{
					this.pendingRoutes.Enqueue(Intent);
				}

				// The first page may have appeared, and processed the queue, between routing and queueing.
				if (ServiceRef.NavigationService.CurrentPage is not null)
					await this.ProcessPendingAsync(CancellationToken);
			}
		}

		/// <summary>
		/// Gets if a record is about an entity: its own entity, or the sender a stored push names, has the same bare address.
		/// Without an entity to compare with, every record is.
		/// </summary>
		/// <param name="Record">The record.</param>
		/// <param name="EntityId">The entity, or null.</param>
		/// <returns>If the record is about the entity.</returns>
		private static bool IsAbout(NotificationRecord Record, string? EntityId)
		{
			if (string.IsNullOrWhiteSpace(EntityId))
				return true;

			string? RecordEntity = string.IsNullOrWhiteSpace(Record.EntityId)
				? NotificationRequests.ParseExtras(Record.ExtrasJson).GetValueOrDefault(NotificationRequests.FromKey)
				: Record.EntityId;

			return RecordEntity is not null &&
				string.Equals(XmppClient.GetBareJID(RecordEntity.Trim()), XmppClient.GetBareJID(EntityId.Trim()), StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets if a record may be pruned: anything but a request that still waits for the user's answer, unless the user
		/// removed it from the list and it can't be answered anywhere else. See <see cref="NotificationRequests.IsPrunable"/>.
		/// </summary>
		/// <param name="Record">The record.</param>
		/// <returns>If it may be pruned.</returns>
		private static bool IsPrunable(NotificationRecord Record)
		{
			NotificationRequestKind Kind = NotificationRequests.Classify(Record.Action, Record.Channel, Record.ExtrasJson);
			return NotificationRequests.IsPrunable(Kind, Record.State, Record.DismissedAt is not null);
		}

		/// <summary>
		/// Gets if a record is a request the user removed from the list that a new copy does not bring back: it still waits,
		/// and the copy comes from the same one who asked. See <see cref="NotificationRequests.StaysHiddenWhenRepeated"/>.
		/// </summary>
		/// <param name="Hidden">The stored record.</param>
		/// <param name="Incoming">The new copy.</param>
		/// <returns>If the copy is dropped.</returns>
		private static bool IsHiddenRequest(NotificationRecord Hidden, NotificationRecord Incoming)
		{
			if (Hidden.DismissedAt is null)
				return false;

			NotificationRequest? HiddenRequest = NotificationRequests.Describe(Hidden.Action, Hidden.Channel, Hidden.EntityId,
				Hidden.CorrelationId, Hidden.ExtrasJson);
			NotificationRequest? IncomingRequest = NotificationRequests.Describe(Incoming.Action, Incoming.Channel, Incoming.EntityId,
				Incoming.CorrelationId, Incoming.ExtrasJson);

			return NotificationRequests.StaysHiddenWhenRepeated(HiddenRequest, Hidden.State, IncomingRequest);
		}

		/// <summary>
		/// Gets if a record is a petition the user has answered.
		/// </summary>
		/// <param name="Record">The record.</param>
		/// <returns>If it is an answered petition.</returns>
		private static bool IsAnsweredPetition(NotificationRecord Record)
		{
			return Record.State == NotificationState.Consumed &&
				NotificationRequests.StaysAnsweredWhenRepeated(NotificationRequests.Classify(Record.Action, Record.Channel, Record.ExtrasJson));
		}

		/// <summary>
		/// Marks a notification as consumed without routing it.
		/// </summary>
		/// <param name="Id">Notification identifier.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		public async Task MarkConsumedAsync(string Id, CancellationToken CancellationToken)
		{
			_ = CancellationToken;
			await this.MarkConsumedCoreAsync(Id);
		}

		private async Task<NotificationRecord?> MarkConsumedCoreAsync(string Id)
		{
			NotificationRecord? Record = await this.LoadByIdAsync(Id);
			if (Record is null)
				return null;

			await this.SetConsumedAsync(Record);
			return Record;
		}

		/// <summary>
		/// Marks a record consumed: opened, or answered when it is a request.
		/// </summary>
		/// <param name="Record">The record.</param>
		private async Task SetConsumedAsync(NotificationRecord Record)
		{
			Record.State = NotificationState.Consumed;
			Record.ConsumedAt = DateTime.UtcNow;
			Record.OccurrenceCount = 1;
			await Database.Update(Record);
			await this.RaiseAdded(Record);
		}

		/// <summary>
		/// Retrieves notifications that match the query.
		/// </summary>
		/// <param name="Query">Query filter.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		/// <returns>Matching notifications.</returns>
		public async Task<IReadOnlyList<NotificationRecord>> GetAsync(NotificationQuery Query, CancellationToken CancellationToken)
		{
			Filter filter = new(Query.Channels, Query.States);
			int Skip = Query.Skip ?? 0;
			int Limit = Query.Limit ?? int.MaxValue;
			int Matched = 0;
			List<NotificationRecord> Results = new();

			IEnumerable<NotificationRecord> FromDb = await Database.Find<NotificationRecord>(nameof(NotificationRecord.TimestampCreated));
			List<NotificationRecord> All = [.. FromDb];

			// Every reader, such as Home's Needs you, sees a request that has expired as no longer waiting.
			await ExpireDueAsync(All);

			IEnumerable<NotificationRecord> Ordered = All.OrderByDescending(Record => Record.TimestampCreated);

			foreach (NotificationRecord Record in Ordered)
			{
				if (!filter.Matches(Record))
					continue;

				if (Matched < Skip)
				{
					Matched++;
					continue;
				}

				Results.Add(Record);
				Matched++;

				if (Results.Count >= Limit)
					break;
			}

			return Results;
		}

		/// <summary>
		/// Applies retention pruning to stored notifications.
		/// </summary>
		/// <param name="CancellationToken">Cancellation token.</param>
		public async Task PruneAsync(CancellationToken CancellationToken)
		{
			List<NotificationRecord> All = new();
			Dictionary<string, List<NotificationRecord>> PerChannel = new(StringComparer.OrdinalIgnoreCase);

			IEnumerable<NotificationRecord> Records = await Database.Find<NotificationRecord>(nameof(NotificationRecord.TimestampCreated));
			foreach (NotificationRecord Record in Records)
			{
				All.Add(Record);
				if (!PerChannel.TryGetValue(Record.Channel, out List<NotificationRecord>? List))
				{
					List = new List<NotificationRecord>();
					PerChannel[Record.Channel] = List;
				}
				List.Add(Record);
			}

			List<NotificationRecord> ToDelete = new();

			// A request that still waits for the user's answer is never pruned, so others can't push it out of Needs you by
			// sending many requests. The oldest of the rest go first.
			foreach (KeyValuePair<string, List<NotificationRecord>> Pair in PerChannel)
			{
				List<NotificationRecord> Ordered = Pair.Value.Where(IsPrunable).OrderBy(R => R.TimestampCreated).ToList();
				int Excess = Pair.Value.Count - MaxPerChannel;
				if (Excess > 0)
					ToDelete.AddRange(Ordered.Take(Excess));
			}

			if (All.Count - ToDelete.Count > MaxTotal)
			{
				HashSet<NotificationRecord> Deleting = [.. ToDelete];
				List<NotificationRecord> Ordered = All.Where(R => IsPrunable(R) && !Deleting.Contains(R)).OrderBy(R => R.TimestampCreated).ToList();
				int Need = (All.Count - MaxTotal) - ToDelete.Count;
				if (Need > 0)
					ToDelete.AddRange(Ordered.Take(Need));
			}

			foreach (NotificationRecord Record in ToDelete)
			{
				await Database.Delete(Record);
				this.DecrementChannelCount(Record.Channel);
			}
		}

		/// <summary>
		/// Deletes notifications by identifier.
		/// </summary>
		/// <param name="Ids">Identifiers to delete.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		public async Task DeleteAsync(IEnumerable<string> Ids, CancellationToken CancellationToken)
		{
			if (Ids is null)
				return;

			foreach (string Id in Ids)
			{
				NotificationRecord? Record = await this.LoadByIdAsync(Id);
				if (Record is null)
					continue;

				await Database.Delete(Record);
				this.DecrementChannelCount(Record.Channel);
				await this.RaiseAdded(Record);
			}
		}

		/// <inheritdoc/>
		public async Task DismissAsync(IEnumerable<string> Ids, CancellationToken CancellationToken)
		{
			await App.WaitForCoreAsync(CancellationToken);

			foreach (string Id in Ids)
			{
				NotificationRecord? Record = await this.LoadByIdAsync(Id);
				if (Record is null)
					continue;

				NotificationRequestKind Kind = NotificationRequests.Classify(Record.Action, Record.Channel, Record.ExtrasJson);

				if (NotificationRequests.DismissalOf(Kind) == NotificationDismissal.Delete)
				{
					await Database.Delete(Record);
					this.DecrementChannelCount(Record.Channel);
				}
				else
				{
					// Hidden, the request is no longer news either, so it leaves the count of unread notifications.
					DateTime Now = DateTime.UtcNow;
					Record.DismissedAt = Now;

					if (NotificationRequests.IsUnread(Record.State))
					{
						Record.State = NotificationState.Read;
						Record.ReadAt = Now;
					}

					await Database.Update(Record);
				}

				ServiceRef.LogService.LogInformational("Notification removed by the user",
					new KeyValuePair<string, object?>("NotificationId", Record.Id),
					new KeyValuePair<string, object?>("Channel", Record.Channel),
					new KeyValuePair<string, object?>("Action", Record.Action),
					new KeyValuePair<string, object?>("Kind", Kind.ToString()));

				await this.RaiseAdded(Record);
			}
		}

		/// <summary>
		/// Marks the requests among stored records that have expired as answered, so no reader lists them as waiting. The
		/// records are changed in place; no event is raised, since the caller is reading them.
		/// </summary>
		/// <param name="Records">The records.</param>
		private static async Task ExpireDueAsync(IEnumerable<NotificationRecord> Records)
		{
			DateTime Now = DateTime.UtcNow;

			foreach (NotificationRecord Record in Records)
			{
				if (Record.State == NotificationState.Consumed ||
					!NotificationRequests.HasExpired(Record.Action, Record.Channel, Record.CorrelationId, Record.ExtrasJson,
						Record.TimestampCreated, Now))
				{
					continue;
				}

				Record.State = NotificationState.Consumed;
				Record.ConsumedAt = Now;
				Record.OccurrenceCount = 1;
				await Database.Update(Record);

				ServiceRef.LogService.LogInformational("Notification expired",
					new KeyValuePair<string, object?>("NotificationId", Record.Id),
					new KeyValuePair<string, object?>("Channel", Record.Channel),
					new KeyValuePair<string, object?>("CorrelationId", Record.CorrelationId ?? string.Empty));
			}
		}

		/// <summary>
		/// Marks a request answered once it expires, while the app runs, so the lists that show it update then. Requests that
		/// expire while the app is closed are marked by <see cref="GetAsync"/>.
		/// </summary>
		/// <param name="Record">The record just stored.</param>
		private void ExpireWhenDue(NotificationRecord Record)
		{
			DateTime? Expires = NotificationRequests.ExpiresAt(Record.Action, Record.Channel, Record.CorrelationId, Record.ExtrasJson,
				Record.TimestampCreated);

			if (Expires.HasValue)
				_ = this.ExpireAtAsync(Record.Id, Expires.Value);
		}

		/// <summary>
		/// Waits until a request expires, and marks it answered unless it was answered or came again meanwhile.
		/// </summary>
		/// <param name="Id">The record's identifier.</param>
		/// <param name="ExpiresUtc">When it expires, in UTC.</param>
		private async Task ExpireAtAsync(string Id, DateTime ExpiresUtc)
		{
			try
			{
				TimeSpan Wait = ExpiresUtc - DateTime.UtcNow;

				// A time far ahead, such as from a clock that was wrong, is left to GetAsync.
				if (Wait > maxExpiryWait)
					return;

				if (Wait > TimeSpan.Zero)
					await Task.Delay(Wait);

				NotificationRecord? Record = await this.LoadByIdAsync(Id);
				if (Record is null || Record.State == NotificationState.Consumed)
					return;

				// A copy that came meanwhile moved the time it came, and waits for its own expiry.
				if (!NotificationRequests.HasExpired(Record.Action, Record.Channel, Record.CorrelationId, Record.ExtrasJson,
					Record.TimestampCreated, DateTime.UtcNow))
				{
					return;
				}

				await this.SetConsumedAsync(Record);
				ServiceRef.LogService.LogInformational("Notification expired",
					new KeyValuePair<string, object?>("NotificationId", Record.Id),
					new KeyValuePair<string, object?>("Channel", Record.Channel),
					new KeyValuePair<string, object?>("CorrelationId", Record.CorrelationId ?? string.Empty));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <inheritdoc/>
		public async Task ProcessPendingAsync(CancellationToken CancellationToken)
		{
			// An expired request opened before any page was shown says so now. If there is still no page, it waits again.
			if (Interlocked.Exchange(ref this.noLongerAvailablePending, 0) == 1 &&
				!await this.intentRouter.ShowNoLongerAvailableAsync(CancellationToken))
			{
				Interlocked.Exchange(ref this.noLongerAvailablePending, 1);
			}

			while (true)
			{
				NotificationIntent? intent = null;
				lock (this.pendingRoutes)
				{
					if (this.pendingRoutes.Count > 0)
						intent = this.pendingRoutes.Dequeue();
				}

				if (intent is null)
					break;

				await this.intentRouter.RouteAsync(intent, true, CancellationToken);
			}
		}

		private NotificationRecord CreateRecord(NotificationIntent Intent, NotificationSource Source, string? RawPayload)
		{
			string Channel = Intent.Channel ?? string.Empty;
			string ActionString = Intent.Action.ToString();
			string ExtrasJson = JsonSerializer.Serialize(Intent.Extras);

			string Id = this.ResolveId(Intent, Channel, Source);

			return new NotificationRecord
			{
				Id = Id,
				Channel = Channel,
				Title = Intent.Title,
				Body = Intent.Body,
				Action = ActionString,
				EntityId = Intent.EntityId,
				CorrelationId = Intent.CorrelationId,
				ExtrasJson = ExtrasJson,
				RawPayload = RawPayload,
				SchemaVersion = Intent.Version > 0 ? Intent.Version : DefaultSchemaVersion,
				TimestampCreated = DateTime.UtcNow,
				State = NotificationState.New,
				Source = Source,
				Presentation = Intent.Presentation
			};
		}

		private string ResolveId(NotificationIntent Intent, string Channel, NotificationSource Source)
		{
			StringBuilder builder = new();
			string correlation = Intent.CorrelationId ?? string.Empty;

			builder.Append(Channel);
			builder.Append('|');
			builder.Append(Intent.Action.ToString());
			builder.Append('|');
			builder.Append(Intent.EntityId ?? string.Empty);
			builder.Append('|');
			builder.Append(correlation);
			builder.Append('|');
			builder.Append(Intent.Title ?? string.Empty);
			builder.Append('|');
			builder.Append(Intent.Body ?? string.Empty);
			builder.Append('|');
			builder.Append(this.SerializeExtras(Intent.Extras));
			builder.Append('|');
			builder.Append(Source.ToString());

			byte[] Input = Encoding.UTF8.GetBytes(builder.ToString());
			byte[] Hash = SHA256.HashData(Input);
			return Convert.ToHexString(Hash);
		}

		private async Task<NotificationRecord?> LoadByIdAsync(string? Id)
		{
			if (Id is null)
				return null;

			try
			{
				return await Database.FindFirstDeleteRest<NotificationRecord>(new FilterFieldEqualTo(nameof(NotificationRecord.Id), Id));
			}
			catch (KeyNotFoundException)
			{
				return null;
			}
		}

		/// <summary>
		/// Finds the stored notification a new one merges with: one with the same correlation ID, action and entity. When only
		/// others share its correlation ID, one of them is returned, so the new one gets an ID of its own. Nothing is deleted,
		/// because whoever sends a petition chooses its ID, and could choose the ID of someone else's request.
		/// </summary>
		/// <param name="Incoming">The new notification.</param>
		/// <returns>The stored notification to merge with or tell apart from, or null if none shares the correlation ID.</returns>
		private async Task<NotificationRecord?> FindMergeTargetAsync(NotificationRecord Incoming)
		{
			if (string.IsNullOrEmpty(Incoming.CorrelationId))
				return null;

			IEnumerable<NotificationRecord> Records = await Database.Find<NotificationRecord>(
				new FilterFieldEqualTo(nameof(NotificationRecord.CorrelationId), Incoming.CorrelationId));

			NotificationRecord? Other = null;

			foreach (NotificationRecord Record in Records)
			{
				if (this.AreMergeCompatible(Record, Incoming))
					return Record;

				Other ??= Record;
			}

			return Other;
		}

		private async Task RaiseAdded(NotificationRecord Record)
		{
			EventHandlerAsync<NotificationRecordEventArgs>? Handler = this.OnNotificationAdded;
			if (Handler is not null)
				await Handler.Raise(this, new NotificationRecordEventArgs(Record));

			this.TrySatisfyExpectations(Record);
		}

		/// <summary>
		/// Awaits a notification matching the predicate within a timeout.
		/// </summary>
		/// <param name="Predicate">Predicate to match.</param>
		/// <param name="Timeout">Timeout.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		/// <returns>Notification if found, otherwise null.</returns>
		public async Task<NotificationRecord?> WaitForAsync(Func<NotificationRecord, bool> Predicate, TimeSpan Timeout, CancellationToken CancellationToken)
		{
			IEnumerable<NotificationRecord> FromDb = await Database.Find<NotificationRecord>(nameof(NotificationRecord.TimestampCreated));
			foreach (NotificationRecord Record in FromDb)
			{
				if (Predicate(Record))
					return Record;
			}

			TaskCompletionSource<NotificationRecord?> Tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
			Expectation expectation = new(Predicate, DateTime.UtcNow.Add(Timeout), Tcs, false);

			lock (this.expectations)
			{
				this.expectations.Add(expectation);
			}

			using CancellationTokenRegistration reg = CancellationToken.Register(() => Tcs.TrySetCanceled(CancellationToken));
			Task delayTask = Task.Delay(Timeout, CancellationToken);
			Task finished = await Task.WhenAny(Tcs.Task, delayTask);

			lock (this.expectations)
			{
				this.expectations.Remove(expectation);
			}

			if (finished == Tcs.Task)
				return await Tcs.Task;

			return null;
		}

		/// <summary>
		/// Registers an expectation that will auto-route matching notifications when they arrive.
		/// </summary>
		/// <param name="Predicate">Predicate to match.</param>
		/// <param name="Timeout">Timeout.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		public Task ExpectAsync(Func<NotificationRecord, bool> Predicate, TimeSpan Timeout, CancellationToken CancellationToken)
		{
			Expectation expectation = new(Predicate, DateTime.UtcNow.Add(Timeout), null, true);

			lock (this.expectations)
			{
				this.expectations.Add(expectation);
			}

			_ = Task.Delay(Timeout, CancellationToken).ContinueWith(_ =>
			{
				lock (this.expectations)
				{
					this.expectations.Remove(expectation);
				}
			}, CancellationToken.None, TaskContinuationOptions.RunContinuationsAsynchronously, TaskScheduler.Default);

			return Task.CompletedTask;
		}

		private void TrySatisfyExpectations(NotificationRecord Record)
		{
			List<Expectation> Matches = new();

			lock (this.expectations)
			{
				DateTime now = DateTime.UtcNow;
				for (int i = this.expectations.Count - 1; i >= 0; i--)
				{
					Expectation exp = this.expectations[i];
					if (exp.ExpiresAt < now)
					{
						this.expectations.RemoveAt(i);
						continue;
					}

					if (exp.Predicate(Record))
					{
						this.expectations.RemoveAt(i);
						Matches.Add(exp);
					}
				}
			}

			foreach (Expectation exp in Matches)
			{
				if (exp.Source is not null)
					exp.Source.TrySetResult(Record);

				if (exp.RouteOnMatch)
					_ = this.OpenAsync(Record.Id, CancellationToken.None);
			}
		}

		private NotificationIntent ToIntent(NotificationRecord Record)
		{
			Dictionary<string, string>? extras = JsonSerializer.Deserialize<Dictionary<string, string>>(Record.ExtrasJson);

			return new NotificationIntent
			{
				Action = Enum.TryParse(Record.Action, out NotificationAction action) ? action : NotificationAction.Unknown,
				EntityId = Record.EntityId,
				CorrelationId = Record.CorrelationId,
				Channel = Record.Channel,
				Title = Record.Title,
				Body = Record.Body,
				Extras = extras ?? new Dictionary<string, string>(),
				Version = Record.SchemaVersion,
				Presentation = Record.Presentation
			};
		}

		private sealed record Expectation(Func<NotificationRecord, bool> Predicate, DateTime ExpiresAt, TaskCompletionSource<NotificationRecord?>? Source, bool RouteOnMatch);

		private void IncrementChannelCount(string Channel)
		{
			lock (this.channelCounts)
			{
				this.channelCounts.TryGetValue(Channel, out int count);
				this.channelCounts[Channel] = count + 1;
			}
		}

		private void DecrementChannelCount(string Channel)
		{
			lock (this.channelCounts)
			{
				if (this.channelCounts.TryGetValue(Channel, out int count) && count > 0)
					this.channelCounts[Channel] = count - 1;
			}
		}

		private async Task RebuildChannelCountsAsync(CancellationToken CancellationToken)
		{
			lock (this.channelCounts)
			{
				this.channelCounts.Clear();
			}

			IEnumerable<NotificationRecord> records = await Database.Find<NotificationRecord>(nameof(NotificationRecord.TimestampCreated));
			foreach (NotificationRecord record in records)
			{
				CancellationToken.ThrowIfCancellationRequested();
				this.IncrementChannelCount(record.Channel);
			}
		}

		private string SerializeExtras(Dictionary<string, string> extras)
		{
			if (extras is null || extras.Count == 0)
				return string.Empty;

			StringBuilder builder = new StringBuilder();
			foreach (KeyValuePair<string, string> pair in extras.OrderBy(k => k.Key, StringComparer.Ordinal))
			{
				builder.Append(pair.Key);
				builder.Append('=');
				builder.Append(pair.Value);
				builder.Append(';');
			}

			return builder.ToString();
		}

		private IEnumerable<KeyValuePair<string, object?>> BuildLogProperties(NotificationIntent Intent, NotificationSource Source, string notificationId)
		{
			yield return new KeyValuePair<string, object?>("NotificationId", notificationId);
			yield return new KeyValuePair<string, object?>("Channel", Intent.Channel ?? string.Empty);
			yield return new KeyValuePair<string, object?>("Action", Intent.Action.ToString());
			yield return new KeyValuePair<string, object?>("EntityId", Intent.EntityId ?? string.Empty);
			yield return new KeyValuePair<string, object?>("CorrelationId", Intent.CorrelationId ?? string.Empty);
			yield return new KeyValuePair<string, object?>("Presentation", Intent.Presentation.ToString());
			yield return new KeyValuePair<string, object?>("Source", Source.ToString());
		}

		/// <summary>
		/// Gets if a new notification is a copy of a stored one: the same action, entity and correlation ID, and the same kind
		/// of request. Notifications about a contract share its ID, so an invitation and the news that someone signed are kept
		/// apart by their kind.
		/// </summary>
		/// <param name="existing">The stored notification.</param>
		/// <param name="incoming">The new notification.</param>
		/// <returns>If the new one merges with the stored one.</returns>
		private bool AreMergeCompatible(NotificationRecord existing, NotificationRecord incoming)
		{
			return string.Equals(existing.Action, incoming.Action, StringComparison.Ordinal) &&
				string.Equals(existing.EntityId, incoming.EntityId, StringComparison.Ordinal) &&
				string.Equals(existing.CorrelationId ?? string.Empty, incoming.CorrelationId ?? string.Empty, StringComparison.Ordinal) &&
				NotificationRequests.Classify(existing.Action, existing.Channel, existing.ExtrasJson) ==
				NotificationRequests.Classify(incoming.Action, incoming.Channel, incoming.ExtrasJson);
		}

		private string ResolveIdWithSalt(NotificationIntent intent, NotificationSource source)
		{
			string salt = Guid.NewGuid().ToString("N");
			StringBuilder builder = new StringBuilder();
			builder.Append(intent.Channel ?? string.Empty);
			builder.Append('|');
			builder.Append(intent.Action.ToString());
			builder.Append('|');
			builder.Append(intent.EntityId ?? string.Empty);
			builder.Append('|');
			builder.Append(intent.CorrelationId ?? string.Empty);
			builder.Append('|');
			builder.Append(intent.Title ?? string.Empty);
			builder.Append('|');
			builder.Append(intent.Body ?? string.Empty);
			builder.Append('|');
			builder.Append(this.SerializeExtras(intent.Extras));
			builder.Append('|');
			builder.Append(source.ToString());
			builder.Append('|');
			builder.Append(salt);

			byte[] input = Encoding.UTF8.GetBytes(builder.ToString());
			byte[] hash = SHA256.HashData(input);
			return Convert.ToHexString(hash);
		}


		private sealed class Filter
		{
			private readonly HashSet<string>? channels;
			private readonly HashSet<NotificationState>? states;

			public Filter(IReadOnlyList<string>? Channels, IReadOnlyList<NotificationState>? States)
			{
				if (Channels is not null && Channels.Count > 0)
					this.channels = new HashSet<string>(Channels, StringComparer.OrdinalIgnoreCase);

				if (States is not null && States.Count > 0)
					this.states = new HashSet<NotificationState>(States);
			}

			public bool Matches(NotificationRecord Record)
			{
				if (this.channels is not null && !this.channels.Contains(Record.Channel))
					return false;

				if (this.states is not null && !this.states.Contains(Record.State))
					return false;

				return true;
			}
		}
	}
}
