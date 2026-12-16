using NeuroAccessMaui.Services.Notification;
using Waher.Security;

namespace NeuroAccessMaui.Services.Identity
{
	/// <summary>
	/// Keeps the server's update of one of the user's own IDs from being stored as a notification when the user changes the
	/// ID on this phone, such as stopping a Personal ID or blocking an ID: the user's own act is not news.
	/// </summary>
	/// <remarks>
	/// A filter covers one ID and the one state the change leads to, so a later update to another state, such as a stopped
	/// ID that is reported as misused afterwards, is still told. It ends by itself after <see cref="lifetime"/>, as the
	/// server's update follows within seconds.
	/// </remarks>
	internal static class OwnIdNotifications
	{
		/// <summary>
		/// How long a filter lasts at most.
		/// </summary>
		private static readonly TimeSpan lifetime = TimeSpan.FromMinutes(5);

		/// <summary>
		/// Ignores the notifications about one ID in one state, until the returned handle is disposed, or at most for
		/// <see cref="lifetime"/>. Dispose it when the change failed, so a later change by anyone else is still told. An
		/// update that does not name its state is ignored too, while the filter lasts.
		/// </summary>
		/// <param name="IdentityId">The ID's number.</param>
		/// <param name="State">The state the change leads to.</param>
		/// <returns>A handle that ends the filter when disposed. Disposing it more than once does no harm.</returns>
		public static IDisposable IgnoreFor(string IdentityId, IdentityState State)
		{
			INotificationServiceV2 NotificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
			string IgnoredId = IdentityId;
			string IgnoredState = State.ToString();

			IDisposable Handle = NotificationService.AddIgnoreFilter((NotificationIntent Intent) =>
			{
				if (!string.Equals(Intent.Channel, Constants.PushChannels.Identities, StringComparison.OrdinalIgnoreCase))
					return NotificationFilterDecision.None;

				if (!string.Equals(Intent.EntityId, IgnoredId, StringComparison.OrdinalIgnoreCase))
					return NotificationFilterDecision.None;

				if (Intent.Extras.TryGetValue("state", out string? NamedState) &&
					!string.Equals(NamedState, IgnoredState, StringComparison.OrdinalIgnoreCase))
				{
					return NotificationFilterDecision.None;
				}

				return new NotificationFilterDecision(true, true, true);
			});

			_ = EndLaterAsync(Handle);

			return Handle;
		}

		/// <summary>
		/// Ends a filter once its time is up.
		/// </summary>
		/// <param name="Handle">The filter's handle.</param>
		/// <returns>A task that completes when the filter has ended.</returns>
		private static async Task EndLaterAsync(IDisposable Handle)
		{
			await Task.Delay(lifetime);
			Handle.Dispose();
		}
	}
}
