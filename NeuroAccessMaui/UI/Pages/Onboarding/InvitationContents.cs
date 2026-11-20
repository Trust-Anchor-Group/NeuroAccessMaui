using System.Xml;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// What an invite code or a code from an old phone sets up: the provider, and for a move from an old phone, the account
	/// and the ID. Nothing is applied until the user agrees.
	/// </summary>
	/// <param name="Domain">The provider's domain, never empty.</param>
	/// <param name="ApiKey">The key that lets the app create an account at the provider, or an empty string.</param>
	/// <param name="ApiSecret">The secret that goes with <paramref name="ApiKey"/>, or an empty string.</param>
	/// <param name="AccountName">For a move from an old phone, the account's username, otherwise an empty string.</param>
	/// <param name="Password">For a move from an old phone, the account's password, otherwise an empty string.</param>
	/// <param name="PasswordMethod">For a move from an old phone, how the password is hashed, otherwise an empty string.</param>
	/// <param name="LegalIdentity">For a move from an old phone, the ID that comes with the account, if any.</param>
	public sealed record InvitationContents(
		string Domain,
		string ApiKey,
		string ApiSecret,
		string AccountName,
		string Password,
		string PasswordMethod,
		XmlElement? LegalIdentity)
	{
		/// <summary>
		/// If the code moves an account from an old phone, rather than only choosing a provider.
		/// </summary>
		public bool IsTransfer => this.AccountName.Length > 0;
	}
}
