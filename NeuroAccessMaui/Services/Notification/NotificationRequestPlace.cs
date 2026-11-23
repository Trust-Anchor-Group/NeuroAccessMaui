namespace NeuroAccessMaui.Services.Notification
{
	/// <summary>
	/// Where a request can still be answered once the user has removed it from the notification list. Made by
	/// <see cref="NotificationRequests.PlaceOf"/>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum NotificationRequestPlace
	{
		/// <summary>
		/// Nowhere else: requests to see the user's ID, to sign, and to confirm someone's details are only reached from their
		/// notification, so a removed one can't be answered later.
		/// </summary>
		NotificationsOnly,

		/// <summary>
		/// In Contracts: a contract invitation from the contract, and a request to see a contract under Needs you there.
		/// </summary>
		Contracts,

		/// <summary>
		/// In Contacts and Chats, which list the people who want to add the user.
		/// </summary>
		Contacts,

		/// <summary>
		/// In My things, which lists the requests for access to the user's things.
		/// </summary>
		Things
	}
}
