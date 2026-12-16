using System;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Kyc;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Decides when an application for a Personal ID may be withdrawn: the one guard that the status page and the form's
	/// "remove and send again" both use, the check that runs again after the user has confirmed with the PIN, and whether the
	/// submission on the phone is cleared afterwards.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Only a sent application that waits for review can be withdrawn, and only while the profile holds it as it was sent.
	/// Once the provider has approved it and the ID is being made, it can no longer be withdrawn, since that would throw
	/// away an approved application while the ID is finished.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycWithdrawRules
	{
		/// <summary>
		/// Gets if an application was sent directly, without a preview. The KYC service records such an application as a
		/// final application waiting for approval while the provider still checks it. An application with a preview, a
		/// reserved preview, or a link to a preview, is never direct: its final application is the ID being made.
		/// </summary>
		/// <param name="PreviewIdentityId">The preview the application sent, if any.</param>
		/// <param name="ReservedPreviewIdentityId">The preview reserved for the application, if any.</param>
		/// <param name="PreviewLink">The <c>PREVIEW</c> property of the sent application, which links a final application
		/// to its preview, if any.</param>
		/// <returns>If the application was sent directly.</returns>
		public static bool IsDirectApplication(string? PreviewIdentityId, string? ReservedPreviewIdentityId, string? PreviewLink)
		{
			return string.IsNullOrWhiteSpace(PreviewIdentityId) &&
				string.IsNullOrWhiteSpace(ReservedPreviewIdentityId) &&
				string.IsNullOrWhiteSpace(PreviewLink);
		}

		/// <summary>
		/// Gets if an application may be withdrawn now.
		/// </summary>
		/// <param name="Status">The application's status, as the KYC service resolves it.</param>
		/// <param name="IsDirectApplication">If the application was sent without a preview, see
		/// <see cref="IsDirectApplication(string, string, string)"/>.</param>
		/// <param name="SentApplicationId">The identifier of the application the profile holds, when it is the one shown,
		/// or null when the profile holds none or another one.</param>
		/// <returns>If the application may be withdrawn.</returns>
		public static bool MayWithdraw(KycApplicationStatusKind Status, bool IsDirectApplication, string? SentApplicationId)
		{
			return KycStatusRules.CanWithdraw(
				IdCardStateMapper.StatusOfDirect(Status, IsDirectApplication),
				!string.IsNullOrWhiteSpace(SentApplicationId));
		}

		/// <summary>
		/// Checks an application again after the user has confirmed withdrawing it: it must be the same application, and
		/// still waiting for review, both as the phone has it and, when the server could be asked, as the server has it.
		/// </summary>
		/// <param name="ConfirmedApplicationId">The identifier of the application the user confirmed withdrawing, as the
		/// page showed it.</param>
		/// <param name="SentApplicationId">The identifier of the application the profile holds now, when it is the one shown,
		/// or null when the profile holds none or another one.</param>
		/// <param name="SentIsPending">If the application the profile holds is in the state waiting for review.</param>
		/// <param name="PendingOnServer">If the server has the application waiting for review, or null when the server
		/// could not be asked.</param>
		/// <param name="Status">The application's status now.</param>
		/// <param name="IsDirectApplication">If the application was sent without a preview.</param>
		/// <returns>If the application is withdrawn, or nothing is done.</returns>
		public static KycWithdrawCheck CheckAfterConfirmation(string? ConfirmedApplicationId, string? SentApplicationId, bool SentIsPending,
			bool? PendingOnServer, KycApplicationStatusKind Status, bool IsDirectApplication)
		{
			if (string.IsNullOrWhiteSpace(ConfirmedApplicationId) ||
				!SameApplication(ConfirmedApplicationId, SentApplicationId) ||
				!SentIsPending ||
				PendingOnServer == false)
			{
				return KycWithdrawCheck.Changed;
			}

			return MayWithdraw(Status, IsDirectApplication, SentApplicationId) ? KycWithdrawCheck.Withdraw : KycWithdrawCheck.Changed;
		}

		/// <summary>
		/// Gets if the submission on the phone is cleared after an application was withdrawn. The profile held the withdrawn
		/// application when the withdrawal started, so the submission is cleared unless the profile now holds another
		/// application, sent meanwhile, which must not be lost. A profile that was emptied meanwhile, for example by the
		/// server's own update of the withdrawn application, still clears it.
		/// </summary>
		/// <param name="WithdrawnApplicationId">The identifier of the application that was withdrawn.</param>
		/// <param name="ProfileApplicationIdNow">The identifier of the application the profile holds after the withdrawal,
		/// if any.</param>
		/// <returns>If the submission is cleared.</returns>
		public static bool ClearsSubmissionAfterWithdraw(string? WithdrawnApplicationId, string? ProfileApplicationIdNow)
		{
			if (string.IsNullOrWhiteSpace(WithdrawnApplicationId))
				return false;

			return string.IsNullOrWhiteSpace(ProfileApplicationIdNow) || SameApplication(WithdrawnApplicationId, ProfileApplicationIdNow);
		}

		/// <summary>
		/// Gets if two application identifiers name the same application. Identifiers are compared without regard to case.
		/// </summary>
		/// <param name="First">An identifier.</param>
		/// <param name="Second">Another identifier.</param>
		/// <returns>If both are given and name the same application.</returns>
		public static bool SameApplication(string? First, string? Second)
		{
			if (string.IsNullOrWhiteSpace(First) || string.IsNullOrWhiteSpace(Second))
				return false;

			return string.Equals(First.Trim(), Second.Trim(), StringComparison.OrdinalIgnoreCase);
		}
	}
}
