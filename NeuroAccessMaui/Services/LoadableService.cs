namespace NeuroAccessMaui.Services
{
	/// <inheritdoc/>
	public class LoadableService : ILoadableService
	{
		/// <summary>
		/// Gets whether the service is loaded.
		/// </summary>
		public bool IsLoaded { get; protected set; }

		/// <summary>
		/// Gets whether the service is being loaded.
		/// </summary>
		public bool IsLoading { get; protected set; }

		/// <summary>
		/// Gets whether the service is being unloaded.
		/// </summary>
		public bool IsUnloading { get; protected set; }

		/// <summary>
		/// If App is resuming service.
		/// </summary>
		public bool IsResuming { get; protected set; }

		/// <summary>
		/// Sets the <see cref="IsLoading"/> flag if the service isn't already loaded.
		/// </summary>
		/// <param name="IsResuming">If App is resuming service.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		/// <returns><c>true</c> if the service will load, <c>false</c> otherwise.</returns>
		protected bool BeginLoad(bool IsResuming, CancellationToken CancellationToken)
		{
			if (this.IsLoaded)
				return false;

			this.IsLoading = true;
			this.IsResuming = IsResuming;

			CancellationToken.ThrowIfCancellationRequested();

			return true;
		}

		/// <summary>
		/// Records the load result and clears the loading flag.
		/// </summary>
		/// <param name="isLoaded">The current loaded state to set.</param>
		protected void EndLoad(bool isLoaded)
		{
			this.IsLoaded = isLoaded;
			this.IsLoading = false;
		}

		/// <summary>
		/// Marks a loaded service as unloading.
		/// </summary>
		/// <returns><c>true</c> if the service will unload, <c>false</c> otherwise.</returns>
		protected bool BeginUnload()
		{
			if (!this.IsLoaded)
				return false;

			this.IsUnloading = true;

			return true;
		}

		/// <summary>
		/// Clears the loaded and unloading flags.
		/// </summary>
		protected void EndUnload()
		{
			this.IsLoaded = false;
			this.IsUnloading = false;
		}

		/// <inheritdoc/>
		public virtual Task Load(bool isResuming, CancellationToken cancellationToken)
		{
			return Task.CompletedTask;
		}

		/// <inheritdoc/>
		public virtual Task Unload()
		{
			return Task.CompletedTask;
		}
	}
}
