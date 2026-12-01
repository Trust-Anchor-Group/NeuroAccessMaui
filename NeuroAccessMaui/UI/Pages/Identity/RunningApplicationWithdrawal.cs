using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.UI.Pages.Kyc;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// Withdraws what the server holds of the user's latest application for a Personal ID, when the user stops using a
	/// Personal ID or reports an ID as misused: the sent application that waits for a decision, and a preview ID reserved for
	/// an application that is not sent yet. What the user entered stays on the phone, as after any withdrawal, so the user
	/// can apply again later.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Each part is obsoleted on the server through <see cref="KycApplicationWithdrawal.ObsoleteOrAbandonAsync"/>, which first
	/// records the withdrawal as the user's own, so the server's update is not taken for a rejection, and remembers the part
	/// as abandoned when the server can't be reached, so it is never taken up again and is obsoleted once the app connects.
	/// Withdrawing therefore never stops the act it is part of.
	/// </para>
	/// <para>
	/// A preview ID that was approved and waits for its final application is not withdrawn: the final application is made
	/// by the preview promotion, and is withdrawn here once it is sent.
	/// </para>
	/// </remarks>
	internal static class RunningApplicationWithdrawal
	{
		/// <summary>
		/// Finds what of the user's latest application runs on the server.
		/// </summary>
		/// <param name="Card">The user's ID card, with the latest application on the phone, if it could be read.</param>
		/// <returns>What is withdrawn.</returns>
		public static RunningApplication Find(IdCard? Card)
		{
			LegalIdentity? Application = ServiceRef.TagProfile.IdentityApplication;
			KycReference? Reference = Card?.Reference;
			string? ReservedId = Reference?.ReservedPreviewIdentityId;

			return OwnIdLifecycleRules.RunningApplicationOf(
				ServiceRef.TagProfile.LegalIdentity?.Id,
				Application?.Id,
				Application?.State == IdentityState.Created,
				ReservedId,
				Reference?.IsUnsubmittedReservedPreviewIdentity(ReservedId) == true);
		}

		/// <summary>
		/// Withdraws what of the user's latest application runs on the server, and clears it from the profile and the
		/// application on the phone. A part that fails is logged, and never stops the caller.
		/// </summary>
		/// <param name="Running">What is withdrawn, from <see cref="Find"/>.</param>
		/// <param name="Reference">The latest application on the phone, if any.</param>
		/// <returns>A task that completes when everything is withdrawn, or remembered to be withdrawn later.</returns>
		public static async Task WithdrawAsync(RunningApplication Running, KycReference? Reference)
		{
			ArgumentNullException.ThrowIfNull(Running);

			if (Running.ReservedId is string ReservedId)
				await WithdrawReservationAsync(ReservedId, Reference);

			if (Running.SentId is string SentId)
				await WithdrawSentAsync(SentId, Reference);
		}

		/// <summary>
		/// Withdraws a preview ID reserved for an application that is not sent. The reservation is forgotten first, under the
		/// KYC service's lock, so an update that arrives while it is obsoleted no longer matches the application.
		/// </summary>
		/// <param name="ReservedId">The reserved preview ID's number.</param>
		/// <param name="Reference">The latest application on the phone, if any.</param>
		/// <returns>A task that completes when the reservation is withdrawn, or remembered to be withdrawn later.</returns>
		private static async Task WithdrawReservationAsync(string ReservedId, KycReference? Reference)
		{
			try
			{
				if (Reference is not null)
					await ServiceRef.KycService.ForgetReservedPreviewIdentityAsync(Reference, ReservedId);

				if (KycWithdrawRules.SameApplication(ServiceRef.TagProfile.IdentityApplication?.Id, ReservedId))
					await ServiceRef.TagProfile.SetIdentityApplication(null, true);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex,
					new KeyValuePair<string, object?>("Operation", "Identity.ForgetReservation"),
					new KeyValuePair<string, object?>("IdentityId", ReservedId));
			}

			try
			{
				await KycApplicationWithdrawal.ObsoleteOrAbandonAsync(ReservedId);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex,
					new KeyValuePair<string, object?>("Operation", "Identity.WithdrawReservation"),
					new KeyValuePair<string, object?>("IdentityId", ReservedId));
			}
		}

		/// <summary>
		/// Withdraws a sent application that waits for a decision, and clears it from the profile and from the application on
		/// the phone, as the user's own withdrawal does, keeping the scanned document.
		/// </summary>
		/// <param name="SentId">The sent application's number.</param>
		/// <param name="Reference">The latest application on the phone, if any.</param>
		/// <returns>A task that completes when the application is withdrawn, or remembered to be withdrawn later.</returns>
		private static async Task WithdrawSentAsync(string SentId, KycReference? Reference)
		{
			try
			{
				await KycApplicationWithdrawal.ObsoleteOrAbandonAsync(SentId);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex,
					new KeyValuePair<string, object?>("Operation", "Identity.WithdrawApplication"),
					new KeyValuePair<string, object?>("IdentityId", SentId));
			}

			try
			{
				// The server's own update of the withdrawn application can empty the profile first, so only another application
				// in the profile keeps the submission.
				string? ProfileApplicationIdNow = ServiceRef.TagProfile.IdentityApplication?.Id;
				if (!KycWithdrawRules.ClearsSubmissionAfterWithdraw(SentId, ProfileApplicationIdNow))
					return;

				if (KycWithdrawRules.SameApplication(ProfileApplicationIdNow, SentId))
					await ServiceRef.TagProfile.SetIdentityApplication(null, true);

				if (Reference is not null && Reference.MatchesIdentityId(SentId))
					await ServiceRef.KycService.ClearSubmissionAsync(Reference, true);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex,
					new KeyValuePair<string, object?>("Operation", "Identity.ClearWithdrawnApplication"),
					new KeyValuePair<string, object?>("IdentityId", SentId));
			}
		}
	}
}
