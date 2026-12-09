using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NeuroAccessMaui.Services.Contacts
{
	/// <summary>
	/// The rules for asking for someone's ID and to add them as a contact in one request, and for accepting their contact
	/// request without asking once the user has said yes to that. The request for the ID says so by the start of its
	/// petition ID. The yes is a <see cref="ContactPairing"/>, kept by chat address and ID number, used once, and only for a
	/// while.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class ContactPairingRules
	{
		/// <summary>
		/// The start of the petition ID of a request for someone's ID that also asks to add them as a contact. Apps that don't
		/// know it see an ordinary request for the ID.
		/// </summary>
		public const string PetitionIdPrefix = "addcontact-";

		/// <summary>
		/// How long a yes waits for the contact request it is for.
		/// </summary>
		public static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

		/// <summary>
		/// The most yeses kept at once. The oldest go first.
		/// </summary>
		public const int MaxKept = 50;

		/// <summary>
		/// Makes a new petition ID for a request for someone's ID.
		/// </summary>
		/// <param name="AddsContact">If the request also asks to add them as a contact.</param>
		/// <returns>The petition ID.</returns>
		public static string NewPetitionId(bool AddsContact)
		{
			string Id = Guid.NewGuid().ToString();
			return AddsContact ? PetitionIdPrefix + Id : Id;
		}

		/// <summary>
		/// Gets if a request for the user's ID also asks to add the user as a contact.
		/// </summary>
		/// <param name="PetitionId">The petition ID of the request.</param>
		/// <returns>If it does.</returns>
		public static bool AsksToAddContact(string? PetitionId)
		{
			return PetitionId is not null && PetitionId.Length > PetitionIdPrefix.Length &&
				PetitionId.StartsWith(PetitionIdPrefix, StringComparison.Ordinal);
		}

		/// <summary>
		/// Gets if a yes is for a contact request: the request comes from the same chat address, carries the same ID, checked
		/// and current, and the yes still waits (<see cref="IsAlive"/>).
		/// </summary>
		/// <param name="Pairing">The yes.</param>
		/// <param name="FromBareJid">The chat address the request comes from.</param>
		/// <param name="CheckedLegalId">The ID number of the ID that came with the request, if it was checked: signed, and with
		/// the sender's own chat address. Null for none.</param>
		/// <param name="IdIsCurrent">If that ID is approved and valid now.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>If the request may be accepted without asking.</returns>
		public static bool Matches(ContactPairing Pairing, string? FromBareJid, string? CheckedLegalId, bool IdIsCurrent, DateTime NowUtc)
		{
			ArgumentNullException.ThrowIfNull(Pairing);

			if (string.IsNullOrEmpty(FromBareJid) || string.IsNullOrEmpty(CheckedLegalId) || !IdIsCurrent)
				return false;

			if (!string.Equals(Pairing.BareJid, FromBareJid, StringComparison.OrdinalIgnoreCase) ||
				!string.Equals(Pairing.LegalId, CheckedLegalId, StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}

			return IsAlive(Pairing, NowUtc);
		}

		/// <summary>
		/// Gets if a yes still waits: it is no older than <see cref="Lifetime"/>, and not from the future, as after the phone's
		/// clock was turned back.
		/// </summary>
		/// <param name="Pairing">The yes.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>If it still waits.</returns>
		public static bool IsAlive(ContactPairing Pairing, DateTime NowUtc)
		{
			ArgumentNullException.ThrowIfNull(Pairing);

			TimeSpan Age = NowUtc - Pairing.CreatedUtc;
			return Age >= TimeSpan.Zero && Age <= Lifetime;
		}

		/// <summary>
		/// Gets if the contact request sent back, which carries the user's ID, goes without asking the user again: the user
		/// still has the ID they shared with the other person, so it shares nothing new.
		/// </summary>
		/// <param name="SharedId">The ID number of the user's ID that was shared, if any.</param>
		/// <param name="CurrentId">The ID number of the user's ID now, if any.</param>
		/// <returns>If the request goes without asking.</returns>
		public static bool SendsWithoutAsking(string? SharedId, string? CurrentId)
		{
			return !string.IsNullOrEmpty(SharedId) && !string.IsNullOrEmpty(CurrentId) &&
				string.Equals(SharedId, CurrentId, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Adds a yes to those kept. It takes the place of an earlier yes for the same chat address, and yeses that no longer
		/// wait are dropped. At most <see cref="MaxKept"/> are kept.
		/// </summary>
		/// <param name="Kept">The yeses kept.</param>
		/// <param name="Pairing">The new yes.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>The yeses to keep.</returns>
		public static List<ContactPairing> Add(IEnumerable<ContactPairing> Kept, ContactPairing Pairing, DateTime NowUtc)
		{
			ArgumentNullException.ThrowIfNull(Pairing);

			List<ContactPairing> Result = Without(Kept, Pairing.BareJid, NowUtc);
			Result.Add(Pairing);

			if (Result.Count > MaxKept)
				Result.RemoveRange(0, Result.Count - MaxKept);

			return Result;
		}

		/// <summary>
		/// Drops the yes for a chat address, as when the user removes or blocks the person, answers their request another way,
		/// or stops letting them see when the user is online. Yeses that no longer wait are dropped too.
		/// </summary>
		/// <param name="Kept">The yeses kept.</param>
		/// <param name="BareJid">The chat address whose yes goes.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <returns>The yeses to keep.</returns>
		public static List<ContactPairing> Without(IEnumerable<ContactPairing> Kept, string? BareJid, DateTime NowUtc)
		{
			ArgumentNullException.ThrowIfNull(Kept);

			List<ContactPairing> Result = [];

			foreach (ContactPairing Item in Kept)
			{
				if (IsAlive(Item, NowUtc) && !string.Equals(Item.BareJid, BareJid, StringComparison.OrdinalIgnoreCase))
					Result.Add(Item);
			}

			return Result;
		}

		/// <summary>
		/// Takes the yes for a contact request, if there is one, as in <see cref="Matches"/>. A yes is used once, so it is not
		/// among those left. Yeses that no longer wait are dropped too.
		/// </summary>
		/// <param name="Kept">The yeses kept.</param>
		/// <param name="FromBareJid">The chat address the request comes from.</param>
		/// <param name="CheckedLegalId">The ID number of the checked ID that came with the request, or null for none.</param>
		/// <param name="IdIsCurrent">If that ID is approved and valid now.</param>
		/// <param name="NowUtc">The time now, in UTC.</param>
		/// <param name="Left">The yeses to keep.</param>
		/// <returns>The yes for the request, or null when the request waits for the user.</returns>
		public static ContactPairing? Take(IEnumerable<ContactPairing> Kept, string? FromBareJid, string? CheckedLegalId, bool IdIsCurrent,
			DateTime NowUtc, out List<ContactPairing> Left)
		{
			ArgumentNullException.ThrowIfNull(Kept);

			ContactPairing? Found = null;
			Left = [];

			foreach (ContactPairing Item in Kept)
			{
				if (Found is null && Matches(Item, FromBareJid, CheckedLegalId, IdIsCurrent, NowUtc))
					Found = Item;
				else if (IsAlive(Item, NowUtc))
					Left.Add(Item);
			}

			return Found;
		}

		/// <summary>
		/// Writes yeses as text, one per line, to keep them in the settings.
		/// </summary>
		/// <param name="Pairings">The yeses.</param>
		/// <returns>The text.</returns>
		public static string Serialize(IEnumerable<ContactPairing> Pairings)
		{
			ArgumentNullException.ThrowIfNull(Pairings);

			StringBuilder Text = new();

			foreach (ContactPairing Item in Pairings)
			{
				if (!IsStorable(Item.BareJid) || !IsStorable(Item.LegalId) || !IsStorable(Item.SharedId))
					continue;

				Text.Append(Item.BareJid).Append('\t')
					.Append(Item.LegalId).Append('\t')
					.Append(Item.CreatedUtc.Ticks.ToString(CultureInfo.InvariantCulture)).Append('\t')
					.Append(Item.SharedId).Append('\n');
			}

			return Text.ToString();
		}

		/// <summary>
		/// Reads yeses written by <see cref="Serialize"/>. Lines that can't be read are left out.
		/// </summary>
		/// <param name="Text">The text, or null for none.</param>
		/// <returns>The yeses.</returns>
		public static List<ContactPairing> Parse(string? Text)
		{
			List<ContactPairing> Result = [];

			if (string.IsNullOrEmpty(Text))
				return Result;

			foreach (string Line in Text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
			{
				string[] Parts = Line.TrimEnd('\r').Split('\t');

				if (Parts.Length != 4 || !IsStorable(Parts[0]) || !IsStorable(Parts[1]) || !IsStorable(Parts[3]) ||
					!long.TryParse(Parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out long Ticks) ||
					Ticks > DateTime.MaxValue.Ticks)
				{
					continue;
				}

				Result.Add(new ContactPairing(Parts[0], Parts[1], new DateTime(Ticks, DateTimeKind.Utc), Parts[3]));
			}

			return Result;
		}

		/// <summary>
		/// Gets if a chat address or ID number can be kept on a line of its own: it is not empty, and has no tab or line break.
		/// </summary>
		/// <param name="Value">The chat address or ID number.</param>
		/// <returns>If it can be kept.</returns>
		private static bool IsStorable(string? Value)
		{
			return !string.IsNullOrEmpty(Value) && Value.IndexOfAny(['\t', '\n', '\r']) < 0;
		}
	}
}
