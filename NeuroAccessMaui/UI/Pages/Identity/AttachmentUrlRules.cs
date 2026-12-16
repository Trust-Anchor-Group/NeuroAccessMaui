namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// Decides where the app may download a file attached to an ID or a contract, such as a photo: only from the provider's
	/// own server, at the address the server gives that very file.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// <para>
	/// A file's address is not covered by any signature, and when a server asks the app to sign in for a file, the app signs
	/// with the user's keys, whatever the server. So an address on any other server is never used.
	/// </para>
	/// <para>
	/// The server gives a file the address <c>https://&lt;server&gt;/Attachments/&lt;file id&gt;</c> (iotbroker,
	/// <c>Waher.Service.IoTBroker/Legal/Identity/LegalIdentity.cs</c> line 448 and <c>Legal/Contracts/Contract.cs</c> line 2052,
	/// through <c>Gateway.GetUrl</c>, which uses the server's domain, and https when the server has a certificate:
	/// <c>Waher.IoTGateway/Gateway.cs</c> 5163-5191). That domain is also the chat server's, the one its provider serves
	/// (<c>Waher.Service.IoTBroker/XmppServerModule.cs</c> 597, <c>XmppServer.Create(Gateway.Domain, ...)</c>), so the user's
	/// own ID's files pass as well. An ID's file is numbered in its provider's address
	/// (<c>Legal/LegalComponent.cs</c> 4123, <c>AttachmentId + "@" + UploadingIdentity.Provider</c>), and that number is
	/// covered by the ID's signatures.
	/// </para>
	/// <para>
	/// Remaining risk: a provider's own server is still the attacker's when the attacker runs the provider. Waher's sign-in
	/// for a file (<c>ContractsClient.GetAttachmentAsync</c>) signs the server's challenge with the user's keys without
	/// binding the signature to that server, so a rogue provider serving its own genuine ID can still obtain a signature and
	/// pass it on. Photos of IDs and contracts from other providers are still loaded despite this, until Waher binds the
	/// signature to the server.
	/// </para>
	/// </remarks>
	public static class AttachmentUrlRules
	{
		/// <summary>
		/// The path under which the server gives files.
		/// </summary>
		private const string attachmentsPath = "/Attachments/";

		/// <summary>
		/// Gets if a file attached to an ID may be downloaded from its address: the address is https, on the provider's server
		/// or the provider itself, and is exactly the path the server gives the file, and the file is numbered in the
		/// provider's address.
		/// </summary>
		/// <param name="Url">The file's address.</param>
		/// <param name="AttachmentId">The file's number, which the ID's signatures cover.</param>
		/// <param name="Provider">The provider named in the ID.</param>
		/// <returns>If the file may be downloaded.</returns>
		public static bool IsAtIdProvider(string? Url, string? AttachmentId, string? Provider)
		{
			if (string.IsNullOrEmpty(AttachmentId) || string.IsNullOrEmpty(Provider) ||
				!AttachmentId.EndsWith("@" + Provider, StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}

			return IsAtProvider(Url, AttachmentId, Provider);
		}

		/// <summary>
		/// Gets if a file attached to a contract may be downloaded from its address: the address is https, on the contract's
		/// provider's server or the provider itself, and is exactly the path the server gives the file.
		/// </summary>
		/// <param name="Url">The file's address.</param>
		/// <param name="AttachmentId">The file's number.</param>
		/// <param name="Provider">The contract's provider.</param>
		/// <returns>If the file may be downloaded.</returns>
		public static bool IsAtContractProvider(string? Url, string? AttachmentId, string? Provider)
		{
			return IsAtProvider(Url, AttachmentId, Provider);
		}

		/// <summary>
		/// Gets if an address is the one the provider's server gives a file.
		/// </summary>
		/// <param name="Url">The file's address.</param>
		/// <param name="AttachmentId">The file's number.</param>
		/// <param name="Provider">The provider.</param>
		/// <returns>If it is.</returns>
		private static bool IsAtProvider(string? Url, string? AttachmentId, string? Provider)
		{
			string? Server = AttachedIdRules.ServerDomainOf(Provider);
			if (Server is null || string.IsNullOrEmpty(AttachmentId) || string.IsNullOrEmpty(Url))
				return false;

			if (!Uri.TryCreate(Url, UriKind.Absolute, out Uri? Parsed) ||
				!string.Equals(Parsed.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
				!string.IsNullOrEmpty(Parsed.UserInfo) ||
				!string.IsNullOrEmpty(Parsed.Query) ||
				!string.IsNullOrEmpty(Parsed.Fragment))
			{
				return false;
			}

			if (!string.Equals(Parsed.Host, Server, StringComparison.OrdinalIgnoreCase) &&
				!string.Equals(Parsed.Host, Provider, StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}

			string Path = Uri.UnescapeDataString(Parsed.AbsolutePath);
			return string.Equals(Path, attachmentsPath + AttachmentId, StringComparison.OrdinalIgnoreCase);
		}
	}
}
