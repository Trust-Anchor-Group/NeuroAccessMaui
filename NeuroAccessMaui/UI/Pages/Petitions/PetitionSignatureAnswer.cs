using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Notification;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Petitions
{
	/// <summary>
	/// Sends signature and peer review responses and closes the matching notification after delivery.
	/// </summary>
	internal static class PetitionSignatureAnswer
	{
		/// <summary>
		/// Sends the answer to a signature request. A yes signs with the user's latest approved ID, so the caller must have had the
		/// user confirm with the PIN or a strong fingerprint or face check for this request.
		/// </summary>
		/// <param name="Kind">The request type to mark answered for this sender and petition.</param>
		/// <param name="Sign">If the user signs.</param>
		/// <param name="SignatoryIdentityId">The ID the request asks to sign.</param>
		/// <param name="Content">What the request asks to have signed.</param>
		/// <param name="PetitionId">The request's petition ID.</param>
		/// <param name="RequestorFullJid">The sender's address.</param>
		/// <param name="DisplayAlert">If a failure is shown in an alert. Off when the caller shows it itself.</param>
		/// <returns>If the answer was sent.</returns>
		public static async Task<bool> SendAsync(NotificationRequestKind Kind, bool Sign, string SignatoryIdentityId,
			byte[] Content, string PetitionId, string RequestorFullJid, bool DisplayAlert = true)
		{
			bool Succeeded = await ServiceRef.NetworkService.TryRequest(async () =>
			{
				byte[] Signature = Sign ? await ServiceRef.XmppService.Sign(Content, SignWith.LatestApprovedId) : [];

				await ServiceRef.XmppService.SendPetitionSignatureResponse(SignatoryIdentityId, Content, Signature, PetitionId,
					RequestorFullJid, Sign);
			}, displayAlert: DisplayAlert);

			if (Succeeded)
			{
				try
				{
					await ServiceRef.Provider.GetRequiredService<INotificationServiceV2>().MarkAnsweredAsync(Kind,
						RequestorFullJid, PetitionId, CancellationToken.None);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			}

			return Succeeded;
		}
	}
}
