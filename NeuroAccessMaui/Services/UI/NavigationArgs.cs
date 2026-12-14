namespace NeuroAccessMaui.Services.UI
{
	/// <summary>
	/// An base class holding page specific navigation parameters.
	/// </summary>
	public class NavigationArgs
	{
		private NavigationArgs? parentArgs = null;
		private BackMethod backMethod = BackMethod.Inherited;
		private string? uniqueId = null;

		/// <summary>
		/// The completion source for the navigation task.
		/// Will return true when the navigation and transitions are completed.
		/// </summary>
		public readonly TaskCompletionSource<bool> NavigationCompletionSource = new();

		/// <summary>
		/// Returns the task for <see cref="NavigationCompletionSource"/>
		/// </summary>
		public Task GetNavigationCompletionTask()
		{
			return this.NavigationCompletionSource.Task;
		}

		/// <summary>
		/// Sets the reference to the main parent's <see cref="NavigationArgs"/>.
		/// </summary>
		public void SetBackArguments(NavigationArgs? ParentArgs, BackMethod BackMethod = BackMethod.Inherited, string? UniqueId = null)
		{
			this.backMethod = BackMethod;
			this.parentArgs = ParentArgs;
			this.uniqueId = UniqueId;
		}

		/// <summary>
		/// Follows inherited back settings to the first explicit route.
		/// </summary>
		/// <returns>The relative route, defaulting to a single pop.</returns>
		public string GetBackRoute()
		{
			NavigationArgs Current = this;
			while (Current.backMethod == BackMethod.Inherited && Current.parentArgs is not null)
				Current = Current.parentArgs;

			return Current.backMethod switch
			{
				BackMethod.Pop2 => "../..",
				BackMethod.Pop3 => "../../..",
				_ => ".."
			};
		}

		/// <summary>
		/// An unique view identifier used to search the args of similar view types.
		/// </summary>
		public string? UniqueId => this.uniqueId;

		/// <summary>
		/// Is the navigation animated
		/// </summary>
		public bool Animated { get; set; } = true;
	}
}
