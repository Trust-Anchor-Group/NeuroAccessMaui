namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// Remembers the website sign-ins the user started in the last few minutes, so that a signature petition is shown as a
	/// sign-in only when it completes one of them.
	/// </summary>
	/// <remarks>
	/// The server starts the second step of a sign-in when the app sends it the key from the code: it sends a signature
	/// petition from its own account, whose petition ID is that key and whose content is the key's bytes. Anyone can send a
	/// petition of that form, so a petition counts as a sign-in only when its ID is the key of a sign-in the user agreed to,
	/// its content matches the key, and its sender belongs to the address the app sent the key to. Plain .NET without MAUI,
	/// so unit tests can link it.
	/// </remarks>
	public sealed class SignInSessions
	{
		private static readonly TimeSpan lifetime = TimeSpan.FromMinutes(5);

		private readonly Dictionary<string, Started> started = new(StringComparer.Ordinal);
		private readonly object synchObject = new();

		/// <summary>
		/// The sign-ins started in this run of the app.
		/// </summary>
		public static SignInSessions Shared { get; } = new();

		/// <summary>
		/// Remembers a sign-in the user agreed to, before the app sends its key.
		/// </summary>
		/// <param name="Request">The sign-in.</param>
		/// <param name="UtcNow">The time now, in UTC.</param>
		public void Start(SignInRequest Request, DateTime UtcNow)
		{
			lock (this.synchObject)
			{
				this.RemoveExpired(UtcNow);
				this.started[Request.Key] = new Started(Request, UtcNow + lifetime);
			}
		}

		/// <summary>
		/// Forgets a sign-in, once it is answered or could not be started.
		/// </summary>
		/// <param name="Key">The sign-in's key, which is also the petition ID of its second step.</param>
		public void Forget(string? Key)
		{
			if (string.IsNullOrEmpty(Key))
				return;

			lock (this.synchObject)
				this.started.Remove(Key);
		}

		/// <summary>
		/// Finds the sign-in a signature petition completes, if any.
		/// </summary>
		/// <param name="PetitionId">The petition's ID.</param>
		/// <param name="ContentToSign">What the petition asks to have signed.</param>
		/// <param name="RequestorFullJid">The sender's address, as the user's server gives it.</param>
		/// <param name="UtcNow">The time now, in UTC.</param>
		/// <returns>The sign-in, or null when the petition is no sign-in the user started.</returns>
		public SignInRequest? Find(string? PetitionId, byte[]? ContentToSign, string? RequestorFullJid, DateTime UtcNow)
		{
			if (PetitionId is null || !SignInRequest.IsSignInPetition(PetitionId, ContentToSign))
				return null;

			lock (this.synchObject)
			{
				this.RemoveExpired(UtcNow);

				if (!this.started.TryGetValue(PetitionId, out Started? Entry) || !Entry.Request.IsFrom(RequestorFullJid))
					return null;

				return Entry.Request;
			}
		}

		/// <summary>
		/// Forgets the sign-ins that were started too long ago.
		/// </summary>
		/// <param name="UtcNow">The time now, in UTC.</param>
		private void RemoveExpired(DateTime UtcNow)
		{
			List<string>? Expired = null;

			foreach (KeyValuePair<string, Started> Pair in this.started)
			{
				if (Pair.Value.Expires <= UtcNow)
					(Expired ??= []).Add(Pair.Key);
			}

			if (Expired is null)
				return;

			foreach (string Key in Expired)
				this.started.Remove(Key);
		}

		/// <summary>
		/// A sign-in the user started, and when it is forgotten.
		/// </summary>
		/// <param name="Request">The sign-in.</param>
		/// <param name="Expires">When it is forgotten, in UTC.</param>
		private sealed record Started(SignInRequest Request, DateTime Expires);
	}
}
