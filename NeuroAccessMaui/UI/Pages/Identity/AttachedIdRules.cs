using System.Diagnostics.CodeAnalysis;

namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// Decides if an ID that comes with someone's message, such as a contact request, is theirs: only then may the app name
	/// them by it, on the sheet that sends the user's ID back and anywhere else. Also decides if an ID from someone else holds
	/// together with the provider that signed it.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// <para>
	/// Valid signatures only say that the ID is real, not that the sender owns it. The server refuses an ID forwarded by
	/// someone else only for its own users, so a sender on another server can attach someone else's valid ID. An attached ID
	/// is taken as the sender's only when its own chat address is the sender's.
	/// </para>
	/// <para>
	/// Valid signatures also only say that the provider named in the ID signed it. A provider numbers its IDs in its own
	/// address, and gives them only to accounts on its own server, so an ID whose number or chat address belongs to another
	/// server is not believed, however it is signed. See <see cref="IsIssuedBy"/> for where the server does this.
	/// </para>
	/// </remarks>
	public static class AttachedIdRules
	{
		/// <summary>
		/// The first label of every provider's address. A Neuron server reaches its ID component at <c>legal.</c> followed by
		/// the server's domain, and the subdomain is fixed in the server, not a setting (iotbroker,
		/// <c>Waher.Service.IoTBroker/XmppServerModule.cs</c> line 665: <c>new LegalComponent(this.xmppServer, "legal", ...)</c>).
		/// </summary>
		private const string providerLabel = "legal";

		/// <summary>
		/// Gets if an ID that came with a message counts as the sender's: its signatures are valid, and its own chat address
		/// is the sender's address.
		/// </summary>
		/// <param name="SignaturesValid">If the ID's signatures were checked and found valid.</param>
		/// <param name="IdentityAddress">The chat address in the ID, if any.</param>
		/// <param name="SenderAddress">The address the message came from.</param>
		/// <returns>If the ID is the sender's.</returns>
		public static bool IsChecked(bool SignaturesValid, string? IdentityAddress, string? SenderAddress)
		{
			return SignaturesValid && IsOwnedBy(IdentityAddress, SenderAddress);
		}

		/// <summary>
		/// Gets if an ID belongs to a chat address: the address in the ID is the same, without regard to case or to the
		/// device part after a slash. An ID without an address belongs to nobody.
		/// </summary>
		/// <param name="IdentityAddress">The chat address in the ID, if any.</param>
		/// <param name="ChatAddress">The chat address to compare with.</param>
		/// <returns>If the ID belongs to the address.</returns>
		public static bool IsOwnedBy(string? IdentityAddress, string? ChatAddress)
		{
			string? Own = BareOf(IdentityAddress);
			string? Other = BareOf(ChatAddress);

			return Own is not null && Other is not null && string.Equals(Own, Other, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets if an ID from someone else counts as genuine: it validated, and it holds together with its provider, as
		/// <see cref="IsIssuedBy"/> says.
		/// </summary>
		/// <param name="SignaturesValid">If the ID validated: it is approved and valid now, and its signatures check out.</param>
		/// <param name="IdentityId">The ID's number.</param>
		/// <param name="Provider">The provider named in the ID, which signed it.</param>
		/// <param name="IdentityAddress">The chat address in the ID, if any.</param>
		/// <returns>If the ID is genuine.</returns>
		public static bool IsGenuine(bool SignaturesValid, string? IdentityId, string? Provider, string? IdentityAddress)
		{
			return SignaturesValid && IsIssuedBy(IdentityId, Provider, IdentityAddress);
		}

		/// <summary>
		/// Gets if an ID holds together with the provider named in it: the provider's address is <c>legal.</c> followed by its
		/// server's domain, the ID's number is in exactly that address, and its chat address, if it has one, is an account on
		/// that server, such as <c>alice@example.org</c> for an ID numbered <c>...@legal.example.org</c> by
		/// <c>legal.example.org</c>. Every part must be a plain domain name: no device part, port, at sign, space or empty
		/// label, so no part can route a request somewhere else.
		/// </summary>
		/// <remarks>
		/// This is how the server makes IDs (iotbroker, <c>Waher.Service.IoTBroker/Legal/LegalComponent.cs</c>): only accounts
		/// on the server apply (around line 838, <c>IsServerDomain(e.From.Domain, true)</c>), the chat address must be the
		/// applicant's own (around 945), the provider is the component's address (1050, <c>Identity.Provider =
		/// e.To.Domain</c>), and the number is made from the component's subdomain and the applicant's domain (1078,
		/// <c>ObjectId + "@" + SubdomainSuffixed + e.From.Domain</c>). The server itself takes an account's domain to be the
		/// provider without its first label (3057 and 4412-4413). Waher sends requests for an ID to the domain in its number
		/// (<c>ContractsClient.GetTrustProvider</c>) and asks for the provider's key at the provider's address.
		/// </remarks>
		/// <param name="IdentityId">The ID's number.</param>
		/// <param name="Provider">The provider named in the ID.</param>
		/// <param name="IdentityAddress">The chat address in the ID, if any.</param>
		/// <returns>If the ID's number and address are its provider's.</returns>
		public static bool IsIssuedBy(string? IdentityId, string? Provider, string? IdentityAddress)
		{
			string? Server = ServerDomainOf(Provider);
			if (Server is null)
				return false;

			if (!TrySplitAddress(IdentityId, out string IdDomain) ||
				!string.Equals(IdDomain, Provider, StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}

			if (string.IsNullOrEmpty(IdentityAddress))
				return true;

			return TrySplitAddress(IdentityAddress, out string AddressDomain) &&
				string.Equals(AddressDomain, Server, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets the domain of the server a provider belongs to: the provider's address without its first label, which must be
		/// <c>legal</c>.
		/// </summary>
		/// <param name="Provider">The provider's address, such as <c>legal.example.org</c>.</param>
		/// <returns>The server's domain, such as <c>example.org</c>, or null when the address is not a provider's.</returns>
		public static string? ServerDomainOf(string? Provider)
		{
			if (!IsPlainDomain(Provider))
				return null;

			string Prefix = providerLabel + ".";
			if (!Provider.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
				return null;

			string Server = Provider[Prefix.Length..];
			return IsPlainDomain(Server) ? Server : null;
		}

		/// <summary>
		/// Gets the provider named in an ID's number: the domain after its at sign, when that is a provider's address.
		/// </summary>
		/// <param name="IdentityId">The ID's number.</param>
		/// <returns>The provider's address, or null when the number names none.</returns>
		public static string? ProviderOf(string? IdentityId)
		{
			return TrySplitAddress(IdentityId, out string Domain) && ServerDomainOf(Domain) is not null ? Domain : null;
		}

		/// <summary>
		/// Gets if a text is a plain domain name: labels of ASCII letters, digits and hyphens, one to 63 characters each,
		/// separated by single dots, with nothing else, such as a device part, a port, an at sign or a space.
		/// </summary>
		/// <param name="Domain">The text, if any.</param>
		/// <returns>If it is a plain domain name.</returns>
		public static bool IsPlainDomain([NotNullWhen(true)] string? Domain)
		{
			if (string.IsNullOrEmpty(Domain) || Domain.Length > 253)
				return false;

			foreach (string Label in Domain.Split('.'))
			{
				if (Label.Length == 0 || Label.Length > 63)
					return false;

				foreach (char Ch in Label)
				{
					if (!IsDomainCharacter(Ch))
						return false;
				}
			}

			return true;
		}

		/// <summary>
		/// Decides if a chat message that a server or a service forwards with a quick-login reference is filed under the chat
		/// address in the referenced ID, rather than under the address it came from. It is only when the message comes from
		/// the ID's provider or from the server of the ID's address, the ID is genuine, and the reference names the same
		/// address.
		/// </summary>
		/// <param name="SenderAddress">The bare address the message came from, which must be a server or a service.</param>
		/// <param name="SignaturesValid">If the referenced ID validated, without downloading its attachments.</param>
		/// <param name="IdentityId">The referenced ID's number.</param>
		/// <param name="Provider">The provider named in the referenced ID.</param>
		/// <param name="IdentityAddress">The chat address in the referenced ID, if any.</param>
		/// <param name="ReferencedAddress">The address the reference itself names.</param>
		/// <returns>If the message is filed under the ID's address.</returns>
		public static bool AcceptsQuickLoginReference(string? SenderAddress, bool SignaturesValid, string? IdentityId, string? Provider,
			string? IdentityAddress, string? ReferencedAddress)
		{
			if (string.IsNullOrEmpty(IdentityAddress) || !IsGenuine(SignaturesValid, IdentityId, Provider, IdentityAddress))
				return false;

			if (!string.Equals(IdentityAddress, ReferencedAddress, StringComparison.OrdinalIgnoreCase))
				return false;

			if (!IsPlainDomain(SenderAddress))
				return false;

			return string.Equals(SenderAddress, Provider, StringComparison.OrdinalIgnoreCase) ||
				string.Equals(SenderAddress, ServerDomainOf(Provider), StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Splits an ID number or a bare chat address at its one at sign. The part before must be a plain name, without spaces,
		/// slashes or the other characters a chat address can't have, and the part after a plain domain name.
		/// </summary>
		/// <param name="Address">The ID number or address, if any.</param>
		/// <param name="Domain">The domain after the at sign.</param>
		/// <returns>If the text is such an address.</returns>
		private static bool TrySplitAddress(string? Address, out string Domain)
		{
			Domain = string.Empty;

			if (string.IsNullOrEmpty(Address))
				return false;

			int At = Address.IndexOf('@');
			if (At <= 0 || At != Address.LastIndexOf('@'))
				return false;

			for (int i = 0; i < At; i++)
			{
				if (!IsLocalCharacter(Address[i]))
					return false;
			}

			string After = Address[(At + 1)..];
			if (!IsPlainDomain(After))
				return false;

			Domain = After;
			return true;
		}

		/// <summary>
		/// Gets if a character can be part of a plain domain name: an ASCII letter or digit, or a hyphen.
		/// </summary>
		/// <param name="Ch">The character.</param>
		/// <returns>If it can.</returns>
		private static bool IsDomainCharacter(char Ch)
		{
			return Ch is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9') or '-';
		}

		/// <summary>
		/// Gets if a character can be part of the name before the at sign: anything but a space, a control character, or the
		/// characters a chat address can't have there.
		/// </summary>
		/// <param name="Ch">The character.</param>
		/// <returns>If it can.</returns>
		private static bool IsLocalCharacter(char Ch)
		{
			return !char.IsWhiteSpace(Ch) && !char.IsControl(Ch) && Ch is not ('/' or ':' or '"' or '&' or '\'' or '<' or '>' or '@');
		}

		/// <summary>
		/// Gets the bare form of a chat address: trimmed, and without the device part after a slash.
		/// </summary>
		/// <param name="Address">The address, if any.</param>
		/// <returns>The bare address, or null when there is none.</returns>
		private static string? BareOf(string? Address)
		{
			if (string.IsNullOrWhiteSpace(Address))
				return null;

			string Bare = Address.Trim();

			int Slash = Bare.IndexOf('/');
			if (Slash >= 0)
				Bare = Bare[..Slash];

			return Bare.Length == 0 ? null : Bare;
		}
	}
}
