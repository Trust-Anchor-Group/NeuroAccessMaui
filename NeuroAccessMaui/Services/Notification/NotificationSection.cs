namespace NeuroAccessMaui.Services.Notification
{
	/// <summary>
	/// The part of the notification list a notification is shown in.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum NotificationSection
	{
		/// <summary>
		/// A request that waits for the user's answer. Home lists the same records under Needs you.
		/// </summary>
		NeedsYou,

		/// <summary>
		/// Something that came today and needs no answer. An answered request is not listed; see
		/// <see cref="NotificationRequests.IsListed"/>.
		/// </summary>
		Today,

		/// <summary>
		/// Something that came before today and needs no answer.
		/// </summary>
		Earlier
	}
}
