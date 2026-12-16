using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.UI.Toasts;
using Waher.Networking.XMPP.Contracts;
using Waher.Persistence;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Withdraws an application for a Personal ID that was sent and waits for a decision.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Withdrawing can't be undone and affects the provider, so it needs a strong confirmation with the
	/// <see cref="AuthenticationPurpose.RevokeApplication"/> purpose. After the PIN, the application is read again, from the
	/// phone and from the server: it must be the one the user confirmed, still waiting for review, or nothing is done. This
	/// keeps an application the provider approved during the PIN, and whose ID is being made, from being thrown away.
	/// </para>
	/// <para>
	/// If the server can't obsolete the application now, for example when offline, it is remembered as abandoned instead, so
	/// withdrawing never fails for the user: an abandoned application is never adopted, and is obsoleted once the server can
	/// be reached.
	/// </para>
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
		/// Gets if an application on the phone was sent directly, without a preview, see
		/// <see cref="KycWithdrawRules.IsDirectApplication"/>. A sent application that links to a preview is a final
		/// application being made, never a direct one.
		/// </summary>
		/// <param name="Reference">The application on the phone.</param>
		/// <returns>If it was sent without a preview.</returns>
		public static bool IsDirectApplication(KycReference? Reference)
		{
			if (Reference is null)
				return false;

			string? PreviewLink = SentApplicationOf(Reference)?[Constants.XmppProperties.Preview];
			return KycWithdrawRules.IsDirectApplication(Reference.PreviewIdentityId, Reference.ReservedPreviewIdentityId, PreviewLink);
		}

		/// <summary>
		/// Gets the status of an application on the phone, as the ID card reads it.
		/// </summary>
		/// <param name="Reference">The application on the phone.</param>
		/// <returns>The status.</returns>
		public static IdCardApplicationStatus StatusOf(KycReference? Reference)
		{
			KycApplicationStatus Status = KycApplicationStatusResolver.Resolve(
				Reference,
				ServiceRef.TagProfile.LegalIdentity,
				ServiceRef.TagProfile.IdentityApplication);

			return IdCardStateMapper.StatusFromName(Status.Kind.ToString());
		}

		/// <summary>
		/// The one guard for "may this application be withdrawn now", used by the status page and by the form alike: a sent
		/// application that the profile holds and that waits for review. Never while the ID is being made.
		/// </summary>
		/// <param name="Reference">The application on the phone.</param>
		/// <returns>If it may be withdrawn.</returns>
		public static bool MayWithdraw(KycReference? Reference)
		{
			return KycWithdrawRules.MayWithdraw(StatusOf(Reference), IsDirectApplication(Reference), SentApplicationOf(Reference)?.Id);
		}

		/// <summary>
		/// Asks the user to confirm, then for the PIN, and withdraws the application if it is still the one confirmed.
		/// </summary>
		/// <param name="Reference">The application on the phone, as the page shows it.</param>
		/// <param name="ConfirmedApplicationId">The identifier of the sent application the page shows.</param>
		/// <returns>How it ended.</returns>
		public static async Task<KycWithdrawOutcome> WithdrawAsync(KycReference Reference, string ConfirmedApplicationId)
		{
			if (!await ServiceRef.AlertService.ConfirmAsync(
				ServiceRef.Localizer[nameof(AppResources.AlertKycWithdrawTitle)],
				ServiceRef.Localizer[nameof(AppResources.AlertKycWithdrawBody)],
				ServiceRef.Localizer[nameof(AppResources.KycWithdraw)]))
			{
				return KycWithdrawOutcome.Cancelled;
			}

			IAuthenticationService Authentication = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
			if (!await Authentication.AuthenticateUserAsync(AuthenticationPurpose.RevokeApplication, true,
				ServiceRef.Localizer[nameof(AppResources.KycWithdrawPinDetails)]))
			{
				return KycWithdrawOutcome.Cancelled;
			}

			return await WithdrawConfirmedAsync(Reference, ConfirmedApplicationId);
		}

		/// <summary>
		/// Withdraws an application the user has already confirmed with the PIN, as part of a larger act such as replacing
		/// it. The application is read again first, from the phone and from the server, and nothing is done when it changed
		/// while the user confirmed.
		/// </summary>
		/// <remarks>
		/// The scanned document stays with the application on the phone, so the next application sends the user to read the
		/// chip again before it is sent, and a replacement carries the same document. The chip check never stays: it is tied
		/// to the application it was made for. Once the server has withdrawn the application, the outcome is
		/// <see cref="KycWithdrawOutcome.Withdrawn"/> even when tidying up on the phone fails, so the caller always tells the
		/// user what happened.
		/// </remarks>
		/// <param name="Reference">The application on the phone. Its copy follows the cleared submission.</param>
		/// <param name="ConfirmedApplicationId">The identifier of the sent application the user confirmed withdrawing.</param>
		/// <returns>How it ended.</returns>
		public static async Task<KycWithdrawOutcome> WithdrawConfirmedAsync(KycReference Reference, string ConfirmedApplicationId)
		{
			KycReference Current = await ReloadAsync(Reference);
			LegalIdentity? Sent = SentApplicationOf(Current);
			bool? PendingOnServer = Sent is null ? null : await IsPendingOnServerAsync(Sent.Id);
			KycWithdrawCheck Check = KycWithdrawRules.CheckAfterConfirmation(
				ConfirmedApplicationId,
				Sent?.Id,
				Sent?.State == IdentityState.Created,
				PendingOnServer,
				StatusOf(Current),
				IsDirectApplication(Current));

			if (Check != KycWithdrawCheck.Withdraw || Sent is null)
			{
				ServiceRef.LogService.LogInformational("KycWithdrawSkippedChanged",
					new KeyValuePair<string, object?>("ConfirmedApplicationId", ConfirmedApplicationId),
					new KeyValuePair<string, object?>("SentApplicationId", Sent?.Id ?? string.Empty),
					new KeyValuePair<string, object?>("PendingOnServer", PendingOnServer?.ToString() ?? "unknown"));
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.KycApplicationChangedWhileConfirming)]);
				return KycWithdrawOutcome.Changed;
			}

			string WithdrawnId = Sent.Id;
			try
			{
				await ObsoleteOrAbandonAsync(WithdrawnId);
			}
			catch (Exception Ex)
			{
				// Neither withdrawn nor remembered for later, so the application may still wait for review.
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertKycNotWithdrawnTitle)]);
				return KycWithdrawOutcome.Failed;
			}

			try
			{
				// The profile held the application when the withdrawal started. The server's own update of the withdrawn
				// application can empty the profile before the call above returns, so only another application in the profile
				// keeps the submission.
				string? ProfileApplicationIdNow = ServiceRef.TagProfile.IdentityApplication?.Id;
				if (KycWithdrawRules.ClearsSubmissionAfterWithdraw(WithdrawnId, ProfileApplicationIdNow))
				{
					if (KycWithdrawRules.SameApplication(ProfileApplicationIdNow, WithdrawnId))
						await ServiceRef.TagProfile.SetIdentityApplication(null, true);

					await ServiceRef.KycService.ClearSubmissionAsync(Reference, true);
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.ClearWithdrawnApplication"));
			}

			return KycWithdrawOutcome.Withdrawn;
		}

		/// <summary>
		/// Obsoletes an application on the server, or remembers it as abandoned when the server can't do it now. The
		/// withdrawal is recorded first (<see cref="KycUserWithdrawals"/>), since the server's update that ends the
		/// application can arrive before its answer, and must not be taken for a rejection by the provider.
		/// </summary>
		/// <param name="IdentityId">The identity identifier of the application.</param>
		/// <returns>A task representing the asynchronous operation.</returns>
		public static async Task ObsoleteOrAbandonAsync(string IdentityId)
		{
			ServiceRef.KycService.UserWithdrawals.Record(IdentityId, DateTime.UtcNow);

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

		/// <summary>
		/// Asks the server if an application still waits for review.
		/// </summary>
		/// <param name="IdentityId">The application's identifier.</param>
		/// <returns>If it waits for review, false when the server no longer has it, or null when the server could not be
		/// asked.</returns>
		private static async Task<bool?> IsPendingOnServerAsync(string IdentityId)
		{
			try
			{
				LegalIdentity Identity = await ServiceRef.XmppService.GetLegalIdentity(IdentityId);
				return Identity.State == IdentityState.Created;
			}
			catch (Waher.Networking.XMPP.StanzaErrors.ItemNotFoundException)
			{
				return false;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		/// <summary>
		/// Reads the saved copy of an application on the phone, which follows the server while a page shows an older copy.
		/// </summary>
		/// <param name="Reference">The page's copy.</param>
		/// <returns>The saved copy, or the page's copy when it can't be read.</returns>
		private static async Task<KycReference> ReloadAsync(KycReference Reference)
		{
			try
			{
				if (!string.IsNullOrEmpty(Reference.ObjectId))
				{
					KycReference? Saved = await Database.TryLoadObject<KycReference>(Reference.ObjectId);
					if (Saved is not null)
						return Saved;
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			return Reference;
		}
	}
}
