using NeuroAccessMaui.Services.Identity.Card;

namespace NeuroAccessMaui.Services.Identity
{
	/// <summary>
	/// Decides what a pass of <see cref="BurnedKeyBlocking"/> does with a burned key: which listed copies it checks and
	/// trusts, which IDs it blocks, when one block counts as done, when a key is let go, and when the phone still signs with a
	/// burned key.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// <para>
	/// The list of the user's IDs comes in an answer that is matched by its number alone, and the server's errors are not
	/// signed, so either may be forged or old. Nothing is acted on for a key until a list shows its reported ID reported, in
	/// a copy that can be trusted. A listed ID is only acted on when its copy can be trusted, and never when the phone keeps
	/// it as an application, or keeps its own copy of it signed with another key. A key is only let go on the
	/// evidence of a list read after the blocks (<see cref="MayDrop"/>): it shows the reported ID reported, every ID ever seen
	/// with the key ended, nothing left to block, and no copy that matters it could not check; and the key has been kept for at
	/// least <see cref="MinimumKeep"/>, so an ID left out of the first lists is still found. An answer to a block, such as an
	/// error that the ID is gone, never lets a key go by itself. A key whose report never reached the server is let go once
	/// it has been kept that long and a trusted list still shows the ID not reported (<see cref="NeverReported"/>).
	/// </para>
	/// </remarks>
	public static class BurnedKeyRules
	{
		/// <summary>
		/// How long a burned key is kept at least after the report, whatever the lists show. Keeping a key costs one list
		/// read each time the app connects.
		/// </summary>
		public static readonly TimeSpan MinimumKeep = TimeSpan.FromDays(30);

		/// <summary>
		/// Gets if a listed copy matters to the kept keys, so it is checked: the copy of a reported ID, or any copy signed with
		/// a burned key, whatever its state.
		/// </summary>
		/// <param name="Facts">The facts of the listed copy.</param>
		/// <param name="Entries">The burned keys.</param>
		/// <returns>If the copy is checked.</returns>
		public static bool Matters(OwnIdFacts Facts, IEnumerable<BurnedKeyEntry> Entries)
		{
			ArgumentNullException.ThrowIfNull(Facts);
			ArgumentNullException.ThrowIfNull(Entries);

			return Entries.Any(Entry => OwnIdRules.SameId(Entry.ReportedId, Facts.Id) ||
				(!string.IsNullOrEmpty(Facts.ClientKey) && string.Equals(Entry.Key, Facts.ClientKey, StringComparison.Ordinal)));
		}

		/// <summary>
		/// Gets if a listed copy can be trusted: it matters to the kept keys, its number comes once in the list, it holds the
		/// user's own address, and its signatures were checked now and check out, which also means its number and address are
		/// its provider's. A copy found authentic only before, or not checked, is never trusted.
		/// </summary>
		/// <param name="Matters">If the copy matters to the kept keys, from <see cref="Matters"/>.</param>
		/// <param name="IsDuplicate">If another copy in the list has the same number.</param>
		/// <param name="IsOwnAddress">If the copy holds the user's own chat address.</param>
		/// <param name="SignaturesChecked">If the copy's signatures were checked now and check out.</param>
		/// <returns>If the copy can be trusted.</returns>
		public static bool IsTrusted(bool Matters, bool IsDuplicate, bool IsOwnAddress, bool SignaturesChecked)
		{
			return Matters && !IsDuplicate && IsOwnAddress && SignaturesChecked;
		}

		/// <summary>
		/// Gets the numbers of the listed IDs to block for a burned key: IDs approved or waiting for approval and signed with
		/// that key, in a copy that can be trusted; the server turns one that waits down. Nothing is blocked until the list
		/// shows the reported ID reported (<see cref="ReportedIsBlocked"/>), so a key kept on an update that was not true never
		/// blocks anything. An ID the phone keeps as an application, or as a reserved preview ID, is never blocked, and neither
		/// is an ID of which the phone keeps its own copy signed with another key.
		/// </summary>
		/// <param name="Listed">The user's IDs, as the server listed them, each with what its check found.</param>
		/// <param name="Entry">The burned key.</param>
		/// <param name="PhoneCopies">The numbers of the IDs the phone keeps its own copies of, with the key of each copy as
		/// text, or null when the copy names none.</param>
		/// <param name="ProtectedIds">The numbers of the IDs the phone keeps as applications or reserved preview IDs.</param>
		/// <returns>The numbers of the IDs to block.</returns>
		public static IReadOnlyList<string> ToBlock(IEnumerable<CheckedOwnId?> Listed, BurnedKeyEntry Entry,
			IEnumerable<KeyValuePair<string, string?>> PhoneCopies, IEnumerable<string?> ProtectedIds)
		{
			ArgumentNullException.ThrowIfNull(Listed);
			ArgumentNullException.ThrowIfNull(Entry);
			ArgumentNullException.ThrowIfNull(PhoneCopies);
			ArgumentNullException.ThrowIfNull(ProtectedIds);

			List<CheckedOwnId?> ListedCopies = Listed.ToList();
			List<KeyValuePair<string, string?>> Copies = PhoneCopies.ToList();
			List<string?> Protected = ProtectedIds.ToList();
			List<string> Result = [];

			if (!ReportedIsBlocked(ListedCopies, Entry))
				return Result;

			foreach (CheckedOwnId? Item in ListedCopies)
			{
				if (Item is null || !Item.IsTrusted || string.IsNullOrWhiteSpace(Item.Facts.Id))
					continue;

				if (Item.Facts.Status is not (IdCardIdentityStatus.Approved or IdCardIdentityStatus.Created) ||
					!string.Equals(Item.Facts.ClientKey, Entry.Key, StringComparison.Ordinal))
				{
					continue;
				}

				if (Protected.Any(Id => OwnIdRules.SameId(Id, Item.Facts.Id)))
					continue;

				if (Copies.Any(Copy => OwnIdRules.SameId(Copy.Key, Item.Facts.Id) &&
					!string.Equals(Copy.Value, Entry.Key, StringComparison.Ordinal)))
				{
					continue;
				}

				if (!Result.Any(Id => OwnIdRules.SameId(Id, Item.Facts.Id)))
					Result.Add(Item.Facts.Id.Trim());
			}

			return Result;
		}

		/// <summary>
		/// Gets if the list shows the reported ID reported, in a copy that can be trusted: blocked, or turned down when it was
		/// still waiting for approval (<see cref="OwnIdRules.IsReportedState"/>). Until it does, for example when the list is
		/// empty or old, the key is kept.
		/// </summary>
		/// <param name="Listed">The user's IDs, as the server listed them, each with what its check found.</param>
		/// <param name="Entry">The burned key.</param>
		/// <returns>If the reported ID is shown reported.</returns>
		public static bool ReportedIsBlocked(IEnumerable<CheckedOwnId?> Listed, BurnedKeyEntry Entry)
		{
			ArgumentNullException.ThrowIfNull(Listed);
			ArgumentNullException.ThrowIfNull(Entry);

			return Listed.Any(Item => Item is not null && Item.IsTrusted && OwnIdRules.IsReportedState(Item.Facts.Status) &&
				OwnIdRules.SameId(Item.Facts.Id, Entry.ReportedId));
		}

		/// <summary>
		/// Gets if the list shows each seen ID as ended: in a copy that can be trusted that is blocked, turned down or replaced,
		/// or, for an ID last seen waiting for approval, by no copy at all, since the server deletes such IDs when a new
		/// application is made. Any other ID left out of the list, or listed only in a copy that can't be trusted, is not shown
		/// ended.
		/// </summary>
		/// <param name="Listed">The user's IDs, as the server listed them after the blocks, each with what its check found.</param>
		/// <param name="Seen">The IDs ever seen with a burned key, each with the state it was last seen in.</param>
		/// <returns>If all of them are shown ended. True when there are none.</returns>
		public static bool ShownEnded(IEnumerable<CheckedOwnId?> Listed, IEnumerable<SeenOwnId> Seen)
		{
			ArgumentNullException.ThrowIfNull(Listed);
			ArgumentNullException.ThrowIfNull(Seen);

			List<CheckedOwnId> Copies = Listed.OfType<CheckedOwnId>().ToList();

			return Seen.All(Item =>
			{
				List<CheckedOwnId> WithId = Copies.Where(Copy => OwnIdRules.SameId(Copy.Facts.Id, Item.Id)).ToList();

				if (WithId.Count == 0)
					return Item.LastStatus == IdCardIdentityStatus.Created;

				return WithId.Any(Copy => Copy.IsTrusted && Copy.Facts.Status is IdCardIdentityStatus.Compromised or
					IdCardIdentityStatus.Rejected or IdCardIdentityStatus.Obsoleted);
			});
		}

		/// <summary>
		/// Gets if one block is done, as far as the pass needs to try it: the server answered that it has no such ID or no
		/// longer lets it change, or its answer is that ID, blocked, or turned down for one that waited for approval
		/// (<see cref="OwnIdRules.IsReportedState"/>), with signatures that check out. It never lets a key go by itself: that
		/// takes <see cref="MayDrop"/>, on a list read after the blocks.
		/// </summary>
		/// <param name="Gone">If the server answered that it has no such ID, or that the ID can no longer be changed.</param>
		/// <param name="RequestedId">The number of the ID the block was asked for.</param>
		/// <param name="AnsweredId">The number of the ID in the answer, if any.</param>
		/// <param name="AnsweredStatus">The state of the ID in the answer.</param>
		/// <param name="SignaturesValid">If the answer's signatures were checked now and check out.</param>
		/// <returns>If the block needs no more tries in this pass.</returns>
		public static bool BlockDone(bool Gone, string? RequestedId, string? AnsweredId, IdCardIdentityStatus AnsweredStatus,
			bool SignaturesValid)
		{
			return Gone || (SignaturesValid && OwnIdRules.IsReportedState(AnsweredStatus) && OwnIdRules.SameId(RequestedId, AnsweredId));
		}

		/// <summary>
		/// Gets the entry with the IDs a list shows signed with its key, in a copy that can be trusted, added to the ones seen
		/// before, each with the state it is shown in now. Each of them must be shown ended before the key is let go, so an ID
		/// that a later list leaves out keeps the key, unless it was last seen waiting for approval. A list that shows the
		/// reported ID reported confirms the report.
		/// </summary>
		/// <param name="Listed">The user's IDs, as the server listed them, each with what its check found.</param>
		/// <param name="Entry">The burned key.</param>
		/// <returns>The entry with the seen IDs added.</returns>
		public static BurnedKeyEntry SeenIn(IEnumerable<CheckedOwnId?> Listed, BurnedKeyEntry Entry)
		{
			ArgumentNullException.ThrowIfNull(Listed);
			ArgumentNullException.ThrowIfNull(Entry);

			IEnumerable<SeenOwnId> Seen = Listed.OfType<CheckedOwnId>()
				.Where(Item => Item.IsTrusted && string.Equals(Item.Facts.ClientKey, Entry.Key, StringComparison.Ordinal))
				.Select(Item => new SeenOwnId(Item.Facts.Id, Item.Facts.Status));

			IReadOnlyList<SeenOwnId> Known = BurnedKeyList.MergeSeen(
				[new SeenOwnId(Entry.ReportedId, IdCardIdentityStatus.Compromised)], Entry.SeenIds);

			return Entry with
			{
				SeenIds = BurnedKeyList.MergeSeen(Known, Seen),
				Confirmed = Entry.Confirmed || ReportedIsBlocked(Listed, Entry)
			};
		}

		/// <summary>
		/// Gets if a list holds a copy that matters to a burned key but can't be trusted: one that could not be checked, one
		/// whose number comes twice, or one with another address. Such a copy may be an ID still to block, so the key is kept.
		/// </summary>
		/// <param name="Listed">The user's IDs, as the server listed them, each with what its check found.</param>
		/// <param name="Entry">The burned key.</param>
		/// <returns>If the list holds such a copy.</returns>
		public static bool HasUntrusted(IEnumerable<CheckedOwnId?> Listed, BurnedKeyEntry Entry)
		{
			ArgumentNullException.ThrowIfNull(Listed);
			ArgumentNullException.ThrowIfNull(Entry);

			return Listed.Any(Item => Item is not null && !Item.IsTrusted && Matters(Item.Facts, [Entry]));
		}

		/// <summary>
		/// Gets if a burned key has been kept for at least <see cref="MinimumKeep"/> after the report.
		/// </summary>
		/// <param name="ReportedUtc">When the report was made, in UTC.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>If the key has been kept long enough to be let go.</returns>
		public static bool KeptLongEnough(DateTime ReportedUtc, DateTime NowUtc)
		{
			return NowUtc - ReportedUtc >= MinimumKeep;
		}

		/// <summary>
		/// Gets if a burned key is let go, on the evidence of a list read after the pass's blocks, or of the pass's only list
		/// when it blocked nothing. All must hold: the list shows the reported ID reported, nothing is left to block, every ID
		/// ever seen with the key is shown ended, the list holds no copy that matters it could not trust, and the key has been
		/// kept long enough. Otherwise the key is kept, and the next pass looks again.
		/// </summary>
		/// <param name="ReportedIsBlocked">If the list shows the reported ID reported, from <see cref="ReportedIsBlocked"/>.</param>
		/// <param name="StillToBlock">How many IDs the list still has to block, from <see cref="ToBlock"/>.</param>
		/// <param name="SeenShownEnded">If the list shows every ID ever seen with the key ended, from <see cref="ShownEnded"/>
		/// on the entry's seen IDs.</param>
		/// <param name="HasUntrusted">If the list holds a copy that matters but can't be trusted, from
		/// <see cref="HasUntrusted"/>.</param>
		/// <param name="KeptLongEnough">If the key has been kept long enough, from <see cref="KeptLongEnough"/>.</param>
		/// <returns>If the key is let go.</returns>
		public static bool MayDrop(bool ReportedIsBlocked, int StillToBlock, bool SeenShownEnded, bool HasUntrusted, bool KeptLongEnough)
		{
			return ReportedIsBlocked && StillToBlock == 0 && SeenShownEnded && !HasUntrusted && KeptLongEnough;
		}

		/// <summary>
		/// Gets if a burned key is let go because its report never happened, as when the answer to the report was lost before
		/// the server got it: the key has been kept long enough, and the list shows the reported ID, in a copy that can be
		/// trusted, in a state a report does not lead to. Nothing was acted on for such a key, and the user can report the ID
		/// again.
		/// </summary>
		/// <param name="Listed">The user's IDs, as the server listed them, each with what its check found.</param>
		/// <param name="Entry">The burned key.</param>
		/// <param name="KeptLongEnough">If the key has been kept long enough, from <see cref="KeptLongEnough"/>.</param>
		/// <returns>If the key is let go.</returns>
		public static bool NeverReported(IEnumerable<CheckedOwnId?> Listed, BurnedKeyEntry Entry, bool KeptLongEnough)
		{
			ArgumentNullException.ThrowIfNull(Listed);
			ArgumentNullException.ThrowIfNull(Entry);

			List<CheckedOwnId?> Copies = Listed.ToList();

			return KeptLongEnough && !ReportedIsBlocked(Copies, Entry) &&
				Copies.Any(Item => Item is not null && Item.IsTrusted && !OwnIdRules.IsReportedState(Item.Facts.Status) &&
					OwnIdRules.SameId(Item.Facts.Id, Entry.ReportedId));
		}

		/// <summary>
		/// Gets the copies, among the ones the phone keeps of its IDs, that are signed with a burned key, so the phone tests
		/// whether its keys can still sign for them before it signs anything.
		/// </summary>
		/// <typeparam name="T">The type of the copies.</typeparam>
		/// <param name="Copies">The copies the phone keeps.</param>
		/// <param name="KeyOf">Gets a copy's key as text, if any.</param>
		/// <param name="Entries">The burned keys of the account in use.</param>
		/// <returns>The copies signed with a burned key, in the order given.</returns>
		public static IReadOnlyList<T> WithBurnedKey<T>(IEnumerable<T> Copies, Func<T, string?> KeyOf, IEnumerable<BurnedKeyEntry> Entries)
		{
			ArgumentNullException.ThrowIfNull(Copies);
			ArgumentNullException.ThrowIfNull(KeyOf);
			ArgumentNullException.ThrowIfNull(Entries);

			List<BurnedKeyEntry> Burned = Entries.ToList();

			return Copies.Where(Copy => IsBurned(KeyOf(Copy), Burned)).ToList();
		}

		/// <summary>
		/// Gets if a signature on behalf of the user's ID is refused: there is a confirmed burned key, and the ID in use is
		/// signed with it, or there is no ID in use, since the latest approved ID that would sign may then be one signed with it.
		/// </summary>
		/// <param name="HasConfirmedKeys">If the account has a burned key whose report is confirmed.</param>
		/// <param name="HasIdInUse">If the phone holds an ID in use.</param>
		/// <param name="IdInUseBurned">If the ID in use is signed with a burned key.</param>
		/// <returns>If the signature is refused.</returns>
		public static bool RefusesIdSignature(bool HasConfirmedKeys, bool HasIdInUse, bool IdInUseBurned)
		{
			return HasConfirmedKeys && (!HasIdInUse || IdInUseBurned);
		}

		/// <summary>
		/// Gets if a key is one of the burned keys, as when the phone still signs with the key of an ID it reported, because
		/// the app stopped before it made new keys.
		/// </summary>
		/// <param name="Key">The key as text, if any.</param>
		/// <param name="Entries">The burned keys.</param>
		/// <returns>If the key is burned.</returns>
		public static bool IsBurned(string? Key, IEnumerable<BurnedKeyEntry> Entries)
		{
			ArgumentNullException.ThrowIfNull(Entries);

			return !string.IsNullOrEmpty(Key) && Entries.Any(Entry => string.Equals(Entry.Key, Key, StringComparison.Ordinal));
		}
	}
}
