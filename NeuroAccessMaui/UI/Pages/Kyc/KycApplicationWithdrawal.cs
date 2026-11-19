using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Kyc;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Withdraws an application for a Personal ID that was sent and waits for a decision.
	/// </summary>
	/// <remarks>
	/// Withdrawing can't be undone and affects the provider, so it needs a strong confirmation with the
	/// <see cref="AuthenticationPurpose.RevokeApplication"/> purpose. If the server can't obsolete the application now, for
	/// example when offline, it is remembered as abandoned instead, so withdrawing never fails for the user: an abandoned
	/// application is never adopted, and is obsoleted once the server can be reached.
	/// </remarks>
	internal static class KycApplicationWithdrawal
	{
		/// <summary>
		/// Gets the sent application of an application on the phone: the application the profile holds, when it is the one
		/// the reference was sent as. A reference that is older or newer than the profile's application gets none, so a page
		/// never acts on an application it doesn't show.
		/// </summary>
		/// <param name="Reference">The application on the phone.</param>
		/// <returns>The sent application, or null when the profile holds none, or another one.</returns>
		public static LegalIdentity? SentApplicationOf(KycReference? Reference)
		{
			LegalIdentity? Application = ServiceRef.TagProfile.IdentityApplication;
			if (Application is null || Reference is null || !Reference.MatchesIdentityId(Application.Id))
				return null;

			return Application;
		}

		/// <summary>
		/// Withdraws one sent application.
		/// </summary>
		/// <param name="Reference">The application on the phone, if known, whose submission is cleared.</param>
		/// <param name="Application">The sent application to withdraw, from <see cref="SentApplicationOf"/>, or null when
		/// nothing was sent, so only the submission on the phone is cleared.</param>
		/// <param name="RequireConfirmation">If the user is asked to confirm before the PIN, or the caller has asked already.</param>
		/// <returns>If the application was withdrawn, or there was none to withdraw.</returns>
		public static async Task<bool> WithdrawAsync(KycReference? Reference, LegalIdentity? Application, bool RequireConfirmation)
		{
			if (Application is null)
			{
				if (Reference is not null)
					await ServiceRef.KycService.ClearSubmissionAsync(Reference);

				return true;
			}

			if (RequireConfirmation && !await BaseViewModel.AreYouSure(ServiceRef.Localizer[nameof(AppResources.KycWithdrawConfirm)]))
				return false;

			IAuthenticationService Authentication = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
			if (!await Authentication.AuthenticateUserAsync(AuthenticationPurpose.RevokeApplication, true,
				ServiceRef.Localizer[nameof(AppResources.KycWithdrawPinDetails)]))
			{
				return false;
			}

			try
			{
				await ObsoleteOrAbandonAsync(Application.Id);

				// Only the application withdrawn leaves the profile; a newer one sent meanwhile stays.
				if (string.Equals(ServiceRef.TagProfile.IdentityApplication?.Id, Application.Id, StringComparison.OrdinalIgnoreCase))
					await ServiceRef.TagProfile.SetIdentityApplication(null, true);

				if (Reference is not null)
					await ServiceRef.KycService.ClearSubmissionAsync(Reference);

				return true;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
				return false;
			}
		}

		/// <summary>
		/// Obsoletes a withdrawn application on the server, or remembers it as abandoned when the server can't do it now.
		/// </summary>
		/// <param name="IdentityId">The identity identifier of the application.</param>
		private static async Task ObsoleteOrAbandonAsync(string IdentityId)
		{
			try
			{
				await ServiceRef.XmppService.ObsoleteLegalIdentity(IdentityId);
			}
			catch (Waher.Networking.XMPP.StanzaErrors.ItemNotFoundException)
			{
				// Already gone on the server.
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.CancelApplication"));
				await ServiceRef.KycService.AddAbandonedApplicationIdentityIdAsync(IdentityId);
			}
		}
	}
}
