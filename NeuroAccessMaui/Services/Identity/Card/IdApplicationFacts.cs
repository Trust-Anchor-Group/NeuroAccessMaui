namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// The facts about the user's latest application for a Personal ID that decide the row under the ID card. The ID card
	/// service reads them from the stored application, and <see cref="IdApplicationRowMapper"/> turns them into the row's
	/// state.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed record IdApplicationFacts
	{
		/// <summary>
		/// No application: nothing to show under the card.
		/// </summary>
		public static readonly IdApplicationFacts None = new();

		/// <summary>
		/// Where the application is.
		/// </summary>
		public IdCardApplicationStage Stage { get; init; }

		/// <summary>
		/// If the reviewer's latest answer to the application lists details or photos that must be changed.
		/// </summary>
		public bool ReviewAsksForChanges { get; init; }

		/// <summary>
		/// If the automatic check of the application left details open, with nothing wrong, so the application waits for
		/// confirmation (<see cref="IdCardStateMapper.LeavesDetailsOpen"/>).
		/// </summary>
		public bool ReviewLeavesDetailsOpen { get; init; }

		/// <summary>
		/// How many people have confirmed the details of the application.
		/// </summary>
		public int ConfirmedPeerReviews { get; init; }

		/// <summary>
		/// If the application is the ID the card shows, as right after it is approved, while the app can still keep it as
		/// waiting for approval, or while the ID in use itself waits for approval. The card then says it, and no row shows.
		/// </summary>
		public bool IsIdentityInUse { get; init; }

		/// <summary>
		/// If the user has opened the application from its row since it ended without an ID: it was not approved, or it ran
		/// out of time. The row then goes away.
		/// </summary>
		public bool OpenedAfterEnd { get; init; }
	}
}
