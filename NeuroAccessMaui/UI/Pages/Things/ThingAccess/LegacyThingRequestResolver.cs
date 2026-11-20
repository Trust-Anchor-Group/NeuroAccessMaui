using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.Notification.Things;

namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// Finds the requests the app kept the way it did before the notification records that no longer wait, so they are
	/// removed: those an answer also answers, or those about a thing whose access was reset or that was released.
	/// </summary>
	public sealed class LegacyThingRequestResolver : IEventResolver
	{
		private readonly Func<ThingAccessRequest, bool> resolves;

		/// <summary>
		/// Finds the requests an answer also answers.
		/// </summary>
		/// <param name="Answered">The request answered.</param>
		/// <param name="Scope">Who the answer applies to.</param>
		public LegacyThingRequestResolver(ThingAccessRequest Answered, ThingAccessScope Scope)
			: this(Answered, Scope, null)
		{
		}

		/// <summary>
		/// Finds the requests an answer also answers, also those of everyone who shows the token it names.
		/// </summary>
		/// <param name="Answered">The request answered.</param>
		/// <param name="Scope">Who the answer applies to.</param>
		/// <param name="Token">The token the answer names, for a token scope, or null.</param>
		public LegacyThingRequestResolver(ThingAccessRequest Answered, ThingAccessScope Scope, string? Token)
			: this(Other => Answered.Answers(Other, Scope, Token))
		{
		}

		/// <summary>
		/// Finds the requests that match a test.
		/// </summary>
		/// <param name="Resolves">If a request no longer waits.</param>
		public LegacyThingRequestResolver(Func<ThingAccessRequest, bool> Resolves)
		{
			this.resolves = Resolves;
		}

		/// <summary>
		/// Gets if an event no longer waits.
		/// </summary>
		/// <param name="Event">A waiting event.</param>
		/// <returns>If it no longer waits.</returns>
		public bool Resolves(NotificationEvent Event)
		{
			if (Event is not ProvisioningNotificationEvent Question)
				return false;

			ThingAccessRequest? Other = ThingAccessLegacy.RequestOf(Question);
			return Other is not null && this.resolves(Other);
		}
	}
}
