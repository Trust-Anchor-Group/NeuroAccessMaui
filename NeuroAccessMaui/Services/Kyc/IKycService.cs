using System;
using System.Threading;
using System.Collections.Generic;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Kyc.Domain;
using NeuroAccessMaui.Services.Kyc.Models;
using Waher.Networking.XMPP.Contracts;
using Waher.Runtime.Inventory;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Service for loading KYC processes, performing validation, building identity artifacts and managing persistence snapshots.
	/// </summary>
	[DefaultImplementation(typeof(KycService))]
	public interface IKycService
	{
		/// <summary>
		/// Event raised whenever an application review is stored.
		/// </summary>
		event EventHandler<ApplicationReviewEventArgs>? ApplicationReviewUpdated;

		/// <summary>
		/// Loads (or creates) the persisted KYC reference and ensures process XML is available.
		/// </summary>
		/// <param name="Lang">Optional language code.</param>
		/// <param name="Template">Optional KYC application template to apply to the reference.</param>
		Task<KycReference> LoadKycReferenceAsync(string? Lang = null, KycApplicationTemplate? Template = null);

		/// <summary>
		/// Persists the provided reference (insert or update).
		/// </summary>
		/// <param name="Reference">Reference to persist.</param>
		Task SaveKycReferenceAsync(KycReference Reference);

		/// <summary>
		/// Finds the latest KYC reference that tracks a reserved preview, preview, final, or legacy identity identifier.
		/// </summary>
		/// <param name="IdentityId">The identity identifier to match.</param>
		/// <returns>The matching KYC reference, or null if no match is found.</returns>
		Task<KycReference?> FindReferenceByIdentityIdAsync(string? IdentityId);

		/// <summary>
		/// Loads available KYC processes from server, falling back to bundled test KYC.
		/// </summary>
		/// <param name="Lang">Optional language code.</param>
		Task<IReadOnlyList<KycReference>> LoadAvailableKycReferencesAsync(string? Lang = null);

		/// <summary>
		/// Loads a page of KYC application templates using PubSub pagination, with bundled fallback when remote data is unavailable.
		/// </summary>
		/// <param name="After">Item identifier to request items after.</param>
		/// <param name="Before">Item identifier to request items before.</param>
		/// <param name="Index">Optional zero-based index of the first item to request.</param>
		/// <param name="Max">Maximum number of entries to request.</param>
		/// <param name="Lang">Optional language code used when parsing KYC names.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		Task<KycApplicationPage> LoadKycApplicationsPageAsync(string? After = null, string? Before = null, int? Index = null, int? Max = null, string? Lang = null, CancellationToken CancellationToken = default);

		/// <summary>
		/// Validates a single visible KYC page (synchronous + asynchronous rules).
		/// </summary>
		/// <param name="Page">Page to validate.</param>
		/// <returns>True if valid, otherwise false.</returns>
		Task<bool> ValidatePageAsync(Kyc.Models.KycPage Page);

		/// <summary>
		/// Returns index of first invalid visible page, or -1 if all visible pages are valid.
		/// </summary>
		/// <param name="Process">KYC process.</param>
		Task<int> GetFirstInvalidVisiblePageIndexAsync(Kyc.Models.KycProcess Process);

		/// <summary>
		/// Prepares mapped properties and attachments (image compression &amp; transforms applied).
		/// </summary>
		/// <param name="Process">KYC process.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		/// <returns>Tuple of mapped properties and attachments.</returns>
		Task<(IReadOnlyList<Property> Properties, IReadOnlyList<LegalIdentityAttachment> Attachments)> PreparePropertiesAndAttachmentsAsync(Kyc.Models.KycProcess Process, CancellationToken CancellationToken);

		/// <summary>
		/// Prepares the minimal preview identity properties used to reserve an identity before NFC readout.
		/// </summary>
		/// <param name="Reference">Reference containing the active KYC process and field values.</param>
		/// <param name="CancellationToken">Cancellation token.</param>
		/// <returns>Preview reservation properties.</returns>
		Task<IReadOnlyList<Property>> PreparePreviewReservationPropertiesAsync(KycReference Reference, CancellationToken CancellationToken);

		/// <summary>
		/// Updates snapshot information and schedules an autosave.
		/// </summary>
		Task ScheduleSnapshotAsync(KycReference Reference, Kyc.Models.KycProcess Process, KycNavigationSnapshot Navigation, double Progress, string? CurrentPageId);

		/// <summary>
		/// Updates snapshot information and flushes any pending autosave.
		/// </summary>
		Task FlushSnapshotAsync(KycReference Reference, Kyc.Models.KycProcess Process, KycNavigationSnapshot Navigation, double Progress, string? CurrentPageId);

		/// <summary>
		/// Persists submission details after an application is sent.
		/// </summary>
		/// <param name="Reference">Reference to update.</param>
		/// <param name="Identity">Submitted identity.</param>
		/// <param name="UsedNfc">True when NFC evidence was included in the submitted application.</param>
		Task ApplySubmissionAsync(KycReference Reference, LegalIdentity Identity, bool UsedNfc);

		/// <summary>
		/// Persists submission details after a preview application is sent.
		/// </summary>
		/// <param name="Reference">Reference to update.</param>
		/// <param name="Identity">Submitted preview identity.</param>
		/// <param name="UsedNfc">True when NFC evidence was included in the submitted application.</param>
		Task ApplyPreviewSubmissionAsync(KycReference Reference, LegalIdentity Identity, bool UsedNfc);

		/// <summary>
		/// Persists a preview identity that has been reserved but not submitted for review.
		/// </summary>
		/// <param name="Reference">Reference to update.</param>
		/// <param name="Identity">Reserved preview identity.</param>
		Task SetReservedPreviewIdentityAsync(KycReference Reference, LegalIdentity Identity);

		/// <summary>
		/// Clears a reserved preview identity without changing captured evidence or user-entered fields.
		/// </summary>
		/// <param name="Reference">Reference to update.</param>
		/// <param name="ReservedPreviewIdentityId">Reserved preview identity identifier to forget.</param>
		Task ForgetReservedPreviewIdentityAsync(KycReference Reference, string ReservedPreviewIdentityId);

		/// <summary>
		/// Marks an approved preview identity as ready for finalization.
		/// </summary>
		/// <param name="Reference">Reference to update.</param>
		/// <param name="Identity">Approved preview identity.</param>
		Task MarkPreviewApprovedForFinalizationAsync(KycReference Reference, LegalIdentity Identity);

		/// <summary>
		/// Persists submission details after a final promoted application is sent.
		/// </summary>
		/// <param name="Reference">Reference to update.</param>
		/// <param name="Identity">Submitted final identity.</param>
		Task ApplyFinalSubmissionAsync(KycReference Reference, LegalIdentity Identity);

		/// <summary>
		/// Updates stored submission state without clearing any existing application review. The server obsoletes a preview
		/// just before it removes it, and that update ends the application only when the preview was not finished: its final
		/// application was not sent, and it had not ended already.
		/// </summary>
		/// <param name="Reference">Reference to update.</param>
		/// <param name="Identity">Latest identity state.</param>
		/// <returns>If the update ended the application because its preview ran out of time.</returns>
		Task<bool> UpdateSubmissionStateAsync(KycReference Reference, LegalIdentity Identity);

		/// <summary>
		/// Ends an application whose preview the server no longer has. The server removes a preview some days after it was
		/// made, and says first that it is obsoleted. When that update was missed, reading the preview finds nothing, and the
		/// application is ended as if the update had come: it ran out of time. An application whose final application was
		/// sent goes on without its preview, and one whose preview had already ended keeps that end.
		/// </summary>
		/// <param name="Reference">The application.</param>
		/// <param name="PreviewIdentityId">The identifier of its preview, which the server no longer has.</param>
		/// <returns>If the application ran out of time now, as <see cref="UpdateSubmissionStateAsync"/> says.</returns>
		Task<bool> EndRemovedPreviewAsync(KycReference Reference, string PreviewIdentityId);

		/// <summary>
		/// Clears stored submission details for revoked or reset applications.
		/// </summary>
		Task ClearSubmissionAsync(KycReference Reference);

		/// <summary>
		/// Clears stored submission details for a withdrawn application. The chip check is always cleared, since it is tied to
		/// the application it was made for.
		/// </summary>
		/// <param name="Reference">Reference to update. Its copy follows the saved one.</param>
		/// <param name="KeepScannedDocument">If the scanned document stays, so the next application sends the user to read
		/// the chip again before it is sent, and a replacement carries the same document.</param>
		Task ClearSubmissionAsync(KycReference Reference, bool KeepScannedDocument);

		/// <summary>
		/// Clears the chip check of an application and keeps the scanned document and everything else, so the chip is read
		/// again before the next application is sent. A chip check is read with a key made from the application it was read
		/// for, so it never goes with another one.
		/// </summary>
		/// <param name="Reference">Reference to update. Its copy follows the saved one.</param>
		Task ClearChipCheckAsync(KycReference Reference);

		/// <summary>
		/// Gets the record of the applications the user withdrew on this phone, so the server's update that ends them is not
		/// taken for news.
		/// </summary>
		KycUserWithdrawals UserWithdrawals { get; }

		/// <summary>
		/// Finds the stored application that follows an identity: by the identity's identifier, or, for a final application
		/// made from a preview, by its link to that preview.
		/// </summary>
		/// <param name="Identity">The identity.</param>
		/// <returns>The stored application, or null when none follows the identity.</returns>
		Task<KycReference?> FindReferenceForIdentityAsync(LegalIdentity Identity);

		/// <summary>
		/// Lets a stored application take over an identity that already waits for review on the server and that nothing on the
		/// phone follows. Earlier preview identifiers, the scanned document and its chip check are cleared, so the application
		/// never claims anything the server doesn't hold.
		/// </summary>
		/// <param name="Reference">Reference to update. Its copy follows the saved one.</param>
		/// <param name="Identity">The identity that waits for review.</param>
		Task AdoptApplicationAsync(KycReference Reference, LegalIdentity Identity);

		/// <summary>
		/// Remembers an identity application the user cancelled while it could not be obsoleted on the server, so it is never
		/// adopted and is obsoleted once the server can be reached.
		/// </summary>
		/// <param name="IdentityId">The identity identifier.</param>
		Task AddAbandonedApplicationIdentityIdAsync(string IdentityId);

		/// <summary>
		/// Gets the identity applications the user cancelled that have not yet been confirmed obsoleted on the server.
		/// </summary>
		/// <returns>The abandoned identity identifiers.</returns>
		Task<IReadOnlyList<string>> GetAbandonedApplicationIdentityIdsAsync();

		/// <summary>
		/// Stops tracking an abandoned identity application, once it is obsoleted or no longer exists on the server.
		/// </summary>
		/// <param name="IdentityId">The identity identifier.</param>
		Task RemoveAbandonedApplicationIdentityIdAsync(string IdentityId);

		/// <summary>
		/// Persists review metadata from the provider.
		/// </summary>
		Task ApplyApplicationReviewAsync(KycReference Reference, ApplicationReview Review);

		/// <summary>
		/// Gets the requests the user sent to people and review services to confirm the details of the application, and the
		/// address a review service pushed while it works.
		/// </summary>
		KycReviewRequestStore ReviewRequests { get; }

		/// <summary>
		/// Gets the applications the user withdrew on this phone, the latest ones, so the list of the user's applications can
		/// say they were withdrawn rather than replaced.
		/// </summary>
		/// <returns>Their identifiers.</returns>
		Task<IReadOnlyList<string>> GetWithdrawnApplicationIdsAsync();

		/// <summary>
		/// Receives a review message from the server, and decides what it is (<see cref="KycReviewRouting"/>): the automatic
		/// result of an application, sent by the provider's legal component, stored with it or held until the app records the
		/// application as sent; or the answer of the review service that works on the application, sent from the address that
		/// holds the service's legal ID, which never replaces the automatic result. Anything else is only logged.
		/// </summary>
		/// <param name="Review">The review, naming the application it is for.</param>
		/// <param name="SenderBareJid">The bare address the message came from.</param>
		/// <param name="FromLegalComponent">If the message came from the provider's legal component.</param>
		/// <returns>What the message was taken for.</returns>
		Task<KycReviewRoute> ReceiveApplicationReviewAsync(ApplicationReview Review, string? SenderBareJid, bool FromLegalComponent);

		/// <summary>
		/// Resets reference state and seeds optional field values for a fresh application session.
		/// </summary>
		Task PrepareReferenceForNewApplicationAsync(KycReference Reference, string? Language, IReadOnlyList<KycFieldValue>? SeedFields);

		/// <summary>
		/// Flushes any pending in-memory KYC snapshots to durable storage. Should be fast and idempotent.
		/// </summary>
		Task FlushAsync(CancellationToken CancellationToken = default);

		/// <summary>
		/// Performs an orderly shutdown of the KYC service, draining queues and releasing resources.
		/// Calls <see cref="FlushAsync"/> internally.
		/// </summary>
		Task ShutdownAsync(CancellationToken CancellationToken = default);

	}
}
