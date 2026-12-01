namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// The twelve states of the user's ID card, as Home, Profile and Your ID show it. Each state says what the user has and
	/// what happens next. The order follows the numbers on the design's ID card boards.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum IdCardState
	{
		/// <summary>
		/// The basic ID from sign up, with the confirmed phone number and email address, and no application for a Personal ID.
		/// </summary>
		BasicId,

		/// <summary>
		/// An application for a Personal ID waits for the provider's review.
		/// </summary>
		Checking,

		/// <summary>
		/// The reviewer asked the user to change something in the application before it can be approved.
		/// </summary>
		NeedsChanges,

		/// <summary>
		/// A Personal ID that is valid for more than <see cref="IdCardStateMapper.ExpiresSoonDays"/> days.
		/// </summary>
		Verified,

		/// <summary>
		/// A Personal ID that expires within <see cref="IdCardStateMapper.ExpiresSoonDays"/> days.
		/// </summary>
		ExpiresSoon,

		/// <summary>
		/// An application for a Personal ID that is saved on the phone but not sent yet.
		/// </summary>
		NotSent,

		/// <summary>
		/// An application waits for the people the user asked to confirm their details, and at least one has.
		/// </summary>
		WaitingForPeople,

		/// <summary>
		/// The application was approved and the Personal ID is being made.
		/// </summary>
		Finishing,

		/// <summary>
		/// The application, or the ID in use, was not approved.
		/// </summary>
		NotApproved,

		/// <summary>
		/// The ID in use has passed its last valid day.
		/// </summary>
		Expired,

		/// <summary>
		/// The ID in use was reported as misused, so nobody can use it any more.
		/// </summary>
		Blocked,

		/// <summary>
		/// The ID in use was replaced, and the app has no newer one.
		/// </summary>
		Replaced,

		/// <summary>
		/// The application for a Personal ID ran out of time before it was finished, and the user applies again.
		/// </summary>
		RanOutOfTime
	}
}
