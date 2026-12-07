namespace NeuroAccessMaui.Services.UI.Alerts
{
	/// <summary>
	/// Runs alerts one at a time, in the order they were asked for. An alert waits until every alert asked for before it has
	/// been answered.
	/// </summary>
	/// <remarks>
	/// The queue is apart from the popup service's queue, so an alert asked for while a popup opens or closes, such as from
	/// a sheet that is starting, never waits for itself.
	/// </remarks>
	public sealed class AlertQueue
	{
		private readonly Lock turnLock = new();
		private Task last = Task.CompletedTask;

		/// <summary>
		/// Runs an alert once every alert asked for before it has finished, and gives its answer.
		/// </summary>
		/// <typeparam name="T">The type of the answer.</typeparam>
		/// <param name="Alert">Shows the alert and waits for its answer.</param>
		/// <returns>The answer. An alert that fails gives its error to its own caller only, and the next alert still runs.</returns>
		public async Task<T> RunAsync<T>(Func<Task<T>> Alert)
		{
			ArgumentNullException.ThrowIfNull(Alert);

			TaskCompletionSource Done = new(TaskCreationOptions.RunContinuationsAsynchronously);
			Task Previous;

			// Only the turn is taken under the lock. The alert itself runs outside it, after the one before it.
			lock (this.turnLock)
			{
				Previous = this.last;
				this.last = Done.Task;
			}

			try
			{
				await Previous;
				return await Alert();
			}
			finally
			{
				Done.TrySetResult();
			}
		}
	}
}
