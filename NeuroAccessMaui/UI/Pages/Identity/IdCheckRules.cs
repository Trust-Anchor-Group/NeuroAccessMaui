using System.Globalization;

namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// Decides what a check of an ID from someone else found, what the app may do with the ID afterwards, and how it keeps a
	/// record of a check that found the ID authentic, so it can still show the ID while it is offline.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// <para>
	/// Being authentic and being usable now are two things. An authentic ID is shown with what it holds, in whatever state it
	/// is; its state decides what the app offers to do with it. An ID that can't be found authentic shows nothing it says.
	/// </para>
	/// <para>
	/// The record is kept per ID number as the copy's fingerprint and the time of the check. A record matches only the very
	/// copy that was checked, so a changed or forged copy with the same number never passes for a checked one.
	/// </para>
	/// </remarks>
	public static class IdCheckRules
	{
		/// <summary>
		/// The start of the key of the setting that keeps the record for an ID.
		/// </summary>
		private const string recordKeyPrefix = "IdChecked.";

		/// <summary>
		/// How old a record may be before a new check writes it again, so checking the same ID often doesn't write each time.
		/// </summary>
		private static readonly TimeSpan recordRefresh = TimeSpan.FromHours(1);

		/// <summary>
		/// Decides what a check found.
		/// </summary>
		/// <param name="SignaturesValid">If the ID's own and its provider's signatures check out: true or false when they were
		/// checked, null when the check couldn't run, for example offline or when the provider didn't answer.</param>
		/// <param name="IssuedByProvider">If the ID's number and chat address are its provider's, from
		/// <see cref="AttachedIdRules.IsIssuedBy"/>.</param>
		/// <param name="CheckedBefore">If a record says this very copy was found authentic before.</param>
		/// <returns>What the check found. An ID that isn't its provider's is never authentic, whatever else holds.</returns>
		public static IdCheck OutcomeOf(bool? SignaturesValid, bool IssuedByProvider, bool CheckedBefore)
		{
			if (!IssuedByProvider)
				return IdCheck.NotAuthentic;

			return SignaturesValid switch
			{
				true => IdCheck.Checked,
				false => IdCheck.NotAuthentic,
				_ => CheckedBefore ? IdCheck.CheckedEarlier : IdCheck.CouldNotCheck
			};
		}

		/// <summary>
		/// Gets if what an ID holds may be shown: its name, its details and its photos. Only for an ID found authentic, now or
		/// before.
		/// </summary>
		/// <param name="Check">What the check found.</param>
		/// <returns>If the ID's details may be shown.</returns>
		public static bool ShowsDetails(IdCheck Check)
		{
			return Check is IdCheck.Checked or IdCheck.CheckedEarlier;
		}

		/// <summary>
		/// Gets if a check is worth trying again: it couldn't run now, as when the app is offline or the provider didn't
		/// answer. Something that sends to the ID's address needs a check now, so an ID checked only before counts too.
		/// </summary>
		/// <param name="Check">What the check found.</param>
		/// <returns>If the user can try again.</returns>
		public static bool CanTryAgain(IdCheck Check)
		{
			return Check is IdCheck.CouldNotCheck or IdCheck.CheckedEarlier;
		}

		/// <summary>
		/// Gets if the ID's files, such as its photos, may be downloaded: only for an ID found authentic now. A photo kept from
		/// before may still show for an ID found authentic before.
		/// </summary>
		/// <param name="Check">What the check found.</param>
		/// <returns>If its files may be downloaded.</returns>
		public static bool MayDownload(IdCheck Check)
		{
			return Check == IdCheck.Checked;
		}

		/// <summary>
		/// Gets if an ID is in a state that can be used now: approved, and between its first and last valid moments. The app
		/// offers what sends something to an ID's address, or trusts it as current, only then.
		/// </summary>
		/// <param name="IsApproved">If the ID is approved.</param>
		/// <param name="ValidFromUtc">The ID's first valid moment, in UTC.</param>
		/// <param name="ValidToUtc">The ID's last valid moment, in UTC.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>If the ID is current.</returns>
		public static bool IsCurrent(bool IsApproved, DateTime ValidFromUtc, DateTime ValidToUtc, DateTime NowUtc)
		{
			return IsApproved && NowUtc >= ValidFromUtc && NowUtc <= ValidToUtc;
		}

		/// <summary>
		/// Gets if an ID from someone else may be stored as a contact's ID: only one checked now and valid now, so an old,
		/// replaced or blocked ID that is forwarded never becomes the contact's.
		/// </summary>
		/// <param name="Check">What the check found.</param>
		/// <param name="IsCurrent">If the ID is approved and valid now, from <see cref="IsCurrent"/>.</param>
		/// <returns>If the ID may be stored.</returns>
		public static bool MayStore(IdCheck Check, bool IsCurrent)
		{
			return Check == IdCheck.Checked && IsCurrent;
		}

		/// <summary>
		/// Gets if an ID that came with someone's request, such as a request to see the user's ID, may be stored on the
		/// sender's contact: it may be stored as <see cref="MayStore"/> says, and it is the sender's own ID, by its chat
		/// address (<see cref="AttachedIdRules.IsChecked"/>).
		/// </summary>
		/// <param name="Check">What the app's own check of the ID found.</param>
		/// <param name="IsCurrent">If the ID is approved and valid now.</param>
		/// <param name="IdentityAddress">The chat address in the ID, if any.</param>
		/// <param name="SenderAddress">The address the request came from.</param>
		/// <returns>If the ID may be stored on the sender's contact.</returns>
		public static bool MayStoreOnContact(IdCheck Check, bool IsCurrent, string? IdentityAddress, string? SenderAddress)
		{
			return MayStore(Check, IsCurrent) && AttachedIdRules.IsChecked(true, IdentityAddress, SenderAddress);
		}

		/// <summary>
		/// Gets if an ID in the list of the user's IDs that the user's provider gives is listed as one of the user's older IDs,
		/// and so recorded as checked: only when it checks out now and holds the user's own chat address. The list comes in an
		/// answer that Waher matches by its number alone, so anything else in it may not be the user's.
		/// </summary>
		/// <param name="Check">What the app's own check of the ID found.</param>
		/// <param name="IdentityAddress">The chat address in the ID, if any.</param>
		/// <param name="OwnAddress">The user's chat address, if known.</param>
		/// <returns>If the ID is listed as an older ID of the user's.</returns>
		public static bool ListsAsOlderId(IdCheck Check, string? IdentityAddress, string? OwnAddress)
		{
			return Check == IdCheck.Checked && AttachedIdRules.IsOwnedBy(IdentityAddress, OwnAddress);
		}

		/// <summary>
		/// Gets the key of the setting that keeps the record for an ID.
		/// </summary>
		/// <param name="LegalId">The ID's number.</param>
		/// <returns>The key.</returns>
		public static string RecordKeyOf(string LegalId)
		{
			return recordKeyPrefix + LegalId.ToLowerInvariant();
		}

		/// <summary>
		/// Writes the record of a check that found an ID authentic.
		/// </summary>
		/// <param name="Fingerprint">The fingerprint of the copy that was checked.</param>
		/// <param name="CheckedUtc">When it was checked, in UTC.</param>
		/// <returns>The record.</returns>
		public static string RecordOf(string Fingerprint, DateTime CheckedUtc)
		{
			return Fingerprint + "|" + CheckedUtc.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture);
		}

		/// <summary>
		/// Reads a record, and gets if it is of this very copy of the ID.
		/// </summary>
		/// <param name="Record">The record, if any.</param>
		/// <param name="Fingerprint">The fingerprint of the copy at hand.</param>
		/// <param name="CheckedUtc">When the copy was checked, in UTC, if the record is of it.</param>
		/// <returns>If the record is of this copy.</returns>
		public static bool IsRecordOf(string? Record, string? Fingerprint, out DateTime CheckedUtc)
		{
			CheckedUtc = DateTime.MinValue;

			if (string.IsNullOrEmpty(Record) || string.IsNullOrEmpty(Fingerprint))
				return false;

			int Bar = Record.LastIndexOf('|');
			if (Bar <= 0 || !string.Equals(Record[..Bar], Fingerprint, StringComparison.Ordinal))
				return false;

			if (!long.TryParse(Record[(Bar + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out long Ticks) ||
				Ticks < DateTime.MinValue.Ticks || Ticks > DateTime.MaxValue.Ticks)
			{
				return false;
			}

			CheckedUtc = new DateTime(Ticks, DateTimeKind.Utc);
			return true;
		}

		/// <summary>
		/// Gets if a check that found a copy authentic needs to write its record: the record is of another copy, or is older
		/// than an hour.
		/// </summary>
		/// <param name="Record">The record kept now, if any.</param>
		/// <param name="Fingerprint">The fingerprint of the copy just checked.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>If the record is written.</returns>
		public static bool NeedsNewRecord(string? Record, string Fingerprint, DateTime NowUtc)
		{
			return !IsRecordOf(Record, Fingerprint, out DateTime CheckedUtc) || NowUtc - CheckedUtc >= recordRefresh;
		}
	}
}
