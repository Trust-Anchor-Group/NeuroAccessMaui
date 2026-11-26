using System;
using System.Collections.Generic;

namespace NeuroAccessMaui.Services.Kyc.Models
{
	/// <summary>
	/// Decides which identity a chip readout may be sent with, when a readout is outdated, what happens to it when a sent
	/// application ends, and what sending does with a reservation the server may already hold.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The chip is read with keys made from the reserved preview identity's identifier (the seed), and the server replays
	/// the readout with those keys. A readout therefore goes only with the identity it was read for. A readout without a
	/// known seed, one read for another identity, and one held while no reservation is held, are outdated for an application
	/// that is about to be sent: the readout is let go, the scan is kept, and the chip is read again, which reserves a new
	/// preview, or reuses the reservation held when it still holds what the form holds.
	/// </para>
	/// <para>
	/// A sent application keeps its readout while it waits and while it is made into its final ID, since the final
	/// application takes the readout along. Once a sent application ends, rejected, obsoleted or compromised, the readout
	/// can never go with the next application, and is let go.
	/// </para>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycChipReadoutRules
	{
		/// <summary>
		/// Gets if a chip readout may be sent with the reservation held: it was read for that very reservation.
		/// </summary>
		/// <param name="HasReadout">If the application holds a chip readout.</param>
		/// <param name="SeedId">The identifier of the reserved preview the readout was read for, or null when it is not
		/// known, such as for a readout saved before the app kept it.</param>
		/// <param name="ReservedPreviewIdentityId">The identifier of the reserved preview held now, or null when none is.</param>
		/// <returns>If the readout is current.</returns>
		public static bool IsReadoutCurrent(bool HasReadout, string? SeedId, string? ReservedPreviewIdentityId)
		{
			return HasReadout && SameIdentity(SeedId, ReservedPreviewIdentityId);
		}

		/// <summary>
		/// Gets if a chip readout of an application that is about to be sent is outdated: its seed is not known, it was read
		/// for another identity than the reservation held, or no reservation is held. An outdated readout is let go, the scan
		/// is kept, and the chip is read again before sending.
		/// </summary>
		/// <remarks>
		/// Only for an application that may be sent: a sent application's readout belongs to it
		/// (<see cref="BelongsToSentApplication"/>).
		/// </remarks>
		/// <param name="HasReadout">If the application holds a chip readout.</param>
		/// <param name="SeedId">The identifier of the reserved preview the readout was read for, or null when it is not known.</param>
		/// <param name="ReservedPreviewIdentityId">The identifier of the reserved preview held now, or null when none is.</param>
		/// <returns>If the readout is outdated. Without a readout, nothing is.</returns>
		public static bool IsReadoutOutdated(bool HasReadout, string? SeedId, string? ReservedPreviewIdentityId)
		{
			return HasReadout && !SameIdentity(SeedId, ReservedPreviewIdentityId);
		}

		/// <summary>
		/// Gets what sending does with the chip readout. A readout is attached only when the application completes the
		/// reservation the readout was read for. An application that makes a new identity, such as a preview sent without a
		/// reservation, never carries a readout, since no readout can have been read for an identity that does not exist yet.
		/// </summary>
		/// <param name="HasReadout">If the application holds a chip readout.</param>
		/// <param name="SeedId">The identifier of the reserved preview the readout was read for, or null when it is not known.</param>
		/// <param name="ReservedPreviewIdentityId">The identifier of the reserved preview held now, or null when none is.</param>
		/// <param name="CompletesReservation">If sending completes the reservation held, rather than making a new identity.</param>
		/// <returns>What sending does with the readout.</returns>
		public static KycReadoutOnSend OnSend(bool HasReadout, string? SeedId, string? ReservedPreviewIdentityId, bool CompletesReservation)
		{
			if (!HasReadout)
				return KycReadoutOnSend.SendWithout;

			if (CompletesReservation && IsReadoutCurrent(HasReadout, SeedId, ReservedPreviewIdentityId))
				return KycReadoutOnSend.Attach;

			return KycReadoutOnSend.ReadChipAgain;
		}

		/// <summary>
		/// Gets if the chip readout of an application belongs to what it sent: the sent application waits for review, or was
		/// approved and its final ID is not made yet, which takes the readout along. Such a readout is never let go, nor
		/// counted as outdated.
		/// </summary>
		/// <param name="ApplicationState">The state of the application the phone tracks, or null when nothing is sent.</param>
		/// <param name="HasFinalIdentity">If the final identity of the application is made.</param>
		/// <returns>If the readout belongs to the sent application.</returns>
		public static bool BelongsToSentApplication(KycServerState? ApplicationState, bool HasFinalIdentity)
		{
			return ApplicationState switch
			{
				KycServerState.Created => true,
				KycServerState.Approved => !HasFinalIdentity,
				_ => false
			};
		}

		/// <summary>
		/// Gets if the provider has approved the application and its final ID is not there yet: the preview is approved, or
		/// its final ID is being made. Such an application is never sent again. The summary says the ID is being approved, and
		/// sending waits until the final ID arrives or the state changes.
		/// </summary>
		/// <param name="ApplicationState">The state of the application the phone tracks, or null when nothing is sent.</param>
		/// <param name="HasFinalIdentity">If the final identity of the application is made.</param>
		/// <param name="FinalIsBeingMade">If the phone is making the final identity from the approved preview.</param>
		/// <returns>If the application waits for its final ID.</returns>
		public static bool IsAwaitingFinalIdentity(KycServerState? ApplicationState, bool HasFinalIdentity, bool FinalIsBeingMade)
		{
			if (HasFinalIdentity)
				return false;

			return ApplicationState == KycServerState.Approved || FinalIsBeingMade;
		}

		/// <summary>
		/// Gets if a sent application's chip readout is let go when the application reaches a state. It is let go once the
		/// application has ended or the server no longer has it, keeping the scan, the way withdrawing does. While the
		/// application waits, or is approved, the readout stays, since the final application takes it along.
		/// </summary>
		/// <param name="State">The state the server reports for the application.</param>
		/// <returns>If the readout is let go.</returns>
		public static bool DropsChipCheck(KycServerState State)
		{
			return State is KycServerState.Ended or KycServerState.NotFound;
		}

		/// <summary>
		/// Gets what sending does with a reserved preview the app believes is not sent yet, from what the server holds. It may
		/// have been sent already, if the app stopped between sending it and recording it, or before it was marked ready for
		/// approval. A reservation that waits and holds no files is sent as usual. One that waits and holds files was being
		/// sent: only the files it lacks are uploaded, and it is marked ready for approval, since the server refuses a file it
		/// already holds. One the provider has acted on is recorded as sent and never sent again.
		/// </summary>
		/// <param name="State">What the server holds for the reservation.</param>
		/// <param name="HasAttachments">If the server's copy of the reservation holds files.</param>
		/// <returns>What sending does.</returns>
		public static KycReservationRecovery Recover(KycServerState State, bool HasAttachments)
		{
			return State switch
			{
				KycServerState.Unreachable => KycReservationRecovery.TryLater,
				KycServerState.NotFound => KycReservationRecovery.StartOver,
				KycServerState.Created => HasAttachments ? KycReservationRecovery.FinishSending : KycReservationRecovery.Send,
				_ => KycReservationRecovery.RecordAsSent
			};
		}

		/// <summary>
		/// Gets what the server holds for a reservation it answered with an error. Only errors that say the reservation is
		/// gone, or that the user may not have it, mean it can never be sent: item-not-found, gone, forbidden, not-authorized
		/// and not-allowed. Every other error, such as service-unavailable, internal-server-error, remote-server-timeout or
		/// resource-constraint, means the server could not answer now, so everything is kept and the user tries again.
		/// </summary>
		/// <param name="ErrorStanzaName">The name of the error, such as <c>item-not-found</c>.</param>
		/// <returns><see cref="KycServerState.NotFound"/> or <see cref="KycServerState.Unreachable"/>.</returns>
		public static KycServerState StateOfError(string? ErrorStanzaName)
		{
			return ErrorStanzaName?.Trim().ToLowerInvariant() switch
			{
				"item-not-found" or "gone" or "forbidden" or "not-authorized" or "not-allowed" => KycServerState.NotFound,
				_ => KycServerState.Unreachable
			};
		}

		/// <summary>
		/// Gets the files to upload when sending of a reservation is finished (<see cref="KycReservationRecovery.FinishSending"/>):
		/// those whose names the server's copy lacks. The chip readout is always among them when it is sent, since a chip read
		/// that failed leaves its trace on the reservation under the same name; the server refuses the very same readout a
		/// second time, which means it is already there.
		/// </summary>
		/// <param name="LocalFileNames">The names of the files the application sends.</param>
		/// <param name="ServerFileNames">The names of the files the server's copy holds.</param>
		/// <param name="ReadoutFileName">The name of the chip readout among the files sent, or null when none is sent.</param>
		/// <returns>The names of the files to upload, in the order they are sent.</returns>
		public static IReadOnlyList<string> FilesToUpload(IEnumerable<string> LocalFileNames, IEnumerable<string> ServerFileNames,
			string? ReadoutFileName)
		{
			HashSet<string> OnServer = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (string Name in ServerFileNames)
			{
				if (!string.IsNullOrWhiteSpace(Name))
					OnServer.Add(Name.Trim());
			}

			List<string> Result = new List<string>();
			foreach (string Name in LocalFileNames)
			{
				if (string.IsNullOrWhiteSpace(Name))
					continue;

				bool IsReadout = !string.IsNullOrWhiteSpace(ReadoutFileName) &&
					string.Equals(Name.Trim(), ReadoutFileName.Trim(), StringComparison.OrdinalIgnoreCase);
				if (IsReadout || !OnServer.Contains(Name.Trim()))
					Result.Add(Name);
			}

			return Result;
		}

		/// <summary>
		/// Gets the kind of a scanned document, from the first letter of its machine-readable lines, as the texts that name
		/// its chip call it: a passport for <c>P</c>, an ID card for <c>I</c>, <c>A</c> or <c>C</c>, and a document otherwise,
		/// also when nothing is scanned. It reads the lines the same way as the summary's card does.
		/// </summary>
		/// <param name="Mrz">The machine-readable lines of the document, if scanned.</param>
		/// <returns>The kind of document.</returns>
		public static KycChipDocument DocumentOf(string? Mrz)
		{
			string Text = Mrz?.TrimStart() ?? string.Empty;
			if (Text.Length == 0)
				return KycChipDocument.Unknown;

			return char.ToUpperInvariant(Text[0]) switch
			{
				'P' => KycChipDocument.Passport,
				'I' or 'A' or 'C' => KycChipDocument.IdCard,
				_ => KycChipDocument.Unknown
			};
		}

		/// <summary>
		/// Gets if two identity identifiers name the same identity. Identifiers are compared without regard to case.
		/// </summary>
		/// <param name="First">An identifier.</param>
		/// <param name="Second">Another identifier.</param>
		/// <returns>If both are given and name the same identity.</returns>
		private static bool SameIdentity(string? First, string? Second)
		{
			if (string.IsNullOrWhiteSpace(First) || string.IsNullOrWhiteSpace(Second))
				return false;

			return string.Equals(First.Trim(), Second.Trim(), StringComparison.OrdinalIgnoreCase);
		}
	}
}
