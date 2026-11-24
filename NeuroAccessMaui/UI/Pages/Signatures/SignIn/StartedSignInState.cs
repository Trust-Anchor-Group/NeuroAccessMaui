namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// Where a website sign-in the user started by scanning its code stands. See <see cref="SignInSessions"/>.
	/// </summary>
	public enum StartedSignInState
	{
		/// <summary>
		/// The page that waits for the website's signature request is open, and the request has not come.
		/// </summary>
		Waiting,

		/// <summary>
		/// The website's signature request came and opened as a signature request page.
		/// </summary>
		Opened,

		/// <summary>
		/// The user closed the waiting page before the website's signature request came.
		/// </summary>
		Cancelled,

		/// <summary>
		/// Another signature request took the waiting page's place before the website's request came. The website's request
		/// still opens when it comes, as any other request does.
		/// </summary>
		Released
	}
}
