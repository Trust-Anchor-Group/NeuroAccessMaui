using System;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Represents the normalized local status of a KYC identity application.
	/// </summary>
	public enum KycApplicationStatusKind
	{
		/// <summary>
		/// No application state is known.
		/// </summary>
		None,

		/// <summary>
		/// A preview identity has been reserved but not submitted.
		/// </summary>
		ReservedPreview,

		/// <summary>
		/// An identity application has been submitted and is awaiting review.
		/// </summary>
		PendingReview,

		/// <summary>
		/// A preview identity has been submitted and is awaiting review.
		/// </summary>
		PreviewPendingReview,

		/// <summary>
		/// A preview identity was rejected before final promotion.
		/// </summary>
		PreviewRejected,

		/// <summary>
		/// The application is creating or waiting for the final approved identity.
		/// </summary>
		Finalizing,

		/// <summary>
		/// The approved preview identity is ready for final identity creation.
		/// </summary>
		FinalizationInProgress,

		/// <summary>
		/// The final identity has been submitted and is awaiting approval.
		/// </summary>
		FinalPendingApproval,

		/// <summary>
		/// The application completed with an approved identity.
		/// </summary>
		Approved,

		/// <summary>
		/// The application was rejected.
		/// </summary>
		Rejected,

		/// <summary>
		/// The application identity was obsoleted.
		/// </summary>
		Obsoleted,

		/// <summary>
		/// The application identity was compromised.
		/// </summary>
		Compromised,

		/// <summary>
		/// The approved identity has expired.
		/// </summary>
		Expired,

		/// <summary>
		/// The application ran out of time: the server removed its preview before it was finished.
		/// </summary>
		RanOutOfTime
	}

	/// <summary>
	/// Contains a normalized interpretation of a local KYC identity application.
	/// </summary>
	public sealed class KycApplicationStatus
	{
		/// <summary>
		/// Gets the normalized status kind.
		/// </summary>
		public KycApplicationStatusKind Kind { get; init; }

		/// <summary>
		/// Gets the active application identity identifier, if known.
		/// </summary>
		public string? ActiveIdentityId { get; init; }

		/// <summary>
		/// Gets the effective server identity state used for application decisions.
		/// </summary>
		public IdentityState? ServerState { get; init; }

		/// <summary>
		/// Gets a value indicating whether the application is waiting for review or approval.
		/// </summary>
		public bool IsPending => this.Kind is KycApplicationStatusKind.PendingReview or
			KycApplicationStatusKind.PreviewPendingReview or
			KycApplicationStatusKind.FinalPendingApproval;

		/// <summary>
		/// Gets a value indicating whether final identity creation or approval is in progress.
		/// </summary>
		public bool IsFinalizing => this.Kind is KycApplicationStatusKind.Finalizing or
			KycApplicationStatusKind.FinalizationInProgress or
			KycApplicationStatusKind.FinalPendingApproval;

		/// <summary>
		/// Gets a value indicating whether the application has an invalid terminal outcome.
		/// </summary>
		public bool IsRejectedOrInvalid => this.Kind is KycApplicationStatusKind.PreviewRejected or
			KycApplicationStatusKind.Rejected or
			KycApplicationStatusKind.Obsoleted or
			KycApplicationStatusKind.Compromised or
			KycApplicationStatusKind.RanOutOfTime;

		/// <summary>
		/// Gets a value indicating whether the application completed with an approved identity.
		/// </summary>
		public bool IsApproved => this.Kind == KycApplicationStatusKind.Approved;
	}

	/// <summary>
	/// Resolves normalized KYC identity application status from local references and profile state.
	/// </summary>
	public static class KycApplicationStatusResolver
	{
		/// <summary>
		/// Resolves the current status for a KYC identity application.
		/// </summary>
		/// <param name="Reference">Latest KYC reference, if available.</param>
		/// <param name="LegalIdentity">Current approved or local legal identity, if available.</param>
		/// <param name="IdentityApplication">Current pending identity application, if available.</param>
		/// <returns>The normalized KYC application status.</returns>
		public static KycApplicationStatus Resolve(
			KycReference? Reference,
			LegalIdentity? LegalIdentity,
			LegalIdentity? IdentityApplication)
		{
			bool IsUnsubmittedReservedPreviewApplication =
				Reference?.IsUnsubmittedReservedPreviewIdentity(IdentityApplication?.Id) == true;
			IdentityState? EffectiveApplicationState = Reference?.GetEffectiveApplicationIdentityState() ??
				(IsUnsubmittedReservedPreviewApplication ? null : IdentityApplication?.State);
			if ((EffectiveApplicationState == IdentityState.Created || EffectiveApplicationState is null) &&
				IsTerminalApplicationReview(Reference))
			{
				EffectiveApplicationState = IdentityState.Rejected;
			}

			KycApplicationStatusKind Kind = ResolveKind(Reference, LegalIdentity, EffectiveApplicationState);
			bool LegalIdentityIsFinalApprovedIdentity = LegalIdentity?.IsApproved() == true &&
				(Reference is null ||
				Reference.IsFinalIdentity(LegalIdentity.Id) ||
				(!Reference.IsPreviewIdentity(LegalIdentity.Id) && Reference.MatchesIdentityId(LegalIdentity.Id)));
			string? ActiveIdentityId = Kind == KycApplicationStatusKind.Approved && LegalIdentityIsFinalApprovedIdentity
				? LegalIdentity.Id
				: Reference?.GetActiveApplicationIdentityId() ??
				(IsUnsubmittedReservedPreviewApplication ? null : IdentityApplication?.Id);

			return new KycApplicationStatus
			{
				Kind = Kind,
				ActiveIdentityId = ActiveIdentityId,
				ServerState = EffectiveApplicationState
			};
		}

		private static KycApplicationStatusKind ResolveKind(
			KycReference? Reference,
			LegalIdentity? LegalIdentity,
			IdentityState? EffectiveApplicationState)
		{
			bool LegalIdentityBelongsToReference = Reference is null ||
				Reference.MatchesIdentityId(LegalIdentity?.Id);
			bool LegalIdentityIsPreviewForReference = LegalIdentityBelongsToReference &&
				Reference?.IsPreviewIdentity(LegalIdentity?.Id) == true &&
				Reference?.IsFinalIdentity(LegalIdentity?.Id) != true;
			LegalIdentity? EffectiveLegalIdentity = LegalIdentityBelongsToReference && !LegalIdentityIsPreviewForReference
				? LegalIdentity
				: null;

			if (EffectiveLegalIdentity is not null && EffectiveLegalIdentity.State == IdentityState.Compromised)
				return KycApplicationStatusKind.Compromised;

			if (EffectiveLegalIdentity is not null && EffectiveLegalIdentity.State == IdentityState.Obsoleted)
				return KycApplicationStatusKind.Obsoleted;

			if (EffectiveLegalIdentity?.State == IdentityState.Approved && EffectiveLegalIdentity.To < DateTime.Now)
				return KycApplicationStatusKind.Expired;

			if (EffectiveLegalIdentity?.IsApproved() == true)
				return KycApplicationStatusKind.Approved;

			if (Reference is not null &&
				(Reference.IdentityStage == KycIdentityApplicationStage.ReservedPreview ||
				Reference.IdentityStage == KycIdentityApplicationStage.None) &&
				!string.IsNullOrWhiteSpace(Reference.ReservedPreviewIdentityId) &&
				string.IsNullOrWhiteSpace(Reference.PreviewIdentityId) &&
				string.IsNullOrWhiteSpace(Reference.FinalIdentityId))
			{
				return KycApplicationStatusKind.ReservedPreview;
			}

			if (Reference is not null)
			{
				switch (Reference.IdentityStage)
				{
					case KycIdentityApplicationStage.ReservedPreview:
						return KycApplicationStatusKind.ReservedPreview;

					case KycIdentityApplicationStage.FinalizationInProgress:
						return EffectiveApplicationState switch
						{
							IdentityState.Rejected => KycApplicationStatusKind.Rejected,
							IdentityState.Compromised => KycApplicationStatusKind.Compromised,
							IdentityState.Obsoleted => KycApplicationStatusKind.Obsoleted,
							_ => KycApplicationStatusKind.FinalizationInProgress
						};

					case KycIdentityApplicationStage.FinalPendingApproval:
						return EffectiveApplicationState switch
						{
							IdentityState.Approved => KycApplicationStatusKind.Approved,
							IdentityState.Rejected => KycApplicationStatusKind.Rejected,
							IdentityState.Compromised => KycApplicationStatusKind.Compromised,
							IdentityState.Obsoleted => KycApplicationStatusKind.Obsoleted,
							// The automatic check of the final application left details open, so a person reviews it: it waits
							// for review, as an application sent without a preview does, rather than being finished.
							_ when IdCardStateMapper.FinalWaitsForReview(Reference.ApplicationReview, Reference.FinalIdentityId) =>
								KycApplicationStatusKind.PendingReview,
							_ => KycApplicationStatusKind.FinalPendingApproval
						};

					case KycIdentityApplicationStage.Completed:
						return KycApplicationStatusKind.Approved;

					case KycIdentityApplicationStage.PreviewPendingReview:
						return EffectiveApplicationState switch
						{
							IdentityState.Approved => KycApplicationStatusKind.FinalizationInProgress,
							IdentityState.Rejected => KycApplicationStatusKind.PreviewRejected,
							IdentityState.Compromised => KycApplicationStatusKind.Compromised,
							// The user never obsoletes a waiting preview, so the server removed it before it was finished.
							IdentityState.Obsoleted => KycApplicationStatusKind.RanOutOfTime,
							_ => KycApplicationStatusKind.PreviewPendingReview
						};
				}
			}

			return ResolveSubmittedKind(EffectiveApplicationState, KycApplicationStatusKind.None);
		}

		private static KycApplicationStatusKind ResolveSubmittedKind(IdentityState? EffectiveApplicationState, KycApplicationStatusKind DefaultKind)
		{
			return EffectiveApplicationState switch
			{
				IdentityState.Created => DefaultKind == KycApplicationStatusKind.None ? KycApplicationStatusKind.PendingReview : DefaultKind,
				IdentityState.Rejected => KycApplicationStatusKind.Rejected,
				IdentityState.Approved => KycApplicationStatusKind.Approved,
				IdentityState.Obsoleted => KycApplicationStatusKind.Obsoleted,
				IdentityState.Compromised => KycApplicationStatusKind.Compromised,
				_ => DefaultKind
			};
		}

		/// <summary>
		/// Checks if the review stored with an application turns it down: the review is for that application, and it lists
		/// details or photos that must be changed, or reports a mistake in what the user sent. A review that leaves details
		/// open, or that reports a service or server error, never does, whatever its code says. A review service that could
		/// not confirm the user is never stored as the application's review.
		/// </summary>
		/// <param name="Reference">The application on the phone, if any.</param>
		/// <returns>If the review turns the application down.</returns>
		private static bool IsTerminalApplicationReview(KycReference? Reference)
		{
			if (Reference is null)
				return false;

			ApplicationReview? Review = Reference.ApplicationReview;
			return IdCardStateMapper.IsInvalid(Review) && IdCardStateMapper.IsFor(Review, Reference.GetActiveApplicationIdentityId());
		}
	}
}
