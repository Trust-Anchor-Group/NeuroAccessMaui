namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// Decides what the page that waits for a website's sign-in request does when a signature request is about to open, when
	/// it shows again, and when the user closes it, so the user is never left on it with nothing to wait for, and it never
	/// closes another page.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public static class SignInWaitRules
	{
		/// <summary>
		/// Gets if a signature request that is about to open takes the waiting page's place, while that page is on top.
		/// </summary>
		/// <remarks>
		/// The website's own request takes the page's place, and so does any other request once the app has told the website
		/// which ID signs in. Before that, another request opens over the page, which goes on with the sign-in. A page that is
		/// done, or that waits for nothing because the code can't be read or an approved ID is needed, stays.
		/// </remarks>
		/// <param name="IsDone">If the page is closed, or a request has taken its place already.</param>
		/// <param name="WaitsForNothing">If the page waits for nothing.</param>
		/// <param name="Own">The page's started sign-in, or null when it has sent nothing yet.</param>
		/// <param name="Matched">The sign-in the request belongs to, or null when it belongs to none.</param>
		/// <returns>If the request takes the page's place.</returns>
		public static bool YieldsTo(bool IsDone, bool WaitsForNothing, StartedSignIn? Own, StartedSignIn? Matched)
		{
			if (IsDone || WaitsForNothing || Own is null)
				return false;

			return Matched is null || ReferenceEquals(Matched, Own);
		}

		/// <summary>
		/// Gets if the waiting page closes when it shows again: it is done, or its sign-in no longer waits, because its
		/// request opened while another page was on top, another request took its place, or it was cancelled.
		/// </summary>
		/// <param name="IsDone">If the page is closed, or a request has taken its place.</param>
		/// <param name="Own">The page's started sign-in, or null when it has sent nothing yet.</param>
		/// <returns>If the page closes.</returns>
		public static bool ClosesWhenShown(bool IsDone, StartedSignIn? Own)
		{
			return IsDone || (Own is not null && Own.State != StartedSignInState.Waiting);
		}

		/// <summary>
		/// Gets if Close or Back on the waiting page does nothing, because a request has just taken the page's place and is
		/// about to open over it. Going back then would close the page under it instead. Once the page has shown again, they
		/// close it.
		/// </summary>
		/// <param name="IsHandedOver">If a request has taken the page's place.</param>
		/// <param name="HasShownSinceHandOver">If the page has shown again since.</param>
		/// <returns>If Close and Back do nothing.</returns>
		public static bool IgnoresClose(bool IsHandedOver, bool HasShownSinceHandOver)
		{
			return IsHandedOver && !HasShownSinceHandOver;
		}
	}
}
