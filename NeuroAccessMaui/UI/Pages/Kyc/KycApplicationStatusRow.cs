namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Represents one step on the timeline of the KYC application status page: sent, being checked, or the ID is ready.
	/// </summary>
	public sealed class KycApplicationStatusRow
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="KycApplicationStatusRow"/> class.
		/// </summary>
		/// <param name="Title">Step title.</param>
		/// <param name="Description">Step description, or an empty string.</param>
		/// <param name="State">Where the application is in relation to the step.</param>
		/// <param name="IsLast">If the step is the last on the timeline, so no line leads on from it.</param>
		/// <param name="SpokenText">What screen readers say for the step, with its state in words.</param>
		public KycApplicationStatusRow(string Title, string Description, KycTimelineStepState State, bool IsLast, string SpokenText)
		{
			this.Title = Title;
			this.Description = Description;
			this.State = State;
			this.IsLast = IsLast;
			this.SpokenText = SpokenText;
		}

		/// <summary>
		/// Gets what screen readers say for the step, with its state in words, since the state is drawn only as a dot.
		/// </summary>
		public string SpokenText { get; }

		/// <summary>
		/// Gets the step title.
		/// </summary>
		public string Title { get; }

		/// <summary>
		/// Gets the step description.
		/// </summary>
		public string Description { get; }

		/// <summary>
		/// Gets a value indicating whether the step has a description to show.
		/// </summary>
		public bool HasDescription => !string.IsNullOrWhiteSpace(this.Description);

		/// <summary>
		/// Gets where the application is in relation to the step.
		/// </summary>
		public KycTimelineStepState State { get; }

		/// <summary>
		/// Gets a value indicating whether the step is the last on the timeline.
		/// </summary>
		public bool IsLast { get; }

		/// <summary>
		/// Gets a value indicating whether a line leads on to the next step.
		/// </summary>
		public bool ShowsLine => !this.IsLast;

		/// <summary>
		/// Gets a value indicating whether the step is done.
		/// </summary>
		public bool IsDone => this.State == KycTimelineStepState.Done;

		/// <summary>
		/// Gets a value indicating whether the application is at this step now.
		/// </summary>
		public bool IsCurrent => this.State == KycTimelineStepState.Current;

		/// <summary>
		/// Gets a value indicating whether the step comes later.
		/// </summary>
		public bool IsUpcoming => this.State == KycTimelineStepState.Upcoming;

		/// <summary>
		/// Gets a value indicating whether the line from this step to the next is drawn as travelled.
		/// </summary>
		public bool IsLineDone => this.IsDone;
	}
}
