namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// Whether a signature request completes a website sign-in the user has just confirmed, and if not, why not. See
	/// <see cref="SignInBinding"/>.
	/// </summary>
	public enum SignInBindingResult
	{
		/// <summary>
		/// The request completes the sign-in, so it is signed without asking again.
		/// </summary>
		Bound,

		/// <summary>
		/// The request arrived when the sign-in no longer waits for it: after <see cref="SignInBinding.Window"/>, or before the
		/// user confirmed, when the phone's clock went back.
		/// </summary>
		TooLate,

		/// <summary>
		/// The request belongs to another sign-in: its petition ID is not the key of the scanned code.
		/// </summary>
		OtherSession,

		/// <summary>
		/// The request has the sign-in's key, but asks to sign something other than the key's bytes.
		/// </summary>
		ChangedContent,

		/// <summary>
		/// The request comes from an address that does not belong to the one in the scanned code.
		/// </summary>
		OtherSender,

		/// <summary>
		/// The request asks another ID than the one the app told the website to sign.
		/// </summary>
		OtherId,

		/// <summary>
		/// The requester's ID is not approved.
		/// </summary>
		RequestorNotApproved
	}
}
