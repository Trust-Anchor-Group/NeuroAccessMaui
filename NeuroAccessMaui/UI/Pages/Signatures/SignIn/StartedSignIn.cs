namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// A website sign-in the user started by scanning its code: the code, and where the sign-in stands. Only
	/// <see cref="SignInSessions"/> changes it.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class StartedSignIn
	{
		private volatile StartedSignInState state = StartedSignInState.Waiting;

		/// <summary>
		/// Creates a started sign-in that waits for the website's signature request.
		/// </summary>
		/// <param name="Request">The scanned code.</param>
		/// <param name="UtcNow">The time now, in UTC.</param>
		internal StartedSignIn(SignInRequest Request, DateTime UtcNow)
		{
			this.Request = Request;
			this.Changed = UtcNow;
		}

		/// <summary>
		/// The scanned code.
		/// </summary>
		public SignInRequest Request { get; }

		/// <summary>
		/// Where the sign-in stands.
		/// </summary>
		public StartedSignInState State
		{
			get => this.state;
			internal set => this.state = value;
		}

		/// <summary>
		/// When the sign-in was started, sent again, or last changed where it stands, in UTC.
		/// </summary>
		internal DateTime Changed { get; set; }
	}
}
