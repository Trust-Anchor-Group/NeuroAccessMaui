using System.Text;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Notification;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionPeerReview
{
	/// <summary>
	/// The one way to open a request to confirm someone's details for their ID application, whether it arrives now or is
	/// opened later from Needs you or the notification list.
	/// </summary>
	/// <remarks>
	/// What the page shows is read from the content the user signs, never from a copy stored beside it. An application the
	/// page cannot show in full, see <see cref="PeerReviewPolicy"/>, is declined without the user's key and leaves Needs you.
	/// </remarks>
	public static class PeerReviewRequests
	{
		/// <summary>
		/// Opens the page for a request to confirm someone's details, or declines it when the page cannot show it in full.
		/// </summary>
		/// <param name="RequestorFullJid">The address of the one who applies.</param>
		/// <param name="SignatoryIdentityId">The ID the user is asked to sign with.</param>
		/// <param name="PetitionId">The petition ID.</param>
		/// <param name="Purpose">Why they ask.</param>
		/// <param name="ContentToSign">The application, as the user would sign it.</param>
		/// <returns>If the page was opened. If not, the request was declined or could not be read.</returns>
		public static async Task<bool> OpenAsync(string? RequestorFullJid, string? SignatoryIdentityId, string? PetitionId, string? Purpose,
			byte[]? ContentToSign)
		{
			if (string.IsNullOrEmpty(RequestorFullJid) || string.IsNullOrEmpty(PetitionId) || ContentToSign is null || ContentToSign.Length == 0)
				return false;

			LegalIdentity? Application = ParseApplication(ContentToSign);
			if (Application is null)
				return false;

			IEnumerable<KeyValuePair<string?, string?>> Properties = Application.Properties?
				.Select(Property => new KeyValuePair<string?, string?>(Property.Name, Property.Value)) ?? [];
			IEnumerable<string?> AttachmentTypes = Application.Attachments?.Select(Attachment => Attachment.ContentType) ?? [];

			if (!PeerReviewPolicy.HasOnlyShownContent(Properties, AttachmentTypes))
			{
				await DeclineAsync(RequestorFullJid, SignatoryIdentityId ?? string.Empty, PetitionId, ContentToSign);
				return false;
			}

			PetitionPeerReviewNavigationArgs Args = new(Application, RequestorFullJid, SignatoryIdentityId, PetitionId, Purpose, ContentToSign);
			await ServiceRef.NavigationService.GoToAsync(nameof(PetitionPeerReviewPage), Args);
			return true;
		}

		/// <summary>
		/// Reads the application from the content to sign.
		/// </summary>
		/// <param name="ContentToSign">The content to sign.</param>
		/// <returns>The application, or null if the content is no application.</returns>
		private static LegalIdentity? ParseApplication(byte[] ContentToSign)
		{
			try
			{
				return LegalIdentity.Parse(Encoding.UTF8.GetString(ContentToSign));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		/// <summary>
		/// Declines a request without signing, and marks it answered once the answer is sent. The user's key is never used
		/// without a fresh PIN or strong check, and a declined answer carries no signature.
		/// </summary>
		/// <param name="RequestorFullJid">The address of the one who applies.</param>
		/// <param name="SignatoryIdentityId">The ID the user is asked to sign with.</param>
		/// <param name="PetitionId">The petition ID.</param>
		/// <param name="ContentToSign">The content to sign.</param>
		private static async Task DeclineAsync(string RequestorFullJid, string SignatoryIdentityId, string PetitionId, byte[] ContentToSign)
		{
			bool Declined = await ServiceRef.NetworkService.TryRequest(() =>
				ServiceRef.XmppService.SendPetitionSignatureResponse(SignatoryIdentityId, ContentToSign, [], PetitionId, RequestorFullJid, false),
				displayAlert: false);

			if (!Declined)
				return;

			try
			{
				await ServiceRef.Provider.GetRequiredService<INotificationServiceV2>().MarkAnsweredAsync(NotificationRequestKind.PeerReview,
					RequestorFullJid, PetitionId, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}
	}
}
