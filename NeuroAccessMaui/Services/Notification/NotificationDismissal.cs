namespace NeuroAccessMaui.Services.Notification
{
	/// <summary>
	/// What removing a notification from the notification list does to its stored record. Made by
	/// <see cref="NotificationRequests.DismissalOf"/>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum NotificationDismissal
	{
		/// <summary>
		/// The record is deleted. For a notice, which nothing else reads.
		/// </summary>
		Delete,

		/// <summary>
		/// The record is kept, but no longer listed in Notifications or under Needs you on Home. For a request: it is not
		/// answered, the pages that show it where it lives still find it, and a later copy of it does not bring it back.
		/// </summary>
		Hide
	}
}
