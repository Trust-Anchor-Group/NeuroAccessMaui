using System.Xml;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Represents the transferable invitation payload (account credentials, the provider and optional legal identity).
	/// </summary>
	/// <remarks>
	/// It holds the account's password and the provider's key and secret, so it is never logged.
	/// </remarks>
	internal sealed class OnboardingTransferContext
	{
		/// <summary>
		/// Creates the payload of a move from an old phone.
		/// </summary>
		/// <param name="AccountName">The username of the account.</param>
		/// <param name="Password">The password, as the invitation gives it.</param>
		/// <param name="PasswordMethod">The password hashing method.</param>
		/// <param name="LegalIdDefinition">The old phone's keys, if any.</param>
		/// <param name="Domain">The account's provider.</param>
		/// <param name="ApiKey">The provider's key for making accounts, or an empty string.</param>
		/// <param name="ApiSecret">The provider's secret for making accounts, or an empty string.</param>
		public OnboardingTransferContext(string AccountName, string Password, string PasswordMethod, XmlElement? LegalIdDefinition,
			string Domain, string ApiKey, string ApiSecret)
		{
			this.AccountName = AccountName;
			this.Password = Password;
			this.PasswordMethod = PasswordMethod;
			this.LegalIdDefinition = LegalIdDefinition;
			this.Domain = Domain;
			this.ApiKey = ApiKey;
			this.ApiSecret = ApiSecret;
		}

		/// <summary>
		/// Gets the username provided by the transfer.
		/// </summary>
		public string AccountName { get; }

		/// <summary>
		/// Gets the password provided by the transfer (as supplied in the invitation payload).
		/// </summary>
		public string Password { get; }

		/// <summary>
		/// Gets the password hashing method declared in the invitation payload.
		/// </summary>
		public string PasswordMethod { get; }

		/// <summary>
		/// Gets the optional legal identity definition embedded in the transfer.
		/// </summary>
		public XmlElement? LegalIdDefinition { get; }

		/// <summary>
		/// Gets the account's provider.
		/// </summary>
		public string Domain { get; }

		/// <summary>
		/// Gets the provider's key for making accounts, or an empty string.
		/// </summary>
		public string ApiKey { get; }

		/// <summary>
		/// Gets the provider's secret for making accounts, or an empty string.
		/// </summary>
		public string ApiSecret { get; }

		/// <summary>
		/// Gets a value indicating whether the transfer contains an approved legal identity payload.
		/// </summary>
		public bool HasLegalIdentity => this.LegalIdDefinition is not null;
	}
}
