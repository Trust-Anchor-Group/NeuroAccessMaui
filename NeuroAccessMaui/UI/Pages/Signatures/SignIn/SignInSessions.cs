namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// Remembers the website sign-ins the user has started by scanning a code, so that the website's signature request opens in
	/// place of the page that waits for it, and a request that comes after the user cancelled does not pop up.
	/// </summary>
	/// <remarks>
	/// <para>
	/// A signature request belongs to a started sign-in when its petition ID is the code's key and what it asks to sign is the
	/// key's bytes, which is how the website's server makes its sign-in request; see <see cref="SignInRequest.IsSignInPetition"/>.
	/// The sender is not compared with the address in the code: the server sends the request from its gateway account, which
	/// can live on another domain than the one the code names. Matching decides only which page opens and what Back returns
	/// to. Nothing is signed here: every request opens the signature request page, which names who asks from their own ID, and
	/// signing there takes the user's tap and the PIN or a strong fingerprint or face check.
	/// </para>
	/// <para>
	/// A sign-in is forgotten <see cref="Memory"/> after it last changed, so a request the phone gets late, for example after
	/// being offline, still does not pop up after the user cancelled. At most <see cref="MaxKept"/> sign-ins are kept; those
	/// that no longer wait are forgotten first, the ones that changed longest ago before the others. Plain .NET without MAUI,
	/// so unit tests can link it.
	/// </para>
	/// </remarks>
	public sealed class SignInSessions
	{
		/// <summary>
		/// How long a sign-in is remembered after it last changed. The server forgets a sign-in code five minutes after it
		/// made it, but a phone that was offline can get its request much later.
		/// </summary>
		public static readonly TimeSpan Memory = TimeSpan.FromHours(1);

		/// <summary>
		/// The most sign-ins remembered at once.
		/// </summary>
		public const int MaxKept = 100;

		private readonly Dictionary<string, StartedSignIn> started = new(StringComparer.Ordinal);
		private readonly object synchObject = new();

		/// <summary>
		/// The sign-ins started in this run of the app.
		/// </summary>
		public static SignInSessions Shared { get; } = new();

		/// <summary>
		/// Remembers that the user started a sign-in, before the app tells the website which ID signs in, since the server
		/// sends its signature request before it answers that message. A sign-in of the same code that still waits is used
		/// again, and is remembered from now on.
		/// </summary>
		/// <param name="Request">The scanned code.</param>
		/// <param name="UtcNow">The time now, in UTC.</param>
		/// <returns>The started sign-in, which waits for the website's signature request.</returns>
		public StartedSignIn Start(SignInRequest Request, DateTime UtcNow)
		{
			lock (this.synchObject)
			{
				this.Forget(UtcNow);

				if (this.started.TryGetValue(Request.Key, out StartedSignIn? Found) && Found.State == StartedSignInState.Waiting)
				{
					Found.Changed = UtcNow;
					return Found;
				}

				this.started.Remove(Request.Key);
				this.MakeRoom();

				StartedSignIn SignIn = new(Request, UtcNow);
				this.started[Request.Key] = SignIn;

				return SignIn;
			}
		}

		/// <summary>
		/// Decides what happens with a signature request that arrives: it opens in place of the waiting page of the sign-in it
		/// belongs to, it opens as any other request, or no page opens because the user cancelled its sign-in or it has opened
		/// already.
		/// </summary>
		/// <param name="PetitionId">The request's petition ID.</param>
		/// <param name="ContentToSign">What the request asks to have signed.</param>
		/// <param name="UtcNow">The time now, in UTC.</param>
		/// <param name="SignIn">The sign-in the request belongs to, for <see cref="SignInPetitionRoute.HandOver"/> and
		/// <see cref="SignInPetitionRoute.Quiet"/>; else null.</param>
		/// <returns>What happens with the request.</returns>
		public SignInPetitionRoute Route(string? PetitionId, byte[]? ContentToSign, DateTime UtcNow, out StartedSignIn? SignIn)
		{
			SignIn = null;

			if (string.IsNullOrEmpty(PetitionId) || !SignInRequest.IsSignInPetition(PetitionId, ContentToSign))
				return SignInPetitionRoute.Ordinary;

			lock (this.synchObject)
			{
				this.Forget(UtcNow);

				if (!this.started.TryGetValue(PetitionId, out StartedSignIn? Found))
					return SignInPetitionRoute.Ordinary;

				switch (Found.State)
				{
					case StartedSignInState.Waiting:
						Found.State = StartedSignInState.Opened;
						Found.Changed = UtcNow;
						SignIn = Found;
						return SignInPetitionRoute.HandOver;

					case StartedSignInState.Released:
						// The waiting page has gone, so the request opens as any other. A repeat of it does not.
						Found.State = StartedSignInState.Opened;
						Found.Changed = UtcNow;
						return SignInPetitionRoute.Ordinary;

					default:
						SignIn = Found;
						return SignInPetitionRoute.Quiet;
				}
			}
		}

		/// <summary>
		/// Records that the user closed the waiting page before the website's signature request came. A request that comes
		/// later then waits under Needs you, and no page pops up.
		/// </summary>
		/// <param name="SignIn">The sign-in.</param>
		/// <param name="UtcNow">The time now, in UTC.</param>
		/// <returns>If it was still waiting.</returns>
		public bool Cancel(StartedSignIn SignIn, DateTime UtcNow)
		{
			return this.Leave(SignIn, StartedSignInState.Cancelled, UtcNow);
		}

		/// <summary>
		/// Records that another signature request took the waiting page's place. The website's request still opens when it
		/// comes, as any other request does.
		/// </summary>
		/// <param name="SignIn">The sign-in.</param>
		/// <param name="UtcNow">The time now, in UTC.</param>
		/// <returns>If it was still waiting.</returns>
		public bool Release(StartedSignIn SignIn, DateTime UtcNow)
		{
			return this.Leave(SignIn, StartedSignInState.Released, UtcNow);
		}

		/// <summary>
		/// Moves a sign-in that still waits to another state.
		/// </summary>
		/// <param name="SignIn">The sign-in.</param>
		/// <param name="State">The new state.</param>
		/// <param name="UtcNow">The time now, in UTC.</param>
		/// <returns>If it was still waiting.</returns>
		private bool Leave(StartedSignIn SignIn, StartedSignInState State, DateTime UtcNow)
		{
			lock (this.synchObject)
			{
				if (SignIn.State != StartedSignInState.Waiting)
					return false;

				SignIn.State = State;
				SignIn.Changed = UtcNow;

				return true;
			}
		}

		/// <summary>
		/// Forgets sign-ins until there is room for one more under <see cref="MaxKept"/>: those that no longer wait first, and
		/// among them the ones that changed longest ago. The caller holds the lock.
		/// </summary>
		private void MakeRoom()
		{
			while (this.started.Count >= MaxKept)
			{
				KeyValuePair<string, StartedSignIn> Oldest = this.started
					.OrderBy(Pair => Pair.Value.State == StartedSignInState.Waiting)
					.ThenBy(Pair => Pair.Value.Changed)
					.First();

				this.started.Remove(Oldest.Key);
			}
		}

		/// <summary>
		/// Forgets the sign-ins that last changed <see cref="Memory"/> ago or more. The caller holds the lock.
		/// </summary>
		/// <param name="UtcNow">The time now, in UTC.</param>
		private void Forget(DateTime UtcNow)
		{
			List<string> Old = [];

			foreach (KeyValuePair<string, StartedSignIn> Pair in this.started)
			{
				if (Pair.Value.Changed + Memory <= UtcNow)
					Old.Add(Pair.Key);
			}

			foreach (string Key in Old)
				this.started.Remove(Key);
		}
	}
}
