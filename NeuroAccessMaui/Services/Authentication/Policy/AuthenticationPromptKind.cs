namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// The kind of prompt the user sees when asked to confirm who they are, which decides its texts.
	/// </summary>
	public enum AuthenticationPromptKind
	{
		/// <summary>
		/// Unlocking the app or a protected action, such as showing the user's ID or paying.
		/// </summary>
		Unlock,

		/// <summary>
		/// Signing something, such as a contract, a petition or an ID application. A signature can't be taken back.
		/// </summary>
		Sign
	}
}
