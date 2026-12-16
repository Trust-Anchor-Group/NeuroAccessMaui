namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// The answer to checking a code sent by text message or email.
	/// </summary>
	/// <param name="State">What the check means for the code entry: <see cref="CodeEntryState.Accepted"/>,
	/// <see cref="CodeEntryState.Wrong"/>, <see cref="CodeEntryState.Expired"/> or <see cref="CodeEntryState.Failed"/>.</param>
	/// <param name="Domain">For an accepted phone number, the domain of the provider the service chose.</param>
	/// <param name="Key">For an accepted phone number, the key that lets the app create an account at the provider.</param>
	/// <param name="Secret">For an accepted phone number, the secret that goes with <paramref name="Key"/>.</param>
	/// <param name="IsTemporary">For an accepted phone number, if it is a test number with a temporary code.</param>
	public sealed record CodeCheckResult(CodeEntryState State, string Domain = "", string Key = "", string Secret = "", bool IsTemporary = false)
	{
		/// <summary>
		/// If the code was right.
		/// </summary>
		public bool IsAccepted => this.State == CodeEntryState.Accepted;
	}
}
