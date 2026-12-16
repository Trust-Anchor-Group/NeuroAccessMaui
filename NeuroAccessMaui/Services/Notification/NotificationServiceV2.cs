using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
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
	public sealed class NotificationServiceV2 : INotificationServiceV2
	{
		private const int defaultSchemaVersion = 1;
		private const int maxPerChannel = 100;
		private const int maxTotal = 1000;

		/// <summary>
		/// The longest the service waits, while the app runs, to mark a request that expires. Requests that expire later are
		/// marked by <see cref="GetAsync"/> when it next reads them.
		/// </summary>
		private static readonly TimeSpan maxExpiryWait = TimeSpan.FromHours(1);
		private readonly INotificationIntentRouter intentRouter;
		private readonly INotificationFilterRegistry filterRegistry;
		private readonly INotificationRenderer renderer;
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
		/// Adds a runtime ignore filter. Dispose the handle to remove it.
		/// </summary>
		/// <param name="Predicate">Predicate to decide if an intent should be ignored.</param>
		public IDisposable AddIgnoreFilter(Func<NotificationIntent, NotificationFilterDecision> Predicate)
		{
			return this.filterRegistry.AddFilter(Predicate);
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

			NotificationFilterDecision Decision = this.filterRegistry.ShouldIgnore(Intent, false, CancellationToken);
			bool ShouldPersist = !Decision.IgnoreStore && Intent.Presentation is NotificationPresentation.RenderAndStore or NotificationPresentation.StoreOnly;
			bool ShouldRender = !Decision.IgnoreRender && Intent.Presentation is NotificationPresentation.RenderAndStore or NotificationPresentation.RenderOnly;
			NotificationRecord Record = this.CreateRecord(Intent, Source, RawPayload);

			if (!ShouldPersist)
			{
				if (ShouldRender)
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

			(NotificationRecord? ExistingRecord, bool NeedsSalt) = await FindMergeTargetAsync(Record);
			if (ExistingRecord is not null)
			{
				// Neither an answered petition nor a dismissed request from the same sender should reappear.
				bool Answered = IsAnsweredPetition(ExistingRecord);
				if (Answered || IsHiddenRequest(ExistingRecord, Record))
				{
					ServiceRef.LogService.LogInformational(Answered ? "Notification already answered" : "Notification already removed",
						this.BuildLogProperties(Intent, Source, ExistingRecord.Id).ToArray());
					return;
				}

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
				Record = ExistingRecord;
			}
			else
			{
				if (NeedsSalt)
					Record.Id = Intent.ComputeId(Source, Guid.NewGuid().ToString("N"));

				Record.State = NotificationState.Delivered;
				Record.DeliveredAt = DateTime.UtcNow;
				await Database.Insert(Record);
			}

			ServiceRef.LogService.LogInformational(ExistingRecord is null ? "Notification stored" : "Notification merged",
				this.BuildLogProperties(Intent, Source, Record.Id)
					.Append(new KeyValuePair<string, object?>("OccurrenceCount", Record.OccurrenceCount))
					.ToArray());
			await this.RaiseAddedAsync(Record);
			this.ExpireWhenDue(Record);
			if (ExistingRecord is null)
				await PruneAsync();

			if (ShouldRender)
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
			await this.RaiseAddedAsync(Record);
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
			NotificationRecord? Record = await this.LoadByIdAsync(Id);
			if (Record is not null)
				await this.SetConsumedAsync(Record);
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
			await this.RaiseAddedAsync(Record);
		}

		/// <summary>
		/// Retrieves notifications that match the query.
		/// </summary>
		/// <param name="Query">Query filter.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		/// <returns>Matching notifications.</returns>
		public async Task<IReadOnlyList<NotificationRecord>> GetAsync(NotificationQuery Query, CancellationToken CancellationToken)
		{
			IEnumerable<NotificationRecord> Records = await Database.Find<NotificationRecord>(nameof(NotificationRecord.TimestampCreated));
			List<NotificationRecord> All = [.. Records];

			// Requests outside this query still need to expire for the next reader.
			await ExpireDueAsync(All);

			IEnumerable<NotificationRecord> Matches = All;
			if (Query.Channels is { Count: > 0 } Channels)
				Matches = Matches.Where(Record => Channels.Contains(Record.Channel, StringComparer.OrdinalIgnoreCase));

			if (Query.States is { Count: > 0 } States)
				Matches = Matches.Where(Record => States.Contains(Record.State));

			return [.. Matches.OrderByDescending(Record => Record.TimestampCreated)];
		}

		/// <summary>
		/// Removes the oldest prunable notifications per channel, then across all channels.
		/// Unanswered requests count towards the limits but remain available until answered.
		/// </summary>
		private static async Task PruneAsync()
		{
			IEnumerable<NotificationRecord> Records = await Database.Find<NotificationRecord>(nameof(NotificationRecord.TimestampCreated));
			List<NotificationRecord> All = [.. Records.OrderBy(Record => Record.TimestampCreated)];
			List<NotificationRecord> ToDelete = [];

			foreach (IGrouping<string, NotificationRecord> Channel in All.GroupBy(Record => Record.Channel, StringComparer.OrdinalIgnoreCase))
			{
				int Excess = Channel.Count() - maxPerChannel;
				if (Excess > 0)
					ToDelete.AddRange(Channel.Where(IsPrunable).Take(Excess));
			}

			int Remaining = All.Count - ToDelete.Count - maxTotal;
			if (Remaining > 0)
			{
				HashSet<NotificationRecord> Deleting = [.. ToDelete];
				ToDelete.AddRange(All.Where(Record => !Deleting.Contains(Record) && IsPrunable(Record)).Take(Remaining));
			}

			foreach (NotificationRecord Record in ToDelete)
				await Database.Delete(Record);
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
				await this.RaiseAddedAsync(Record);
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

				await this.RaiseAddedAsync(Record);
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

			string Id = Intent.ComputeId(Source);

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
				SchemaVersion = Intent.Version > 0 ? Intent.Version : defaultSchemaVersion,
				TimestampCreated = DateTime.UtcNow,
				State = NotificationState.New,
				Source = Source,
				Presentation = Intent.Presentation
			};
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
		/// Finds the matching record without deleting other records that share a correlation ID.
		/// A sender can choose the same petition ID as someone else.
		/// </summary>
		/// <param name="Incoming">The new notification.</param>
		/// <returns>The merge target, or whether the new record needs a salt to avoid a collision.</returns>
		private static async Task<(NotificationRecord? Target, bool NeedsSalt)> FindMergeTargetAsync(NotificationRecord Incoming)
		{
			if (string.IsNullOrEmpty(Incoming.CorrelationId))
				return (null, false);

			IEnumerable<NotificationRecord> Records = await Database.Find<NotificationRecord>(
				new FilterFieldEqualTo(nameof(NotificationRecord.CorrelationId), Incoming.CorrelationId));

			bool NeedsSalt = false;
			foreach (NotificationRecord Record in Records)
			{
				if (AreMergeCompatible(Record, Incoming))
					return (Record, false);

				NeedsSalt = true;
			}

			return (null, NeedsSalt);
		}

		private async Task RaiseAddedAsync(NotificationRecord Record)
		{
			EventHandlerAsync<NotificationRecordEventArgs>? Handler = this.OnNotificationAdded;
			if (Handler is not null)
				await Handler.Raise(this, new NotificationRecordEventArgs(Record));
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
		/// <param name="Existing">The stored notification.</param>
		/// <param name="Incoming">The new notification.</param>
		/// <returns>If the new one merges with the stored one.</returns>
		private static bool AreMergeCompatible(NotificationRecord Existing, NotificationRecord Incoming)
		{
			return string.Equals(Existing.Action, Incoming.Action, StringComparison.Ordinal) &&
				string.Equals(Existing.EntityId, Incoming.EntityId, StringComparison.Ordinal) &&
				string.Equals(Existing.CorrelationId ?? string.Empty, Incoming.CorrelationId ?? string.Empty, StringComparison.Ordinal) &&
				NotificationRequests.Classify(Existing.Action, Existing.Channel, Existing.ExtrasJson) ==
				NotificationRequests.Classify(Incoming.Action, Incoming.Channel, Incoming.ExtrasJson);
		}
	}
}
