using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;

namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// Decides what happens when the user stops using a Personal ID or reports an ID as misused: which ID the user goes back
	/// to, and which parts of a running application are withdrawn, and what the sheet that asks first says about it.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it. The rules shared with the services, such as what makes an ID a
	/// Personal ID, are in <see cref="OwnIdRules"/>.
	/// </para>
	/// <para>
	/// The server keeps every approved ID of an account approved, and takes the newest approved ID that is valid now as the
	/// account's ID. A Personal ID is made with the phone's signing keys, the same keys as the basic ID from sign up, so the
	/// basic ID can be used again once the Personal ID stops.
	/// </para>
	/// </remarks>
	public static class OwnIdLifecycleRules
	{
		/// <summary>
		/// Gets the IDs the user may go back to after stopping a Personal ID, newest first: the user's IDs that are approved
		/// and valid now, by the state and dates of each copy itself, but not the one stopped. A number that comes more than
		/// once in the list is left out, as neither copy can be trusted. The first of them is the ID the server takes as the
		/// account's ID once the Personal ID has stopped.
		/// </summary>
		/// <typeparam name="T">The type of the listed copies.</typeparam>
		/// <param name="Identities">The user's IDs, as the server lists them.</param>
		/// <param name="FactsOf">Reads the facts of one copy from that very copy.</param>
		/// <param name="StoppedId">The number of the Personal ID that is stopped.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>The copies, newest first, each the very object it was listed as. None when the user confirms the phone
		/// number and email address again to get a new basic ID.</returns>
		public static IReadOnlyList<T> FallbackCandidates<T>(IEnumerable<T?> Identities, Func<T, OwnIdFacts> FactsOf, string? StoppedId,
			DateTime NowUtc)
			where T : class
		{
			ArgumentNullException.ThrowIfNull(Identities);
			ArgumentNullException.ThrowIfNull(FactsOf);

			List<(T Item, OwnIdFacts Facts)> Listed = [];

			foreach (T? Item in Identities)
			{
				if (Item is not null)
					Listed.Add((Item, FactsOf(Item)));
			}

			IReadOnlySet<string> Duplicates = OwnIdRules.DuplicateIds(Listed.Select(Pair => Pair.Facts.Id));
			List<(T Item, OwnIdFacts Facts)> Candidates = [];

			foreach ((T Item, OwnIdFacts Facts) in Listed)
			{
				if (string.IsNullOrWhiteSpace(Facts.Id) || Duplicates.Contains(Facts.Id.Trim()) || OwnIdRules.SameId(Facts.Id, StoppedId))
					continue;

				if (IdCheckRules.IsCurrent(Facts.Status == IdCardIdentityStatus.Approved, Facts.ValidFromUtc, Facts.ValidToUtc, NowUtc))
					Candidates.Add((Item, Facts));
			}

			return Candidates.OrderByDescending(Pair => Pair.Facts.Created).Select(Pair => Pair.Item).ToList();
		}

		/// <summary>
		/// Gets what the check of an ID the user may go back to found. The list of IDs comes in an answer that is matched by
		/// its number alone, so an ID is usable only when it holds the user's own address, its signatures check out with its
		/// provider now, the copy itself is approved and valid now, and the phone can sign with it. An ID whose signatures could
		/// not be checked, or which the phone can't sign with although it is the user's own and valid now, is not known to be
		/// usable or not: it may be the ID the server uses, so nothing is changed.
		/// </summary>
		/// <param name="IsOwnAddress">If the ID holds the user's own chat address.</param>
		/// <param name="Signatures">What the check of the ID's signatures found.</param>
		/// <param name="IsCurrent">If the copy that was checked is approved and valid now, by its own state and dates.</param>
		/// <param name="HasUsableKey">If the phone can sign with the ID.</param>
		/// <returns>What the check found.</returns>
		public static FallbackCheck CheckOf(bool IsOwnAddress, IdCheck Signatures, bool IsCurrent, bool HasUsableKey)
		{
			if (!IsOwnAddress)
				return FallbackCheck.Refused;

			if (Signatures == IdCheck.NotAuthentic)
				return FallbackCheck.Refused;

			if (Signatures != IdCheck.Checked)
				return FallbackCheck.Unknown;

			if (!IsCurrent)
				return FallbackCheck.Refused;

			return HasUsableKey ? FallbackCheck.Usable : FallbackCheck.Unknown;
		}

		/// <summary>
		/// Gets if the search for an ID to go back to stops at an ID: one that is usable is taken, and one that is not known to
		/// be usable stops the search, since it may be the ID the server uses. Only an ID refused for a real reason lets the
		/// search go on to the next older one.
		/// </summary>
		/// <param name="Check">What the check of the ID found.</param>
		/// <returns>If the search stops there.</returns>
		public static bool StopsAt(FallbackCheck Check)
		{
			return Check != FallbackCheck.Refused;
		}

		/// <summary>
		/// Decides the ID the user goes back to after stopping a Personal ID, from the checks of the IDs from
		/// <see cref="FallbackCandidates{T}"/>, newest first: the first usable one, unless an ID before it is not known to be
		/// usable.
		/// </summary>
		/// <param name="ChecksNewestFirst">What the check of each ID found, in the order of <see cref="FallbackCandidates{T}"/>.
		/// The checks may end at the first one where <see cref="StopsAt"/> holds.</param>
		/// <returns>The outcome, and the place of the ID it is about in the list, or -1 when there is none. When the outcome is
		/// <see cref="FallbackOutcome.Unknown"/>, nothing is changed and the user tries again.</returns>
		public static (FallbackOutcome Outcome, int Index) FallbackFrom(IEnumerable<FallbackCheck> ChecksNewestFirst)
		{
			ArgumentNullException.ThrowIfNull(ChecksNewestFirst);

			int Index = 0;

			foreach (FallbackCheck Check in ChecksNewestFirst)
			{
				if (Check == FallbackCheck.Usable)
					return (FallbackOutcome.Usable, Index);

				if (Check == FallbackCheck.Unknown)
					return (FallbackOutcome.Unknown, Index);

				Index++;
			}

			return (FallbackOutcome.None, -1);
		}

		/// <summary>
		/// Gets if the copy of the ID to go back to, read again from its provider right before the phone takes it into use, may
		/// be used: it is the provider's own copy of that ID with signatures that check out, it holds the user's address, and it
		/// is approved and valid now.
		/// </summary>
		/// <param name="IsProviderCopy">If the provider gave a copy of that very ID whose signatures check out.</param>
		/// <param name="IsOwnAddress">If the copy holds the user's own chat address.</param>
		/// <param name="IsApproved">If the copy is approved.</param>
		/// <param name="ValidFromUtc">The copy's first valid moment, in UTC.</param>
		/// <param name="ValidToUtc">The copy's last valid moment, in UTC.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>If the copy is taken into use. Otherwise the user confirms the phone number and email address to get a new
		/// basic ID.</returns>
		public static bool AcceptsFreshFallback(bool IsProviderCopy, bool IsOwnAddress, bool IsApproved, DateTime ValidFromUtc,
			DateTime ValidToUtc, DateTime NowUtc)
		{
			return IsProviderCopy && IsOwnAddress && IdCheckRules.IsCurrent(IsApproved, ValidFromUtc, ValidToUtc, NowUtc);
		}

		/// <summary>
		/// Gets what reading the ID to go back to again from its provider found. An answer that the ID is gone, or a copy of
		/// that ID that says it has ended or expired, is refused, also when its signatures could not be checked, since refusing
		/// only leads to a new basic ID. An authentic copy is taken into use when <see cref="AcceptsFreshFallback"/> holds and
		/// refused otherwise. No answer, a copy of another ID, and a current copy whose signatures could not be checked or don't
		/// check out, are answers that could not be relied on, so the ID was not read.
		/// </summary>
		/// <param name="Answered">If the provider answered in time.</param>
		/// <param name="IsGone">If the answer was that the provider has no such ID, or does not let the user see it.</param>
		/// <param name="IsProviderCopy">If the answer is a copy of that very ID, whose number and address are its provider's.</param>
		/// <param name="Signatures">What the check of the copy's signatures found.</param>
		/// <param name="IsOwnAddress">If the copy holds the user's own chat address.</param>
		/// <param name="IsApproved">If the copy is approved.</param>
		/// <param name="ValidFromUtc">The copy's first valid moment, in UTC.</param>
		/// <param name="ValidToUtc">The copy's last valid moment, in UTC.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>What the read found.</returns>
		public static FreshFallbackRead FreshReadOf(bool Answered, bool IsGone, bool IsProviderCopy, IdCheck Signatures,
			bool IsOwnAddress, bool IsApproved, DateTime ValidFromUtc, DateTime ValidToUtc, DateTime NowUtc)
		{
			if (!Answered)
				return FreshFallbackRead.NotRead;

			if (IsGone)
				return FreshFallbackRead.Refused;

			if (!IsProviderCopy)
				return FreshFallbackRead.NotRead;

			// A copy of that ID that says it has ended or expired is refused even when its signatures could not be checked, as
			// that only leads to a new basic ID.
			if (!IdCheckRules.IsCurrent(IsApproved, ValidFromUtc, ValidToUtc, NowUtc))
				return FreshFallbackRead.Refused;

			if (Signatures != IdCheck.Checked)
				return FreshFallbackRead.NotRead;

			return AcceptsFreshFallback(true, IsOwnAddress, IsApproved, ValidFromUtc, ValidToUtc, NowUtc)
				? FreshFallbackRead.Usable
				: FreshFallbackRead.Refused;
		}

		/// <summary>
		/// Gets the parts of the user's latest application that the server holds and that are withdrawn: the application the
		/// profile holds when it was sent and waits for a decision, and the preview ID reserved for an application that is not
		/// sent yet. The ID the user has now is never one of them.
		/// </summary>
		/// <param name="InUseId">The number of the ID the user has now, if any.</param>
		/// <param name="ApplicationId">The number of the application the profile holds, if any.</param>
		/// <param name="ApplicationIsPending">If the application the profile holds waits for a decision.</param>
		/// <param name="ReservedId">The number of the preview ID reserved for the latest application, if any.</param>
		/// <param name="ReservationIsUnsent">If the reserved preview ID was never sent for review.</param>
		/// <returns>What is withdrawn.</returns>
		public static RunningApplication RunningApplicationOf(string? InUseId, string? ApplicationId, bool ApplicationIsPending,
			string? ReservedId, bool ReservationIsUnsent)
		{
			string? Reserved = ReservationIsUnsent && !string.IsNullOrWhiteSpace(ReservedId) && !OwnIdRules.SameId(ReservedId, InUseId)
				? ReservedId.Trim()
				: null;

			string? Sent = ApplicationIsPending && !string.IsNullOrWhiteSpace(ApplicationId) && !OwnIdRules.SameId(ApplicationId, InUseId) &&
				!OwnIdRules.SameId(ApplicationId, Reserved)
				? ApplicationId.Trim()
				: null;

			return Sent is null && Reserved is null ? RunningApplication.None : new RunningApplication(Sent, Reserved);
		}

		/// <summary>
		/// Gets what the sheet that asks before the user stops using a Personal ID says about the new application. Only a sent
		/// application that waits for a decision is named, in the words of the row on Home. An application that is not sent
		/// yet stays on the phone with what the user entered, so the sheet says nothing about it.
		/// </summary>
		/// <param name="Running">What of the application is withdrawn, from <see cref="RunningApplicationOf"/>.</param>
		/// <param name="Row">The state of the application's row on Home.</param>
		/// <returns>What the sheet says.</returns>
		public static StopApplicationNote NoteFor(RunningApplication Running, IdApplicationRowState Row)
		{
			ArgumentNullException.ThrowIfNull(Running);

			if (Running.SentId is null)
				return StopApplicationNote.None;

			return Row switch
			{
				IdApplicationRowState.InReview => StopApplicationNote.InReview,
				IdApplicationRowState.Checking => StopApplicationNote.Checking,
				_ => StopApplicationNote.Other
			};
		}
	}
}
