namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// A website sign-in the user has just confirmed with the PIN or a strong fingerprint or face check: the scanned code, the ID
	/// the app tells the website about, and when the confirmation was given. The website's signature request that completes it is
	/// signed without asking again, once, if it arrives within <see cref="SignInBinding.Window"/>.
	/// </summary>
	/// <remarks>
	/// <see cref="Answered"/> always completes: with true once the signature is sent, and with false when the sign-in is not
	/// signed after all, because sending failed, the user cancelled, no signature request came in time, or the same code was
	/// confirmed again. <see cref="IsTaken"/> tells a request that came, and failed, from one that never came. Plain .NET
	/// without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class ConfirmedSignIn
	{
		private readonly TaskCompletionSource<bool> answered = new(TaskCreationOptions.RunContinuationsAsynchronously);
		private int taken;

		/// <summary>
		/// Creates a confirmed sign-in.
		/// </summary>
		/// <param name="Request">The scanned sign-in code.</param>
		/// <param name="LegalId">The ID the app tells the website signs in, which the signature request must ask to sign.</param>
		/// <param name="Confirmed">When the user confirmed, in UTC.</param>
		public ConfirmedSignIn(SignInRequest Request, string LegalId, DateTime Confirmed)
		{
			this.Request = Request;
			this.LegalId = LegalId;
			this.Confirmed = Confirmed;
			this.Expires = Confirmed + SignInBinding.Window;
		}

		/// <summary>
		/// The scanned sign-in code.
		/// </summary>
		public SignInRequest Request { get; }

		/// <summary>
		/// The ID the app tells the website signs in.
		/// </summary>
		public string LegalId { get; }

		/// <summary>
		/// When the user confirmed, in UTC.
		/// </summary>
		public DateTime Confirmed { get; }

		/// <summary>
		/// When a signature request no longer completes the sign-in, in UTC.
		/// </summary>
		public DateTime Expires { get; }

		/// <summary>
		/// If a signature request completed the sign-in and is being, or has been, answered.
		/// </summary>
		public bool IsTaken => Volatile.Read(ref this.taken) != 0;

		/// <summary>
		/// Completes with true when the signature is sent, and with false when the sign-in is not signed.
		/// </summary>
		public Task<bool> Answered => this.answered.Task;

		/// <summary>
		/// Reports how the sign-in ended. Only the first report counts.
		/// </summary>
		/// <param name="Signed">If the signature was sent.</param>
		public void ReportAnswered(bool Signed)
		{
			this.answered.TrySetResult(Signed);
		}

		/// <summary>
		/// Marks the sign-in as completed by a signature request, so no other request can complete it.
		/// </summary>
		/// <returns>If it was not taken before.</returns>
		internal bool MarkTaken()
		{
			return Interlocked.Exchange(ref this.taken, 1) == 0;
		}
	}
}
