using NeuroAccessMaui.Services.Kyc;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// What the user's ID card shows at one moment: its state, the facts the card puts in words, and the facts about the
	/// latest application for a Personal ID, which shows as a row under the card. Made by <see cref="IIdCardService"/>.
	/// </summary>
	public sealed class IdCard
	{
		/// <summary>
		/// The card's state, from the identity in use.
		/// </summary>
		public IdCardState State { get; init; }

		/// <summary>
		/// The stable key of <see cref="State"/>, from <see cref="IdCardStateMapper.KeyOf"/>.
		/// </summary>
		public string StateKey => IdCardStateMapper.KeyOf(this.State);

		/// <summary>
		/// The identity the app uses for the user, if any.
		/// </summary>
		public LegalIdentity? Identity { get; init; }

		/// <summary>
		/// The latest application for a Personal ID, if any.
		/// </summary>
		public KycReference? Reference { get; init; }

		/// <summary>
		/// Where the latest application is.
		/// </summary>
		public IdCardApplicationStage ApplicationStage { get; init; }

		/// <summary>
		/// The facts about the latest application that decide the row under the card (<see cref="IdApplicationRowMapper"/>).
		/// Whether the user has opened an application that was not approved is not known here, and is left false.
		/// </summary>
		public IdApplicationFacts Application { get; init; } = IdApplicationFacts.None;

		/// <summary>
		/// The identifier of the latest application, the identity it was sent as, or else the application's identifier on the
		/// phone. It keys what the phone remembers about the application. Null when there is no application.
		/// </summary>
		public string? ApplicationId { get; init; }

		/// <summary>
		/// The user's full name from the identity in use, or null for the basic ID, which has no name.
		/// </summary>
		public string? FullName { get; init; }

		/// <summary>
		/// The last moment the identity in use is valid, in UTC, or null if it is not known. Show it in local time.
		/// </summary>
		public DateTime? ValidTo { get; init; }

		/// <summary>
		/// The days on the user's calendar left until <see cref="ValidTo"/>, or null if it is not known.
		/// </summary>
		public int? DaysLeft { get; init; }

		/// <summary>
		/// If the identity in use can be shown: it is approved and has not expired.
		/// </summary>
		public bool CanShowId { get; init; }

		/// <summary>
		/// How many people have confirmed the details of the current application.
		/// </summary>
		public int ConfirmedPeerReviews { get; init; }

		/// <summary>
		/// The reviewer's message about the latest application, or null if there is none.
		/// </summary>
		public string? ReviewMessage { get; init; }

		/// <summary>
		/// If the account or the PIN is missing, so the user must finish signing up before applying for an ID.
		/// </summary>
		public bool NeedsOnboarding { get; init; }
	}
}
