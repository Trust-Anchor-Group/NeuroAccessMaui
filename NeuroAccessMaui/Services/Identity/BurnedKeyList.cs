using System.Globalization;
using NeuroAccessMaui.Services.Identity.Card;

namespace NeuroAccessMaui.Services.Identity
{
	/// <summary>
	/// The list of burned keys whose other IDs are still to be blocked, as it is kept in the app's settings: each entry once,
	/// in the order they were added.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. Entries are separated by <c>;</c> and their parts by <c>|</c>.
	/// Each part is escaped as in a web address. The seen IDs are written each as its escaped number, <c>=</c> and the name of
	/// the state it was last seen in, separated by <c>,</c>, so no part can hold a separator. The time is written in the
	/// round-trip format. The last part is <c>1</c> for a confirmed report and <c>0</c> for one whose answer was lost; an
	/// entry without it is confirmed. An entry that can't be read is left out.
	/// </remarks>
	public static class BurnedKeyList
	{
		/// <summary>
		/// The separator between entries in the stored text.
		/// </summary>
		private const char entrySeparator = ';';

		/// <summary>
		/// The separator between the parts of an entry in the stored text.
		/// </summary>
		private const char partSeparator = '|';

		/// <summary>
		/// The separator between the seen IDs in the stored text.
		/// </summary>
		private const char idSeparator = ',';

		/// <summary>
		/// The separator between a seen ID's number and the state it was last seen in, in the stored text.
		/// </summary>
		private const char statusSeparator = '=';

		/// <summary>
		/// Reads the stored list.
		/// </summary>
		/// <param name="Stored">The stored text, if any.</param>
		/// <returns>The entries, each once.</returns>
		public static IReadOnlyList<BurnedKeyEntry> Parse(string? Stored)
		{
			List<BurnedKeyEntry> Entries = [];

			if (string.IsNullOrWhiteSpace(Stored))
				return Entries;

			foreach (string Text in Stored.Split(entrySeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
			{
				BurnedKeyEntry? Entry = ParseEntry(Text);
				if (Entry is not null)
					AddOnce(Entries, Entry);
			}

			return Entries;
		}

		/// <summary>
		/// Writes the list as text to store.
		/// </summary>
		/// <param name="Entries">The entries.</param>
		/// <returns>The text, empty for no entries.</returns>
		public static string Format(IEnumerable<BurnedKeyEntry> Entries)
		{
			ArgumentNullException.ThrowIfNull(Entries);

			List<BurnedKeyEntry> Unique = [];
			foreach (BurnedKeyEntry Entry in Entries)
				AddOnce(Unique, Entry);

			IEnumerable<string> Texts = Unique.Select(Entry =>
				Uri.EscapeDataString(Entry.Account) + partSeparator +
				Uri.EscapeDataString(Entry.ReportedId) + partSeparator +
				Uri.EscapeDataString(Entry.Key) + partSeparator +
				Uri.EscapeDataString(Entry.ReportedUtc.ToString("o", CultureInfo.InvariantCulture)) + partSeparator +
				string.Join(idSeparator, Entry.SeenIds.Where(Seen => !string.IsNullOrWhiteSpace(Seen.Id))
					.Select(Seen => Uri.EscapeDataString(Seen.Id.Trim()) + statusSeparator + Seen.LastStatus.ToString())) +
				partSeparator + (Entry.Confirmed ? "1" : "0"));

			return string.Join(entrySeparator, Texts);
		}

		/// <summary>
		/// Adds an entry to the list, unless the same entry is there already.
		/// </summary>
		/// <param name="Entries">The entries.</param>
		/// <param name="Entry">The entry to add, or null for none.</param>
		/// <returns>The entries with the new one last.</returns>
		public static IReadOnlyList<BurnedKeyEntry> Add(IEnumerable<BurnedKeyEntry> Entries, BurnedKeyEntry? Entry)
		{
			ArgumentNullException.ThrowIfNull(Entries);

			List<BurnedKeyEntry> Result = [];
			foreach (BurnedKeyEntry Item in Entries)
				AddOnce(Result, Item);

			if (Entry is not null)
				AddOnce(Result, Entry);

			return Result;
		}

		/// <summary>
		/// Applies what a pass found to the list as it is stored now, which may have gained entries while the pass ran: entries
		/// that are done are removed, and the seen IDs of the others are merged with what the pass saw, the pass's states
		/// winning. Entries the pass did not see are kept as they are.
		/// </summary>
		/// <param name="Current">The entries as they are stored now.</param>
		/// <param name="Updated">The entries as the pass leaves them.</param>
		/// <param name="Done">The entries the pass let go.</param>
		/// <returns>The entries to store.</returns>
		public static IReadOnlyList<BurnedKeyEntry> Apply(IEnumerable<BurnedKeyEntry> Current, IEnumerable<BurnedKeyEntry> Updated,
			IEnumerable<BurnedKeyEntry> Done)
		{
			ArgumentNullException.ThrowIfNull(Current);
			ArgumentNullException.ThrowIfNull(Updated);
			ArgumentNullException.ThrowIfNull(Done);

			List<BurnedKeyEntry> Changed = Updated.ToList();
			List<BurnedKeyEntry> Gone = Done.ToList();
			List<BurnedKeyEntry> Result = [];

			foreach (BurnedKeyEntry Entry in Current)
			{
				if (Gone.Any(Item => Same(Item, Entry)))
					continue;

				BurnedKeyEntry? Seen = Changed.FirstOrDefault(Item => Same(Item, Entry));
				AddOnce(Result, Seen is null
					? Entry
					: Entry with { SeenIds = MergeSeen(Entry.SeenIds, Seen.SeenIds), Confirmed = Entry.Confirmed || Seen.Confirmed });
			}

			return Result;
		}

		/// <summary>
		/// Removes entries from the list.
		/// </summary>
		/// <param name="Entries">The entries.</param>
		/// <param name="Removed">The entries to remove.</param>
		/// <returns>The entries that are left.</returns>
		public static IReadOnlyList<BurnedKeyEntry> Remove(IEnumerable<BurnedKeyEntry> Entries, IEnumerable<BurnedKeyEntry> Removed)
		{
			ArgumentNullException.ThrowIfNull(Entries);
			ArgumentNullException.ThrowIfNull(Removed);

			List<BurnedKeyEntry> Gone = Removed.ToList();

			return Entries.Where(Entry => !Gone.Any(Item => Same(Item, Entry))).ToList();
		}

		/// <summary>
		/// Gets the entries made from an account.
		/// </summary>
		/// <param name="Entries">The entries.</param>
		/// <param name="Account">The account's chat address, without a resource.</param>
		/// <returns>The entries of that account, none when no account is given.</returns>
		public static IReadOnlyList<BurnedKeyEntry> OfAccount(IEnumerable<BurnedKeyEntry> Entries, string? Account)
		{
			ArgumentNullException.ThrowIfNull(Entries);

			if (string.IsNullOrWhiteSpace(Account))
				return [];

			string Clean = Account.Trim();

			return Entries.Where(Entry => string.Equals(Entry.Account, Clean, StringComparison.OrdinalIgnoreCase)).ToList();
		}

		/// <summary>
		/// Gets if two entries are the same entry: the same account, reported ID and key.
		/// </summary>
		/// <param name="First">An entry.</param>
		/// <param name="Second">Another entry.</param>
		/// <returns>If they are the same entry.</returns>
		public static bool Same(BurnedKeyEntry First, BurnedKeyEntry Second)
		{
			ArgumentNullException.ThrowIfNull(First);
			ArgumentNullException.ThrowIfNull(Second);

			return string.Equals(First.Account, Second.Account, StringComparison.OrdinalIgnoreCase) &&
				OwnIdRules.SameId(First.ReportedId, Second.ReportedId) &&
				string.Equals(First.Key, Second.Key, StringComparison.Ordinal);
		}

		/// <summary>
		/// Merges two lists of seen IDs: each ID once, in the order it first comes, with the state of the newer list.
		/// </summary>
		/// <param name="Older">The seen IDs known before.</param>
		/// <param name="Newer">The seen IDs seen since.</param>
		/// <returns>The merged seen IDs.</returns>
		public static IReadOnlyList<SeenOwnId> MergeSeen(IEnumerable<SeenOwnId> Older, IEnumerable<SeenOwnId> Newer)
		{
			ArgumentNullException.ThrowIfNull(Older);
			ArgumentNullException.ThrowIfNull(Newer);

			List<SeenOwnId> Result = [];

			foreach (SeenOwnId Seen in Older.Concat(Newer))
			{
				if (string.IsNullOrWhiteSpace(Seen.Id))
					continue;

				int Index = Result.FindIndex(Kept => OwnIdRules.SameId(Kept.Id, Seen.Id));
				SeenOwnId Clean = Seen with { Id = Seen.Id.Trim() };

				if (Index < 0)
					Result.Add(Clean);
				else
					Result[Index] = Result[Index] with { LastStatus = Clean.LastStatus };
			}

			return Result;
		}

		/// <summary>
		/// Reads one stored entry.
		/// </summary>
		/// <param name="Text">The stored text of the entry.</param>
		/// <returns>The entry, or null when it can't be read.</returns>
		private static BurnedKeyEntry? ParseEntry(string Text)
		{
			string[] Parts = Text.Split(partSeparator);
			if (Parts.Length is not (5 or 6))
				return null;

			string Account = Uri.UnescapeDataString(Parts[0]).Trim();
			string ReportedId = Uri.UnescapeDataString(Parts[1]).Trim();
			string Key = Uri.UnescapeDataString(Parts[2]).Trim();

			if (Account.Length == 0 || ReportedId.Length == 0 || Key.Length == 0)
				return null;

			if (!DateTime.TryParse(Uri.UnescapeDataString(Parts[3]), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind,
				out DateTime ReportedUtc))
			{
				return null;
			}

			List<SeenOwnId> SeenIds = [];

			foreach (string Item in Parts[4].Split(idSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
			{
				// A state that can't be read keeps the ID, as not ended, so the key is never lost or let go on it.
				string[] Pieces = Item.Split(statusSeparator);
				IdCardIdentityStatus Status = Pieces.Length == 2 && Enum.TryParse(Pieces[1], false, out IdCardIdentityStatus Parsed) &&
					Enum.IsDefined(Parsed)
					? Parsed
					: IdCardIdentityStatus.None;

				SeenIds.Add(new SeenOwnId(Uri.UnescapeDataString(Pieces[0]), Status));
			}

			// The reported ID is always seen.
			IReadOnlyList<SeenOwnId> Seen = MergeSeen([new SeenOwnId(ReportedId, IdCardIdentityStatus.Compromised)], SeenIds);

			bool Confirmed = Parts.Length == 5 || !string.Equals(Parts[5].Trim(), "0", StringComparison.Ordinal);

			return new BurnedKeyEntry(Account, ReportedId, Key, ReportedUtc.ToUniversalTime(), Seen, Confirmed);
		}

		/// <summary>
		/// Adds an entry to a list, unless the same entry is in it already. Then a confirmed report confirms the entry kept.
		/// </summary>
		/// <param name="Entries">The list.</param>
		/// <param name="Entry">The entry.</param>
		private static void AddOnce(List<BurnedKeyEntry> Entries, BurnedKeyEntry Entry)
		{
			int Index = Entries.FindIndex(Kept => Same(Kept, Entry));

			if (Index < 0)
				Entries.Add(Entry);
			else if (Entry.Confirmed && !Entries[Index].Confirmed)
				Entries[Index] = Entries[Index] with { Confirmed = true };
		}
	}
}
