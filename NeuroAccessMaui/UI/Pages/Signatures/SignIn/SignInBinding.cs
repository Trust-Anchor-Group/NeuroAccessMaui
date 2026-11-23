namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// Decides if a signature request completes a website sign-in the user has just confirmed with the PIN or a strong
	/// fingerprint or face check, so the app signs it without a second screen.
	/// </summary>
	/// <remarks>
	/// A request completes the sign-in only when all of these hold:
	/// <list type="bullet">
	/// <item>It arrives within <see cref="Window"/> of the confirmation, and not before it.</item>
	/// <item>Its petition ID is the key of the scanned code, which the website's server made for this one sign-in.</item>
	/// <item>What it asks to sign is the key's bytes, as the server's sign-in request does, so its ID is its content in Base64
	/// for URLs.</item>
	/// <item>Its sender belongs to the address in the scanned code: that account when the code names one, else an account on
	/// that domain. The sender is the address the petition message names. The user's own trust provider writes it when it
	/// passes the request on, but the library also accepts a request sent straight from the trust provider of the requester's
	/// ID, which writes it itself. Either way, the answer, with the signature and the ID, goes through the user's own trust
	/// provider to that address.</item>
	/// <item>It asks the ID the app told the website to sign.</item>
	/// <item>The requester's ID states that it is approved. The library checks the ID's signatures, but not its state, and when
	/// the request comes straight from the trust provider of the requester's ID, that provider states the state itself. So
	/// this keeps out IDs that do not even claim to be approved; it does not prove approval.</item>
	/// </list>
	/// That it is used once is kept by <see cref="SignInSessions"/>. Any other request is shown as an ordinary signature request.
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class SignInBinding
	{
		/// <summary>
		/// How long after the user confirms a sign-in the website's signature request is signed without asking again. The
		/// server sends it while it handles the app's message, so it normally arrives within seconds.
		/// </summary>
		public static readonly TimeSpan Window = TimeSpan.FromSeconds(60);

		/// <summary>
		/// Checks if a signature request completes a confirmed sign-in.
		/// </summary>
		/// <param name="SignIn">The sign-in the user confirmed.</param>
		/// <param name="PetitionId">The request's petition ID.</param>
		/// <param name="ContentToSign">What the request asks to have signed.</param>
		/// <param name="RequestorFullJid">The sender's address, as the petition message names it.</param>
		/// <param name="SignatoryIdentityId">The ID the request asks to sign.</param>
		/// <param name="RequestorApproved">If the requester's ID, as the request carries it, is approved.</param>
		/// <param name="UtcNow">The time now, in UTC.</param>
		/// <returns><see cref="SignInBindingResult.Bound"/> when the request completes the sign-in, else the first reason it
		/// does not.</returns>
		public static SignInBindingResult Check(ConfirmedSignIn SignIn, string? PetitionId, byte[]? ContentToSign,
			string? RequestorFullJid, string? SignatoryIdentityId, bool RequestorApproved, DateTime UtcNow)
		{
			if (UtcNow < SignIn.Confirmed || UtcNow >= SignIn.Expires)
				return SignInBindingResult.TooLate;

			if (!string.Equals(PetitionId, SignIn.Request.Key, StringComparison.Ordinal))
				return SignInBindingResult.OtherSession;

			if (!SignInRequest.IsSignInPetition(PetitionId, ContentToSign))
				return SignInBindingResult.ChangedContent;

			if (!SignIn.Request.IsFrom(RequestorFullJid))
				return SignInBindingResult.OtherSender;

			if (string.IsNullOrEmpty(SignatoryIdentityId) ||
				!string.Equals(SignatoryIdentityId, SignIn.LegalId, StringComparison.OrdinalIgnoreCase))
			{
				return SignInBindingResult.OtherId;
			}

			if (!RequestorApproved)
				return SignInBindingResult.RequestorNotApproved;

			return SignInBindingResult.Bound;
		}
	}
}
