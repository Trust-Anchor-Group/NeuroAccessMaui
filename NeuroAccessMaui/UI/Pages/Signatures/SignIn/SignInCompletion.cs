using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature;
using Waher.Networking.XMPP.Contracts.EventArguments;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// Signs a website's signature request without a second screen when it completes a sign-in the user has just confirmed on
	/// the sign-in page. See <see cref="SignInBinding"/> for when a request completes a sign-in.
	/// </summary>
	public static class SignInCompletion
	{
		/// <summary>
		/// Signs and answers a signature request if it completes a confirmed sign-in, and tells the sign-in page how it went.
		/// </summary>
		/// <param name="Petition">The signature request.</param>
		/// <returns>If the request completed a confirmed sign-in and was answered here. False when it is to be shown as an
		/// ordinary signature request.</returns>
		public static async Task<bool> TryAnswerAsync(SignaturePetitionEventArgs Petition)
		{
			bool RequestorApproved = Petition.RequestorIdentity?.State == IdentityState.Approved;
			ConfirmedSignIn? SignIn = SignInSessions.Shared.Take(Petition.PetitionId, Petition.ContentToSign, Petition.RequestorFullJid,
				Petition.SignatoryIdentityId, RequestorApproved, DateTime.UtcNow);

			if (SignIn is null)
				return false;

			bool Signed = false;

			try
			{
				Signed = await PetitionSignatureAnswer.SendAsync(true, Petition.SignatoryIdentityId, Petition.ContentToSign,
					Petition.PetitionId, Petition.RequestorFullJid, false);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				SignIn.ReportAnswered(Signed);
			}

			return true;
		}
	}
}
