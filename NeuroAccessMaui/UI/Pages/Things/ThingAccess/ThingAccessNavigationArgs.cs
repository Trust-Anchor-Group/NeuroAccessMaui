using NeuroAccessMaui.Services.Notification.Things;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.UI.Pages.Things.IsFriend;

namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// Holds what the access request page answers: the request, and when it was made.
	/// </summary>
	public class ThingAccessNavigationArgs : NavigationArgs
	{
		/// <summary>
		/// Creates empty navigation arguments. The page then has nothing to answer.
		/// </summary>
		public ThingAccessNavigationArgs()
		{
		}

		/// <summary>
		/// Creates navigation arguments for a request read from a notification.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <param name="AskedAt">When it was made, in UTC, if known.</param>
		public ThingAccessNavigationArgs(ThingAccessRequest Request, DateTime? AskedAt)
		{
			this.Request = Request;
			this.AskedAt = AskedAt;
		}

		/// <summary>
		/// The request, or null if there is none to answer.
		/// </summary>
		public ThingAccessRequest? Request { get; }

		/// <summary>
		/// When the request was made, in UTC, if known.
		/// </summary>
		public DateTime? AskedAt { get; }

		/// <summary>
		/// A request kept the way the app kept them before, which is removed when it is answered.
		/// </summary>
		public ProvisioningNotificationEvent? LegacyEvent { get; private init; }

		/// <summary>
		/// The names of the thing's values or settings, if the app learned them before the page opened.
		/// </summary>
		public string[]? AvailableNames { get; private init; }

		/// <summary>
		/// Makes navigation arguments from those of a request kept the way the app kept them before.
		/// </summary>
		/// <param name="Args">The older navigation arguments, if any.</param>
		/// <returns>The navigation arguments, which hold no request if the older ones lack what an answer needs.</returns>
		public static ThingAccessNavigationArgs FromLegacy(ProvisioningNavigationArgs? Args)
		{
			ProvisioningNotificationEvent? Event = Args?.Event;
			if (Event is null)
				return new ThingAccessNavigationArgs();

			ThingAccessRequest? Request = ThingAccessLegacy.RequestOf(Event);
			if (Request is null)
				return new ThingAccessNavigationArgs();

			return new ThingAccessNavigationArgs(Request, Event.Received)
			{
				LegacyEvent = Event,
				AvailableNames = ThingAccessLegacy.AvailableNamesOf(Event)
			};
		}
	}
}
