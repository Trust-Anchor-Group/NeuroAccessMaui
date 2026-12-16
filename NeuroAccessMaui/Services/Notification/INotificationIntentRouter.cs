using System.Threading;
using System.Threading.Tasks;

namespace NeuroAccessMaui.Services.Notification
{
	/// <summary>
	/// Routes notification intents to navigation targets.
	/// </summary>
	public interface INotificationIntentRouter
	{
		/// <summary>
		/// Routes a notification intent.
		/// </summary>
		/// <param name="Intent">Notification intent.</param>
		/// <param name="FromUserInteraction">If true, routing was triggered by user interaction.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		/// <returns>Routing result.</returns>
		Task<NotificationRouteResult> RouteAsync(NotificationIntent Intent, bool FromUserInteraction, CancellationToken CancellationToken);

		/// <summary>
		/// Tells the user that the request a notification points to can no longer be answered, instead of opening its page.
		/// Nothing is shown while no page is, such as for a tap that starts the app.
		/// </summary>
		/// <param name="CancellationToken">Cancellation token.</param>
		/// <returns>If the message was shown. False while no page is, so the caller can show it once one is.</returns>
		Task<bool> ShowNoLongerAvailableAsync(CancellationToken CancellationToken);
	}
}
