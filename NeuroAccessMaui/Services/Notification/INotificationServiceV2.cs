using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Waher.Events;
using Waher.Runtime.Inventory;

namespace NeuroAccessMaui.Services.Notification
{
	/// <summary>
	/// Interface for the redesigned notification service.
	/// </summary>
	public interface INotificationServiceV2 : ILoadableService
	{
		/// <summary>
		/// Adds or updates a notification based on the provided intent.
		/// </summary>
		/// <param name="Intent">Notification intent.</param>
		/// <param name="Source">Origin of the notification.</param>
		/// <param name="RawPayload">Raw payload, if any.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		Task AddAsync(NotificationIntent Intent, NotificationSource Source, string? RawPayload, CancellationToken CancellationToken);

		/// <summary>
		/// Opens a notification, as a tap on it does, and routes it to its page. A request that stays until it is answered
		/// (see <see cref="NotificationRequests.StaysUntilAnswered"/>) is only marked read, so it stays under Needs you until
		/// its page marks it answered with <see cref="MarkAnsweredAsync"/>. Anything else is marked consumed. A request the
		/// router finds no longer waiting is marked answered, and a request that has expired (see
		/// <see cref="NotificationRequests.ExpiresAt"/>) is marked answered and says so instead of opening its page.
		/// </summary>
		/// <param name="Id">Notification identifier.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		Task OpenAsync(string Id, CancellationToken CancellationToken);

		/// <summary>
		/// Opens a notification, the same as <see cref="OpenAsync"/>. Kept for the code that handles taps on the phone's own
		/// notifications.
		/// </summary>
		/// <param name="Id">Notification identifier.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		Task ConsumeAsync(string Id, CancellationToken CancellationToken);

		/// <summary>
		/// Opens the stored notifications of one event, as a tap on the newest of them does, for a caller that knows the
		/// event but not the record, such as a toast. Records are found by channel, action and correlation ID, because a
		/// record merged from several events keeps the ID of the first.
		/// </summary>
		/// <param name="Channel">The notification channel.</param>
		/// <param name="Action">The notification action.</param>
		/// <param name="CorrelationId">The event's correlation ID.</param>
		/// <param name="EntityId">The event's entity, such as the sender of a request. When given, only records about it are
		/// opened, because whoever sends a petition chooses its ID.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		/// <returns>If a stored notification was found and opened. If not, nothing was routed.</returns>
		Task<bool> OpenEventAsync(string? Channel, NotificationAction Action, string? CorrelationId, string? EntityId,
			CancellationToken CancellationToken);

		/// <summary>
		/// Marks every stored notification about a request answered, so it leaves Needs you everywhere. The request pages call
		/// it when the user has answered. Only notifications with the same correlation ID, kind of request and sender are
		/// marked, so a request can never answer someone else's. A later copy of an answered petition does not bring it back.
		/// </summary>
		/// <param name="Kind">The kind of request that was answered.</param>
		/// <param name="Sender">The address of the one who asked, full or bare. An invitation is answered by its contract, so it
		/// needs none.</param>
		/// <param name="CorrelationId">The request's correlation ID: the petition ID, for petitions, and the contract ID, for
		/// invitations.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		Task MarkAnsweredAsync(NotificationRequestKind Kind, string? Sender, string CorrelationId, CancellationToken CancellationToken);

		/// <summary>
		/// Marks a notification as consumed without routing it.
		/// </summary>
		/// <param name="Id">Notification identifier.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		Task MarkConsumedAsync(string Id, CancellationToken CancellationToken);

		/// <summary>
		/// Removes notifications from the notification list, as the user asked. A notice is deleted. A request is hidden: it
		/// is not answered and whoever asked is not told, it can still be answered where it lives, and a later copy of it
		/// does not bring it back. See <see cref="NotificationRequests.DismissalOf"/>.
		/// </summary>
		/// <param name="Ids">Notification identifiers.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		Task DismissAsync(IEnumerable<string> Ids, CancellationToken CancellationToken);

		/// <summary>
		/// Retrieves notifications matching the query with optional paging. Requests that have expired are marked answered
		/// first, so every reader sees them as no longer waiting.
		/// </summary>
		/// <param name="Query">Query filter.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		/// <returns>List of notifications.</returns>
		Task<IReadOnlyList<NotificationRecord>> GetAsync(NotificationQuery Query, CancellationToken CancellationToken);

		/// <summary>
		/// Applies retention pruning.
		/// </summary>
		/// <param name="CancellationToken">Cancellation token.</param>
		Task PruneAsync(CancellationToken CancellationToken);

		/// <summary>
		/// Awaits a notification matching the predicate within a timeout.
		/// </summary>
		/// <param name="Predicate">Match predicate.</param>
		/// <param name="Timeout">Timeout.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		/// <returns>The matching notification, if any.</returns>
		Task<NotificationRecord?> WaitForAsync(Func<NotificationRecord, bool> Predicate, TimeSpan Timeout, CancellationToken CancellationToken);

		/// <summary>
		/// Registers an expectation that will auto-route a matching notification when it arrives.
		/// </summary>
		/// <param name="Predicate">Match predicate.</param>
		/// <param name="Timeout">Timeout.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		Task ExpectAsync(Func<NotificationRecord, bool> Predicate, TimeSpan Timeout, CancellationToken CancellationToken);

		/// <summary>
		/// Event raised when a notification is added or updated.
		/// </summary>
		event EventHandlerAsync<NotificationRecordEventArgs>? OnNotificationAdded;

		/// <summary>
		/// Marks a notification as read without consuming it.
		/// </summary>
		/// <param name="Id">Notification identifier.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		Task MarkReadAsync(string Id, CancellationToken CancellationToken);

		/// <summary>
		/// Current counts per channel.
		/// </summary>
		IReadOnlyDictionary<string, int> ChannelCounts { get; }

		/// <summary>
		/// Adds a runtime ignore filter. Dispose the handle to remove it.
		/// </summary>
		/// <param name="Predicate">Predicate to decide which handling to ignore.</param>
		IDisposable AddIgnoreFilter(Func<NotificationIntent, NotificationFilterDecision> Predicate);

		/// <summary>
		/// Computes the stable identifier for an intent using the same logic as storage.
		/// </summary>
		/// <param name="Intent">Notification intent.</param>
		/// <param name="Source">Source used when hashing the intent.</param>
		/// <returns>Stable identifier.</returns>
		string ComputeId(NotificationIntent Intent, NotificationSource Source);

		/// <summary>
		/// Deletes notifications by identifier.
		/// </summary>
		/// <param name="Ids">Notification identifiers.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		Task DeleteAsync(IEnumerable<string> Ids, CancellationToken CancellationToken);

		/// <summary>
		/// Attempts to route any pending deferred intents, and says that a request opened before the first page was shown,
		/// such as by a tap that started the app, has expired.
		/// </summary>
		/// <param name="CancellationToken">Cancellation token.</param>
		Task ProcessPendingAsync(CancellationToken CancellationToken);
	}
}
