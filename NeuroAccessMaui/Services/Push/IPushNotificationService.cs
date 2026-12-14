namespace NeuroAccessMaui.Services.Push
{
	/// <summary>
	/// Interface for push notification services.
	/// </summary>
	public interface IPushNotificationService : ILoadableService
	{
		/// <summary>
		/// Checks if the Push Notification Token is current and registered properly.
		/// </summary>
		/// <param name="TokenInformation">Token supplied by the platform, if any.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		Task CheckPushNotificationToken(TokenInformation? TokenInformation = null, CancellationToken CancellationToken = default);
	}
}
