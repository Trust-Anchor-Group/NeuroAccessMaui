namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// The facts about the identity the app uses for the user that decide the ID card's state. The ID card service reads
	/// them from the profile, and <see cref="IdCardStateMapper"/> turns them into a state. An application for a Personal ID
	/// has its own facts (<see cref="IdApplicationFacts"/>), since it never decides the card.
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
		/// The current time, in UTC.
		/// </summary>
		public DateTime Now { get; init; }

		/// <summary>
		/// How far the phone's time zone is ahead of UTC, so days are counted on the user's calendar.
		/// </summary>
		public TimeSpan LocalOffset { get; init; }
	}
}
