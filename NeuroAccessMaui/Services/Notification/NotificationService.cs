using System.Diagnostics.CodeAnalysis;
using Waher.Events;
using Waher.Persistence;
using Waher.Runtime.Inventory;

namespace NeuroAccessMaui.Services.Notification
{
	/// <summary>
	/// Reads and clears notification events stored by earlier versions of the app.
	/// </summary>
	[Singleton]
	public sealed class NotificationService : LoadableService, INotificationService, IDisposable
	{
		// Only the four original categories are displayed. Other records stay in the database.
		private const int nrTypes = 4;
		private readonly SemaphoreSlim initializationSemaphore = new(1, 1);
		private readonly SortedDictionary<CaseInsensitiveString, List<NotificationEvent>>[] events = CreateIndex();

		private static SortedDictionary<CaseInsensitiveString, List<NotificationEvent>>[] CreateIndex()
		{
			SortedDictionary<CaseInsensitiveString, List<NotificationEvent>>[] Index =
				new SortedDictionary<CaseInsensitiveString, List<NotificationEvent>>[nrTypes];

			for (int i = 0; i < Index.Length; i++)
				Index[i] = [];

			return Index;
		}

		/// <summary>
		/// Releases the load semaphore after outstanding operations have finished.
		/// </summary>
		public void Dispose()
		{
			this.initializationSemaphore.Dispose();
			GC.SuppressFinalize(this);
		}

		/// <summary>
		/// Loads the specified service.
		/// </summary>
		/// <param name="isResuming">Set to <c>true</c> to indicate the app is resuming as opposed to starting cold.</param>
		/// <param name="cancellationToken">Will stop the service load if the token is set.</param>
		public override async Task Load(bool isResuming, CancellationToken cancellationToken)
		{
			await this.initializationSemaphore.WaitAsync(cancellationToken);
			try
			{
				if (this.IsLoaded)
					return;

				SortedDictionary<CaseInsensitiveString, List<NotificationEvent>>[] Projection = CreateIndex();
				IEnumerable<NotificationEvent> LoadedEvents = await Database.Find<NotificationEvent>("Type", "Category");
				bool SkippedRecords = false;
				foreach (NotificationEvent Event in LoadedEvents)
				{
					cancellationToken.ThrowIfCancellationRequested();
					if (Event.Type is null || Event.Category is not { Value.Length: > 0 } Category ||
						(int)Event.Type < 0 || (int)Event.Type >= nrTypes)
					{
						SkippedRecords = true;
						continue;
					}
					SortedDictionary<CaseInsensitiveString, List<NotificationEvent>> ByCategory = Projection[(int)Event.Type];
					if (!ByCategory.TryGetValue(Category, out List<NotificationEvent>? Events))
						ByCategory[Category] = Events = [];
					Events.Add(Event);
				}
				if (SkippedRecords)
					Log.Warning("Unsupported notification records were retained and excluded from display.");
				lock (this.events)
				{
					for (int i = 0; i < nrTypes; i++)
						this.events[i] = Projection[i];
					this.IsLoaded = true;
				}
			}
			finally { this.initializationSemaphore.Release(); }
		}

		/// <summary>
		/// Deletes events for a given button and category.
		/// </summary>
		/// <param name="Type">Type of event</param>
		/// <param name="Category">Category</param>
		public async Task DeleteEvents(NotificationEventType Type, CaseInsensitiveString Category)
		{
			int TypeIndex = (int)Type;

			if (TypeIndex >= 0 && TypeIndex < nrTypes)
			{
				NotificationEvent[] ToDelete;

				lock (this.events)
				{
					SortedDictionary<CaseInsensitiveString, List<NotificationEvent>> ByCategory = this.events[TypeIndex];

					if (!ByCategory.TryGetValue(Category, out List<NotificationEvent>? Events))
						return;

					ToDelete = [.. Events];
					ByCategory.Remove(Category);
				}

				await this.DoDeleteEventsAsync(ToDelete);
			}
		}

		/// <summary>
		/// Deletes a specified set of events.
		/// </summary>
		/// <param name="Events">Events to delete.</param>
		public Task DeleteEvents(params NotificationEvent[] Events)
		{
			foreach (NotificationEvent Event in Events)
			{
				if (Event.Type is null || Event.Category is null)
					continue;

				int TypeIndex = (int)Event.Type;

				if (TypeIndex >= 0 && TypeIndex < nrTypes)
				{
					lock (this.events)
					{
						SortedDictionary<CaseInsensitiveString, List<NotificationEvent>> ByCategory = this.events[TypeIndex];

						if (ByCategory.TryGetValue(Event.Category, out List<NotificationEvent>? List) &&
							List.Remove(Event) &&
							List.Count == 0)
						{
							ByCategory.Remove(Event.Category);
						}
					}
				}

			}

			return this.DoDeleteEventsAsync(Events);
		}

		private async Task DoDeleteEventsAsync(NotificationEvent[] Events)
		{
			try
			{
				await Database.StartBulk();

				try
				{
					foreach (NotificationEvent Event in Events)
					{
						try
						{
							await Database.Delete(Event);
						}
						catch (KeyNotFoundException)
						{
							// Ignore, already deleted.
						}
					}
				}
				finally
				{
					await Database.EndBulk();
				}

				await this.OnNotificationsDeleted.Raise(this, new NotificationEventsArgs(Events));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Gets available notification events for a button.
		/// </summary>
		/// <param name="Type">Type of event</param>
		/// <returns>Recorded events.</returns>
		public NotificationEvent[] GetEvents(NotificationEventType Type)
		{
			int i = (int)Type;
			if (i < 0 || i >= nrTypes)
				return [];

			lock (this.events)
				return [.. this.events[i].Values.SelectMany(Events => Events)];
		}

		/// <summary>
		/// Gets available notification events for a button, sorted by category.
		/// </summary>
		/// <param name="Type">Type of event</param>
		/// <returns>Recorded events.</returns>
		public SortedDictionary<CaseInsensitiveString, NotificationEvent[]> GetEventsByCategory(NotificationEventType Type)
		{
			int i = (int)Type;
			if (i < 0 || i >= nrTypes)
				return [];

			lock (this.events)
			{
				SortedDictionary<CaseInsensitiveString, List<NotificationEvent>> ByCategory = this.events[i];
				SortedDictionary<CaseInsensitiveString, NotificationEvent[]> Result = [];

				foreach (KeyValuePair<CaseInsensitiveString, List<NotificationEvent>> P in ByCategory)
					Result[P.Key] = [.. P.Value];

				return Result;
			}
		}

		/// <summary>
		/// Tries to get available notification events.
		/// </summary>
		/// <param name="Type">Type of event</param>
		/// <param name="Category">Notification event category</param>
		/// <param name="Events">Notification events, if found.</param>
		/// <returns>If notification events where found for the given category.</returns>
		public bool TryGetNotificationEvents(NotificationEventType Type, CaseInsensitiveString Category,
			[NotNullWhen(true)] out NotificationEvent[]? Events)
		{
			int i = (int)Type;
			if (i < 0 || i >= nrTypes)
			{
				Events = null;
				return false;
			}

			lock (this.events)
			{
				SortedDictionary<CaseInsensitiveString, List<NotificationEvent>> ByCategory = this.events[i];

				if (!ByCategory.TryGetValue(Category, out List<NotificationEvent>? Events2))
				{
					Events = null;
					return false;
				}

				Events = [.. Events2];
				return true;
			}
		}

		/// <summary>
		/// Event raised when notifications have been deleted.
		/// </summary>
		public event EventHandlerAsync<NotificationEventsArgs>? OnNotificationsDeleted;

		/// <summary>
		/// Deletes pending events that have already been resolved.
		/// </summary>
		/// <param name="Resolver">Notification event resolver, determining which events are resolved.</param>
		public async Task DeleteResolvedEvents(IEventResolver Resolver)
		{
			NotificationEvent[] Resolved;
			lock (this.events)
			{
				Resolved = [.. this.events.SelectMany(Index => Index.Values)
					.SelectMany(Events => Events)
					.Where(Resolver.Resolves)];
			}

			if (Resolved.Length > 0)
				await this.DeleteEvents(Resolved);
		}
	}
}
