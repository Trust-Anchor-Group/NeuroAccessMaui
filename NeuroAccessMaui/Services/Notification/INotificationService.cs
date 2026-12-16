using System.Diagnostics.CodeAnalysis;
using Waher.Events;
using Waher.Persistence;
using Waher.Runtime.Inventory;

namespace NeuroAccessMaui.Services.Notification
{
	/// <summary>
	/// Reads and clears notification events stored by earlier versions of the app.
	/// </summary>
	[DefaultImplementation(typeof(NotificationService))]
	public interface INotificationService : ILoadableService
	{
		/// <summary>
		/// Deletes events for a given button and category.
		/// </summary>
		/// <param name="Type">Type of event</param>
		/// <param name="Category">Category</param>
		Task DeleteEvents(NotificationEventType Type, CaseInsensitiveString Category);

		/// <summary>
		/// Deletes a specified set of events.
		/// </summary>
		/// <param name="Events">Events to delete.</param>
		Task DeleteEvents(params NotificationEvent[] Events);

		/// <summary>
		/// Gets available notification events for a button.
		/// </summary>
		/// <param name="Type">Type of event</param>
		/// <returns>Recorded events.</returns>
		NotificationEvent[] GetEvents(NotificationEventType Type);

		/// <summary>
		/// Gets available notification events for a button, sorted by category.
		/// </summary>
		/// <param name="Type">Type of event</param>
		/// <returns>Recorded events.</returns>
		SortedDictionary<CaseInsensitiveString, NotificationEvent[]> GetEventsByCategory(NotificationEventType Type);

		/// <summary>
		/// Tries to get available notification events.
		/// </summary>
		/// <param name="Type">Type of event</param>
		/// <param name="Category">Notification event category</param>
		/// <param name="Events">Notification events, if found.</param>
		/// <returns>If notification events where found for the given category.</returns>
		bool TryGetNotificationEvents(NotificationEventType Type, CaseInsensitiveString Category, [NotNullWhen(true)] out NotificationEvent[]? Events);

		/// <summary>
		/// Event raised when notifications have been deleted.
		/// </summary>
		event EventHandlerAsync<NotificationEventsArgs>? OnNotificationsDeleted;

		/// <summary>
		/// Deletes pending events that have already been resolved.
		/// </summary>
		/// <param name="Resolver">Notification event resolver, determining which events are resolved.</param>
		Task DeleteResolvedEvents(IEventResolver Resolver);
	}
}
