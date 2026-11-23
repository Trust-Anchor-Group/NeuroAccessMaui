namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// The sign-ins one sign-in page confirms, and whether the user has cancelled. Once cancelled, nothing more is confirmed, and
	/// a confirmation the website has not used yet is dropped, so nothing is sent or signed after the user said no.
	/// </summary>
	/// <remarks>
	/// The page cancels when it closes, in any way. A confirmation and a cancel never cross: the one that comes first wins, and a
	/// confirmation made before the cancel is forgotten by it. Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	/// <param name="Sessions">Where confirmed sign-ins wait for the website's signature request.</param>
	public sealed class SignInAttempt(SignInSessions Sessions)
	{
		private readonly SignInSessions sessions = Sessions;
		private readonly object synchObject = new();
		private ConfirmedSignIn? confirmed;
		private bool isCancelled;

		/// <summary>
		/// If the user has cancelled: the page was closed or left.
		/// </summary>
		public bool IsCancelled
		{
			get
			{
				lock (this.synchObject)
					return this.isCancelled;
			}
		}

		/// <summary>
		/// Confirms a sign-in, unless the user has cancelled.
		/// </summary>
		/// <param name="Request">The scanned sign-in code.</param>
		/// <param name="LegalId">The ID the app tells the website signs in.</param>
		/// <param name="UtcNow">The time now, in UTC.</param>
		/// <returns>The confirmed sign-in, or null when the user has cancelled, so nothing may be sent.</returns>
		public ConfirmedSignIn? Confirm(SignInRequest Request, string LegalId, DateTime UtcNow)
		{
			lock (this.synchObject)
			{
				if (this.isCancelled)
					return null;

				this.confirmed = this.sessions.Confirm(Request, LegalId, UtcNow);
				return this.confirmed;
			}
		}

		/// <summary>
		/// Cancels: nothing more is confirmed, and the last confirmation is dropped unless the website's signature request has
		/// already taken it.
		/// </summary>
		public void Cancel()
		{
			ConfirmedSignIn? SignIn;

			lock (this.synchObject)
			{
				this.isCancelled = true;
				SignIn = this.confirmed;
			}

			if (SignIn is not null)
				this.sessions.Forget(SignIn);
		}
	}
}
