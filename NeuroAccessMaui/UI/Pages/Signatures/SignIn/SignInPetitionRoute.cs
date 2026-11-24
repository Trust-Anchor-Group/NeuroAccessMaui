namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// What happens with a signature request when it arrives, as <see cref="SignInSessions.Route"/> decides it.
	/// </summary>
	public enum SignInPetitionRoute
	{
		/// <summary>
		/// It opens as any other signature request.
		/// </summary>
		Ordinary,

		/// <summary>
		/// It is the request of a sign-in whose waiting page is open, so it opens in that page's place.
		/// </summary>
		HandOver,

		/// <summary>
		/// It is the request of a sign-in the user cancelled, or a repeat of one that has already opened, so no page opens. It
		/// waits under Needs you.
		/// </summary>
		Quiet
	}
}
