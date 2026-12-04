using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Kyc;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// Works out the user's ID card from the profile's identity, and the row under it from the profile's identity
	/// application and the latest stored application for a Personal ID. The decisions are made by
	/// <see cref="IdCardStateMapper"/> and <see cref="IdApplicationRowMapper"/>; this service only reads the facts.
	/// </summary>
	public sealed class IdCardService : IIdCardService
	{
		/// <inheritdoc/>
		public async Task<IdCard> GetAsync()
		{
			IdentityApplicationGateDecision Decision = await ServiceRef.IdentityApplicationGateService.EvaluateAsync();
			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			KycReference? Reference = Decision.Reference;

			// The application is judged on its own, without the identity in use, so an approved basic ID is not taken for an
			// approved application.
			KycApplicationStatus Application = KycApplicationStatusResolver.Resolve(Reference, null, ServiceRef.TagProfile.IdentityApplication);
			// An application sent without a preview is still being checked while the KYC service calls it final.
			bool IsDirectApplication = Reference is not null && string.IsNullOrWhiteSpace(Reference.PreviewIdentityId) &&
				string.IsNullOrWhiteSpace(Reference.ReservedPreviewIdentityId) &&
				string.IsNullOrWhiteSpace(ServiceRef.TagProfile.IdentityApplication?[Constants.XmppProperties.Preview]);
			IdCardApplicationStatus Status = IdCardStateMapper.StatusOfDirect(IdCardStateMapper.StatusFromName(Application.Kind.ToString()),
				IsDirectApplication);
			bool NeverSent = Reference is not null && IdCardStateMapper.IsUnsent(Reference.IdentityStage != KycIdentityApplicationStage.None,
				Reference.CreatedIdentityId, Reference.PreviewIdentityId, Reference.FinalIdentityId);
			IdCardApplicationStage Stage = IdCardStateMapper.StageOf(Status, NeverSent);
			string? FullName = FullNameOf(Identity);
			DateTime Now = DateTime.UtcNow;
			ApplicationReview? Review = Reference?.ApplicationReview;
			string? InUseId = Identity?.Id;

			IdCardFacts Facts = new()
			{
				IdentityStatus = StatusOf(Identity),
				IdentityHasName = FullName is not null,
				IdentityValidTo = ValidToOf(Identity),
				Now = Now,
				LocalOffset = TimeZoneInfo.Local.GetUtcOffset(Now)
			};

			IdApplicationFacts ApplicationFacts = new()
			{
				Stage = Stage,
				ReviewAsksForChanges = IdCardStateMapper.AsksForChanges(Review),
				ReviewLeavesDetailsOpen = IdCardStateMapper.LeavesDetailsOpen(Review) &&
					IdCardStateMapper.IsFor(Review, Application.ActiveIdentityId),
				ConfirmedPeerReviews = ServiceRef.TagProfile.NrReviews,
				IsIdentityInUse = IdApplicationRowMapper.IsIdentityInUse(InUseId, Reference?.MatchesIdentityId(InUseId) == true,
					Application.ActiveIdentityId)
			};

			return new IdCard
			{
				State = IdCardStateMapper.Map(Facts),
				Identity = Identity,
				Reference = Reference,
				ApplicationStage = Stage,
				Application = ApplicationFacts,
				ApplicationId = ApplicationIdOf(Application.ActiveIdentityId, Reference),
				FullName = FullName,
				ValidTo = Facts.IdentityValidTo,
				DaysLeft = IdCardStateMapper.DaysLeft(Facts),
				CanShowId = IdCardStateMapper.IsUsable(Facts),
				ConfirmedPeerReviews = ApplicationFacts.ConfirmedPeerReviews,
				ReviewMessage = IdCardStateMapper.MessageOf(Review),
				NeedsOnboarding = Decision.Route == IdentityApplicationRoute.NeedsOnboarding
			};
		}

		/// <summary>
		/// Gets the identifier of the latest application: the identity it was sent as, or else its identifier on the phone.
		/// </summary>
		/// <param name="ActiveIdentityId">The identity the application was sent as, if known.</param>
		/// <param name="Reference">The application on the phone, if any.</param>
		/// <returns>The identifier, or null when there is no application.</returns>
		private static string? ApplicationIdOf(string? ActiveIdentityId, KycReference? Reference)
		{
			if (!string.IsNullOrWhiteSpace(ActiveIdentityId))
				return ActiveIdentityId.Trim();

			if (Reference is null || string.IsNullOrWhiteSpace(Reference.ObjectId))
				return null;

			return Reference.ObjectId;
		}

		/// <summary>
		/// Gets the ID card's view of an identity's state.
		/// </summary>
		/// <param name="Identity">The identity, if any.</param>
		/// <returns>The state.</returns>
		private static IdCardIdentityStatus StatusOf(LegalIdentity? Identity)
		{
			if (Identity is null)
				return IdCardIdentityStatus.None;

			return Identity.State switch
			{
				IdentityState.Created => IdCardIdentityStatus.Created,
				IdentityState.Approved => IdCardIdentityStatus.Approved,
				IdentityState.Rejected => IdCardIdentityStatus.Rejected,
				IdentityState.Obsoleted => IdCardIdentityStatus.Obsoleted,
				IdentityState.Compromised => IdCardIdentityStatus.Compromised,
				_ => IdCardIdentityStatus.None
			};
		}

		/// <summary>
		/// Gets the full name in an identity: its full name, or its first, middle and last names. A Personal ID has a name, and
		/// the basic ID from sign up has none.
		/// </summary>
		/// <param name="Identity">The identity, if any.</param>
		/// <returns>The name, or null if the identity has none.</returns>
		private static string? FullNameOf(LegalIdentity? Identity)
		{
			if (Identity?.Properties is null)
				return null;

			// Names are shown with capitals where names have them, also when the ID holds them in capitals, as a passport does.
			string? FullName = Identity[Constants.XmppProperties.FullName];
			if (!string.IsNullOrWhiteSpace(FullName))
				return PersonName.Capitalize(FullName);

			string? FirstName = Identity[Constants.XmppProperties.FirstName];
			string? LastNames = Identity[Constants.XmppProperties.LastNames];
			if (string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(LastNames))
				return null;

			return PersonName.Full(FirstName, Identity[Constants.XmppProperties.MiddleNames], LastNames);
		}

		/// <summary>
		/// Gets the last moment an identity is valid, in UTC.
		/// </summary>
		/// <param name="Identity">The identity, if any.</param>
		/// <returns>The moment, or null if there is no identity or it has no end.</returns>
		private static DateTime? ValidToOf(LegalIdentity? Identity)
		{
			if (Identity is null || Identity.To == DateTime.MinValue || Identity.To == DateTime.MaxValue)
				return null;

			return IdCardStateMapper.ToUtc(Identity.To);
		}
	}
}
