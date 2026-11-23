using System;
using System.Collections.Generic;
using System.Linq;

namespace NeuroAccessMaui.Services.Kyc.Models
{
	/// <summary>
	/// Decides what a scanned travel document, and the chip read from it, do to an application for a Personal ID: which
	/// details are locked, if the document counts as checked, when the chip is read, and what going on without the chip does.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The machine-readable lines are scanned first, and fill in the details they hold, such as the names, the birth date and
	/// the nationality. Those details are locked from then on, so the user never types over what the document says. Only
	/// the details the document doesn't hold, such as the address, are typed in, and they stay editable, also after the chip
	/// read: only details read from the document are locked or said to be read from it. A user who finds a locked detail
	/// wrong scans the document again, or, when the provider allows it, lets the scan go and types every detail in.
	/// </para>
	/// <para>
	/// The chip is read as the step right after the last page of the form, before the summary, once every detail is filled
	/// in. Reading it reserves the preview application with the values the form holds at that moment, the chip read is tied
	/// to that reservation by the key it is read with, and the final identity may only hold details the reservation holds. A
	/// chip read before the address is typed in would leave the address out of the finished ID. Any detail changed after the
	/// chip read makes the reservation outdated, so the chip is read again as the step after the last page, and the scan is
	/// kept.
	/// </para>
	/// <para>
	/// The provider's form decides what happens without the chip. When it requires the chip, the user can't go on without
	/// it: the step after the last page, and sending, open the travel document page until the chip is read, which scans the
	/// document first when nothing is scanned. Otherwise the scanned details stay locked, and the form asks for photos of the
	/// document instead, since the provider's form shows its photo pages only while the document is not checked.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycDocumentRules
	{
		/// <summary>
		/// Gets if the document counts as checked, which hides the form's pages of document photos. A read chip checks it. A
		/// scan counts until the chip is read after the last page of the form, unless the user went on without the chip.
		/// </summary>
		/// <param name="HasChipReadout">If the chip has been read.</param>
		/// <param name="HasScan">If the machine-readable lines have been scanned.</param>
		/// <param name="ChipSkipped">If the user went on without reading the chip.</param>
		/// <returns>If the document counts as checked.</returns>
		public static bool IsDocumentChecked(bool HasChipReadout, bool HasScan, bool ChipSkipped)
		{
			if (HasChipReadout)
				return true;

			return HasScan && !ChipSkipped;
		}

		/// <summary>
		/// Gets the fields the user can't change: those read from the document. They are the fields the scan filled in, while
		/// the scan is kept, and the fields the chip read filled in, once the chip has been read. Fields the user typed in stay
		/// editable, also after the chip read; changing one makes the chip read's reservation outdated
		/// (<see cref="IsReservationOutdated"/>).
		/// </summary>
		/// <param name="HasScan">If the machine-readable lines are kept.</param>
		/// <param name="ScannedFieldIds">The fields the scan filled in, or null.</param>
		/// <param name="HasChipReadout">If the chip has been read.</param>
		/// <param name="ChipFieldIds">The fields the chip read filled in, or null.</param>
		/// <returns>The identifiers of the locked fields, without regard to case.</returns>
		public static HashSet<string> LockedFieldIds(
			bool HasScan,
			IEnumerable<string>? ScannedFieldIds,
			bool HasChipReadout,
			IEnumerable<string>? ChipFieldIds)
		{
			HashSet<string> Result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

			if (HasScan)
				AddIds(Result, ScannedFieldIds);

			if (HasChipReadout)
				AddIds(Result, ChipFieldIds);

			return Result;
		}

		/// <summary>
		/// Gets where the locked details shown together come from, so the form can say it above them. They are said to be read
		/// from the chip, and verified, only when the chip has been read and every one of them was filled in by the chip read.
		/// </summary>
		/// <param name="LockedFieldIds">The locked details shown together.</param>
		/// <param name="HasChipReadout">If the chip has been read.</param>
		/// <param name="ChipFieldIds">The fields the chip read filled in, or null.</param>
		/// <returns>The chip, the scan, or none when no detail is locked.</returns>
		public static KycDetailsSource SourceOf(IEnumerable<string> LockedFieldIds, bool HasChipReadout, IEnumerable<string>? ChipFieldIds)
		{
			List<string> Locked = LockedFieldIds
				.Where(Id => !string.IsNullOrWhiteSpace(Id))
				.Select(Id => Id.Trim())
				.ToList();
			if (Locked.Count == 0)
				return KycDetailsSource.None;

			if (!HasChipReadout)
				return KycDetailsSource.Scan;

			HashSet<string> FromChip = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			AddIds(FromChip, ChipFieldIds);

			return Locked.All(FromChip.Contains) ? KycDetailsSource.Chip : KycDetailsSource.Scan;
		}

		/// <summary>
		/// Gets if the user may go on with the application without reading the chip.
		/// </summary>
		/// <param name="ChipRequired">If the provider's form requires the chip.</param>
		/// <returns>If going on without the chip is offered.</returns>
		public static bool MayGoOnWithoutChip(bool ChipRequired)
		{
			return !ChipRequired;
		}

		/// <summary>
		/// Gets what happens when the user leaves the chip read and goes on with the form.
		/// </summary>
		/// <param name="ChipRequired">If the provider's form requires the chip.</param>
		/// <param name="HasChipReadout">If the chip has been read.</param>
		/// <param name="HasScan">If the machine-readable lines are kept.</param>
		/// <returns>What happens. <see cref="KycWithoutChip.Blocked"/> means the page stays, and the scan is kept.</returns>
		public static KycWithoutChip WithoutChip(bool ChipRequired, bool HasChipReadout, bool HasScan)
		{
			if (HasChipReadout)
				return KycWithoutChip.Continue;

			if (!MayGoOnWithoutChip(ChipRequired))
				return KycWithoutChip.Blocked;

			return HasScan ? KycWithoutChip.KeepScan : KycWithoutChip.StartOver;
		}

		/// <summary>
		/// Gets if the chip must be read before the application is sent. When the provider requires the chip, it must until
		/// it has been read, even when nothing is scanned yet. Otherwise it must when a document was scanned, its chip has
		/// not been read, and the user did not choose to go on without it.
		/// </summary>
		/// <param name="ChipOffered">If the provider's form offers the chip read and the phone can read chips.</param>
		/// <param name="ChipRequired">If the provider's form requires the chip.</param>
		/// <param name="HasScan">If the machine-readable lines are kept.</param>
		/// <param name="HasChipReadout">If the chip has been read, and its reservation still holds what the form holds.</param>
		/// <param name="ChipSkipped">If the user went on without reading the chip.</param>
		/// <returns>If sending waits for the chip read.</returns>
		public static bool MustReadChipBeforeSending(bool ChipOffered, bool ChipRequired, bool HasScan, bool HasChipReadout,
			bool ChipSkipped)
		{
			if (!ChipOffered || HasChipReadout)
				return false;

			if (ChipRequired)
				return true;

			return HasScan && !ChipSkipped;
		}

		/// <summary>
		/// Gets what comes after the last page of the form: the chip read (<see cref="MustReadChipBeforeSending"/>), when it is
		/// still due or its reservation is outdated, and the summary otherwise. The summary never offers the chip read itself.
		/// </summary>
		/// <param name="ChipOffered">If the provider's form offers the chip read and the phone can read chips.</param>
		/// <param name="ChipRequired">If the provider's form requires the chip.</param>
		/// <param name="HasScan">If the machine-readable lines are kept.</param>
		/// <param name="HasChipReadout">If the chip has been read.</param>
		/// <param name="ChipSkipped">If the user went on without reading the chip.</param>
		/// <param name="ReservationOutdated">If the chip read's reservation no longer holds what the form holds
		/// (<see cref="IsReservationOutdated"/>), so the chip has to be read again.</param>
		/// <returns>What comes after the last page.</returns>
		public static KycAfterLastPage AfterLastPage(bool ChipOffered, bool ChipRequired, bool HasScan, bool HasChipReadout,
			bool ChipSkipped, bool ReservationOutdated)
		{
			bool HasCurrentReadout = HasChipReadout && !ReservationOutdated;
			return MustReadChipBeforeSending(ChipOffered, ChipRequired, HasScan, HasCurrentReadout, ChipSkipped)
				? KycAfterLastPage.ReadChip
				: KycAfterLastPage.Summary;
		}

		/// <summary>
		/// Gets if the reservation the chip read made no longer holds what the form holds: a value has changed since the chip
		/// read, a field has been filled in, or one has been emptied. The values are compared through the fingerprints taken
		/// when the chip was read (<see cref="KycReviewFingerprints.Take"/>).
		/// </summary>
		/// <param name="HasReservation">If the reservation is still held.</param>
		/// <param name="ReservedFingerprints">The fingerprints of the form's values when the chip was read, or null when they
		/// were not taken.</param>
		/// <param name="CurrentValues">The form's values now, by field identifier, photos left out.</param>
		/// <returns>If the reservation is outdated. Without a reservation, or without fingerprints, it is not, and the check
		/// before sending, which asks the server, decides.</returns>
		public static bool IsReservationOutdated(bool HasReservation, IEnumerable<string>? ReservedFingerprints,
			IEnumerable<KeyValuePair<string, string?>> CurrentValues)
		{
			if (!HasReservation || ReservedFingerprints is null)
				return false;

			return KycReviewFingerprints.ChangedFields(ReservedFingerprints, CurrentValues).Count > 0;
		}

		/// <summary>
		/// Gets if the form fills empty fields from the user's current ID when it opens. It doesn't once the application is
		/// sent, and it doesn't while a chip read's reservation is held, since a field the user emptied then would be filled
		/// again and make the reservation outdated.
		/// </summary>
		/// <param name="ApplicationSent">If the application waits for review or was rejected.</param>
		/// <param name="HasReservation">If a chip read's reservation is held.</param>
		/// <returns>If empty fields are filled from the current ID.</returns>
		public static bool MayPrefillFromProfile(bool ApplicationSent, bool HasReservation)
		{
			return !ApplicationSent && !HasReservation;
		}

		/// <summary>
		/// Gets if the form, when it opens, goes to the first page that still needs something, or to the summary when none
		/// does, instead of the page the user last saw. It does after the chip read, and after the user went on without the
		/// chip, since the form then asks for photos of the document.
		/// </summary>
		/// <param name="HasChipReadout">If the chip has been read.</param>
		/// <param name="ChipSkipped">If the user went on without reading the chip.</param>
		/// <returns>If the form opens where something is still needed.</returns>
		public static bool OpensWhereSomethingIsNeeded(bool HasChipReadout, bool ChipSkipped)
		{
			return HasChipReadout || ChipSkipped;
		}

		/// <summary>
		/// Adds the identifiers that are given to a set.
		/// </summary>
		/// <param name="Target">The set.</param>
		/// <param name="Ids">The identifiers, or null.</param>
		private static void AddIds(HashSet<string> Target, IEnumerable<string>? Ids)
		{
			if (Ids is null)
				return;

			foreach (string Id in Ids)
			{
				if (!string.IsNullOrWhiteSpace(Id))
					Target.Add(Id.Trim());
			}
		}
	}
}
