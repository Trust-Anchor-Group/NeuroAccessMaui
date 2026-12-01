namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// The states of the user's ID card, as Home, Profile and Your ID show it. The card always shows the ID the user has
	/// now: each state says which ID that is, if it can be used, and what the user does next.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// <para>
	/// An application for a Personal ID never takes the card's place: it is one row under the card, with its own state
	/// (<see cref="IdApplicationRowState"/>). <see cref="NotSent"/>, <see cref="NeedsChanges"/>,
	/// <see cref="WaitingForPeople"/>, <see cref="Finishing"/> and <see cref="RanOutOfTime"/> describe an application, so
	/// <see cref="IdCardStateMapper.Map"/> never gives them. They keep their stable keys.
	/// </para>
	/// </remarks>
	public enum IdCardState
	{
		/// <summary>
		/// The basic ID from sign up, with the confirmed phone number and email address, valid for more than
		/// <see cref="IdCardStateMapper.ExpiresSoonDays"/> days.
		/// </summary>
		BasicId,

		/// <summary>
		/// The ID in use was sent and still waits for the provider's approval.
		/// </summary>
		Checking,

		/// <summary>
		/// An application that the reviewer asked the user to change. The user's own card never shows it.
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
		/// An application that is saved on the phone but not sent. The user's own card never shows it.
		/// </summary>
		NotSent,

		/// <summary>
		/// An application that waits for confirmation. The user's own card never shows it.
		/// </summary>
		WaitingForPeople,

		/// <summary>
		/// An application that was approved while the Personal ID is made. The user's own card never shows it.
		/// </summary>
		Finishing,

		/// <summary>
		/// The ID in use was not approved.
		/// </summary>
		NotApproved,

		/// <summary>
		/// The Personal ID in use has passed its last valid day.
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
		/// An application that ran out of time before it was finished. The user's own card never shows it.
		/// </summary>
		RanOutOfTime,

		/// <summary>
		/// The basic ID from sign up, which expires within <see cref="IdCardStateMapper.ExpiresSoonDays"/> days. The user
		/// confirms the phone number and email address again to keep using an ID.
		/// </summary>
		BasicExpiresSoon,

		/// <summary>
		/// The basic ID from sign up has passed its last valid day. The user confirms the phone number and email address again
		/// to get a new one.
		/// </summary>
		BasicExpired,

		/// <summary>
		/// The app has no ID for the user on this phone. The user confirms the phone number and email address to get a basic
		/// ID.
		/// </summary>
		NoId
	}
}
