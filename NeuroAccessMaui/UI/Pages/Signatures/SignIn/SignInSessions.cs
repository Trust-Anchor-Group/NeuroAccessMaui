namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// Remembers the website sign-ins the user has just confirmed, so that the signature request that completes one is signed
	/// without a second screen, once.
	/// </summary>
	/// <remarks>
	/// The user confirms a sign-in on the sign-in page with the PIN or a strong fingerprint or face check. Only then does the app
	/// tell the website's address which ID signs in, and the website's server answers with a signature request. A request
	/// takes a confirmed sign-in only when <see cref="SignInBinding"/> binds it to that sign-in. Taking it removes it, so a
	/// confirmation signs at most one request. A request that does not bind leaves the sign-in waiting, so a forged request
	/// cannot use it up before the website's own. Every other request, including one from the same website outside the
	/// sign-in, is shown as an ordinary signature request. Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class SignInSessions
	{
		private readonly Dictionary<string, ConfirmedSignIn> confirmed = new(StringComparer.Ordinal);
		private readonly object synchObject = new();

		/// <summary>
		/// The sign-ins confirmed in this run of the app.
		/// </summary>
		public static SignInSessions Shared { get; } = new();

		/// <summary>
		/// Remembers a sign-in the user has just confirmed, before the app tells the website which ID signs in. A sign-in of
		/// the same code that still waits is replaced, and is not signed.
		/// </summary>
		/// <param name="Request">The scanned sign-in code.</param>
		/// <param name="LegalId">The ID the app tells the website signs in.</param>
		/// <param name="UtcNow">The time now, in UTC.</param>
		/// <returns>The confirmed sign-in, which reports when it is answered.</returns>
		public ConfirmedSignIn Confirm(SignInRequest Request, string LegalId, DateTime UtcNow)
		{
			ConfirmedSignIn SignIn = new(Request, LegalId, UtcNow);
			List<ConfirmedSignIn> Dropped;

			lock (this.synchObject)
			{
				Dropped = this.RemoveExpired(UtcNow);

				if (this.confirmed.TryGetValue(Request.Key, out ConfirmedSignIn? Replaced))
					Dropped.Add(Replaced);

				this.confirmed[Request.Key] = SignIn;
			}

			foreach (ConfirmedSignIn Item in Dropped)
				Item.ReportAnswered(false);

			return SignIn;
		}

		/// <summary>
		/// Takes the confirmed sign-in a signature request completes, if any. Once taken, no other request can complete it.
		/// </summary>
		/// <param name="PetitionId">The request's petition ID.</param>
		/// <param name="ContentToSign">What the request asks to have signed.</param>
		/// <param name="RequestorFullJid">The sender's address, as the petition message names it.</param>
		/// <param name="SignatoryIdentityId">The ID the request asks to sign.</param>
		/// <param name="RequestorApproved">If the requester's ID, as the request carries it, is approved.</param>
		/// <param name="UtcNow">The time now, in UTC.</param>
		/// <returns>The sign-in, which the caller signs and then reports with <see cref="ConfirmedSignIn.ReportAnswered"/>;
		/// or null when the request is to be shown as an ordinary signature request.</returns>
		public ConfirmedSignIn? Take(string? PetitionId, byte[]? ContentToSign, string? RequestorFullJid, string? SignatoryIdentityId,
			bool RequestorApproved, DateTime UtcNow)
		{
			if (string.IsNullOrEmpty(PetitionId))
				return null;

			ConfirmedSignIn? Result = null;
			List<ConfirmedSignIn> Dropped;

			lock (this.synchObject)
			{
				Dropped = this.RemoveExpired(UtcNow);

				if (this.confirmed.TryGetValue(PetitionId, out ConfirmedSignIn? SignIn))
				{
					SignInBindingResult Binding = SignInBinding.Check(SignIn, PetitionId, ContentToSign, RequestorFullJid,
						SignatoryIdentityId, RequestorApproved, UtcNow);

					if (Binding == SignInBindingResult.Bound && SignIn.MarkTaken())
					{
						this.confirmed.Remove(PetitionId);
						Result = SignIn;
					}
				}
			}

			foreach (ConfirmedSignIn Item in Dropped)
				Item.ReportAnswered(false);

			return Result;
		}

		/// <summary>
		/// Forgets a confirmed sign-in that no signature request has taken: the user cancelled, or the website did not ask in
		/// time. It is then never signed.
		/// </summary>
		/// <param name="SignIn">The sign-in.</param>
		/// <returns>If it was still waiting. False when a request took it, or it was forgotten already.</returns>
		public bool Forget(ConfirmedSignIn SignIn)
		{
			bool Removed;

			lock (this.synchObject)
			{
				Removed = this.confirmed.TryGetValue(SignIn.Request.Key, out ConfirmedSignIn? Current) &&
					ReferenceEquals(Current, SignIn) &&
					this.confirmed.Remove(SignIn.Request.Key);
			}

			if (Removed || !SignIn.IsTaken)
				SignIn.ReportAnswered(false);

			return Removed;
		}

		/// <summary>
		/// Removes the sign-ins whose time to be signed has run out. The caller reports them unsigned once outside the lock.
		/// </summary>
		/// <param name="UtcNow">The time now, in UTC.</param>
		/// <returns>The removed sign-ins.</returns>
		private List<ConfirmedSignIn> RemoveExpired(DateTime UtcNow)
		{
			List<ConfirmedSignIn> Expired = [];

			foreach (KeyValuePair<string, ConfirmedSignIn> Pair in this.confirmed)
			{
				if (Pair.Value.Expires <= UtcNow)
					Expired.Add(Pair.Value);
			}

			foreach (ConfirmedSignIn SignIn in Expired)
				this.confirmed.Remove(SignIn.Request.Key);

			return Expired;
		}
	}
}
