using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Contracts.EventArguments;

namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// Opens the signature request page for a signature request that has arrived. When the page that waits for a website's
	/// sign-in is on top, the request takes its place, so Back from the request does not return to the waiting page. A request
	/// of a sign-in the user cancelled does not pop up; it waits under Needs you. See <see cref="SignInSessions"/>.
	/// </summary>
	/// <remarks>
	/// Nothing is answered or signed here. The request page is where the user decides, and signing there asks for the PIN or
	/// a strong fingerprint or face check.
	/// </remarks>
	public static class SignInHandOver
	{
		/// <summary>
		/// Opens the signature request page for a signature request, unless it belongs to a sign-in the user cancelled or has
		/// opened already.
		/// </summary>
		/// <param name="Petition">The signature request.</param>
		/// <returns>A task that completes when the page is on its way.</returns>
		public static async Task OpenRequestAsync(SignaturePetitionEventArgs Petition)
		{
			LegalIdentity? Requestor = Petition.RequestorIdentity;
			if (Requestor is null)
				return;

			SignInPetitionRoute Route = SignInSessions.Shared.Route(Petition.PetitionId, Petition.ContentToSign, DateTime.UtcNow,
				out StartedSignIn? SignIn);

			if (Route == SignInPetitionRoute.Quiet)
			{
				ServiceRef.LogService.LogInformational("Signature request of a sign-in that was cancelled or has opened already. It waits under Needs you.",
					new KeyValuePair<string, object?>("PetitionId", Petition.PetitionId));
				return;
			}

			PetitionSignatureNavigationArgs Args = new(Requestor, Petition.RequestorFullJid, Petition.SignatoryIdentityId,
				Petition.ContentToSign, Petition.PetitionId, Petition.Purpose)
			{
				RequestedProperties = Petition.Properties,
				RequestedAttachments = Petition.Attachments
			};

			bool TakesPlace = await MainThread.InvokeOnMainThreadAsync(() =>
				ServiceRef.NavigationService.CurrentPage?.BindingContext is SignInViewModel Waiting && Waiting.YieldTo(SignIn));

			// A request page opened over another page goes back one page only, also over a request page that took a waiting
			// page's place, which goes back two.
			await ServiceRef.NavigationService.GoToAsync(nameof(PetitionSignaturePage), Args,
				TakesPlace ? BackMethod.Pop2 : BackMethod.Pop);
		}
	}
}
