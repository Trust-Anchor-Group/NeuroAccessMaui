using NeuroAccessMaui.Exceptions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services.Xmpp;
using Waher.Networking.XMPP.StanzaErrors;

namespace NeuroAccessMaui.Services.UI.Alerts
{
	/// <summary>
	/// Words an error in plain language for the user.
	/// </summary>
	public static class ExceptionMessages
	{
		/// <summary>
		/// Gets a plain line that says why something failed, from the error or an error inside it.
		/// </summary>
		/// <remarks>
		/// An error that says the server turned the account off is also passed to the connection, so the app shows that the
		/// account is off everywhere, not only here.
		/// </remarks>
		/// <param name="Exception">The error, or null.</param>
		/// <returns>The line, in the user's language.</returns>
		public static string ForUser(Exception? Exception)
		{
			Exception? Current = Exception;

			while (Current is not null)
			{
				// The server turned the account off while the session stayed open. The app shows that everywhere.
				if (ServerRefusalText.IsAccountDisabled(Current.Message))
				{
					_ = ServiceRef.XmppService.NoteAccountTurnedOffAsync(Current.Message);
					return ServiceRef.Localizer[nameof(AppResources.ServerTurnedOffBar)];
				}

				if (Current is MissingNetworkException)
					return ServiceRef.Localizer[nameof(AppResources.ThereIsNoNetwork)];

				if (Current is TimeoutException)
					return ServiceRef.Localizer[nameof(AppResources.RequestTimedOut)];

				if (Current is TaskCanceledException || Current is OperationCanceledException)
					return ServiceRef.Localizer[nameof(AppResources.RequestWasCancelled)];

				if (Current is RecipientUnavailableException)
					return ServiceRef.Localizer[nameof(AppResources.ServiceUnavailable)];

				if (Current is NotAuthorizedException || Current is UnauthorizedAccessException)
					return ServiceRef.Localizer[nameof(AppResources.NotAuthorized)];

				if (Current is NotAllowedException)
					return ServiceRef.Localizer[nameof(AppResources.ActionNotAllowed)];

				if (Current is InternalServerErrorException)
					return ServiceRef.Localizer[nameof(AppResources.ServiceUnavailable)];

				Current = Current.InnerException;
			}

			return ServiceRef.Localizer[nameof(AppResources.SomethingWentWrong)];
		}

		/// <summary>
		/// Tells if a request may still have been carried out even though it failed, because no answer came in time.
		/// </summary>
		/// <remarks>
		/// The XMPP library reports a request that got no answer in time as the recipient being unavailable, so that error
		/// counts too.
		/// </remarks>
		/// <param name="Exception">The error, or null.</param>
		/// <returns>If the app can't tell whether the request was carried out.</returns>
		public static bool MayHaveGoneThrough(Exception? Exception)
		{
			for (Exception? Current = Exception; Current is not null; Current = Current.InnerException)
			{
				if (Current is TimeoutException || Current is RecipientUnavailableException)
					return true;
			}

			return false;
		}
	}
}
