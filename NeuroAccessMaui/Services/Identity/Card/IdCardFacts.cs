namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// The facts about the user's identity and ID application that decide the ID card's state. The ID card service reads
	/// them from the profile and the stored applications, and <see cref="IdCardStateMapper"/> turns them into a state.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class IdCardFacts
	{
		/// <summary>
		/// The state of the identity the app uses for the user.
		/// </summary>
		public IdCardIdentityStatus IdentityStatus { get; init; }

		/// <summary>
		/// If the identity in use has the user's name, which makes it a Personal ID. A basic ID from sign up has none.
		/// </summary>
		public bool IdentityHasName { get; init; }

		/// <summary>
		/// The last moment the identity in use is valid, in UTC, or null if it is not known.
		/// </summary>
		public DateTime? IdentityValidTo { get; init; }

		/// <summary>
		/// Where the latest application for a Personal ID is.
		/// </summary>
		public IdCardApplicationStage ApplicationStage { get; init; }

		/// <summary>
		/// If the reviewer's latest answer to a sent application lists details or photos that must be changed.
		/// </summary>
		public bool ReviewAsksForChanges { get; init; }

		/// <summary>
		/// How many people have confirmed the details of the current application.
		/// </summary>
		public int ConfirmedPeerReviews { get; init; }

		/// <summary>
		/// If the automatic check of the current application left details open, with nothing wrong, so the application waits
		/// for confirmation (<see cref="IdCardStateMapper.LeavesDetailsOpen"/>).
		/// </summary>
		public bool ReviewLeavesDetailsOpen { get; init; }

		/// <summary>
		/// The current time, in UTC.
		/// </summary>
		public DateTime Now { get; init; }

		/// <summary>
		/// How far the phone's time zone is ahead of UTC, so days are counted on the user's calendar.
		/// </summary>
		public TimeSpan LocalOffset { get; init; }
	}
}
