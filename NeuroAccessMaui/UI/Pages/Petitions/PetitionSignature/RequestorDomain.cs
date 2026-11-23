using NeuroAccessMaui.UI.Pages.Signatures.SignIn;

namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature
{
	/// <summary>
	/// Who asks for a signature, when their ID claims to belong to a website: it has a DOMAIN property. When that claim is
	/// confirmed, the request page shows only the domain, never the personal details the ID also holds, such as a name, birth
	/// date or address. When it is not, the page shows the one who asks as any other person, and warns.
	/// </summary>
	/// <remarks>
	/// The domain is the one the request comes from: the domain of the sender's address, as the petition message names it. The
	/// trust provider that passed the petition on writes that address: the user's own, or the one that issued the requester's
	/// ID. The DOMAIN in the ID is the requester's claim. A broker checks it against DNS only when the ID is applied for over
	/// XMPP. An ID applied for through the Agent API is not checked, and always holds an AGENT property, which an ID applied
	/// for over XMPP never may. The claim counts as confirmed only when all of these hold:
	/// <list type="bullet">
	/// <item>The ID is approved, as the request states it.</item>
	/// <item>The ID has no property that reads as AGENT, so it was not applied for through the Agent API.</item>
	/// <item>The sender's domain is a plain domain of at least two labels, without look-alike letters from another
	/// script.</item>
	/// <item>Every property that reads as DOMAIN is named exactly DOMAIN, in capitals, since the server finds it by a
	/// comparison that depends on its culture, and its value is exactly that domain, without spaces around it.</item>
	/// <item>The ID was issued by the trust provider at that domain itself or at legal.&lt;domain&gt;, such as
	/// legal.example.com for example.com, so a provider elsewhere, or for a parent domain, cannot vouch for it.</item>
	/// </list>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class RequestorDomain
	{
		/// <summary>
		/// The name of the ID property that says which website the ID belongs to.
		/// </summary>
		public const string DomainProperty = "DOMAIN";

		/// <summary>
		/// The name of the ID property that every ID applied for through the Agent API holds.
		/// </summary>
		public const string AgentProperty = "AGENT";

		/// <summary>
		/// The label of a broker's trust provider under its domain.
		/// </summary>
		private const string providerLabel = "legal.";

		/// <summary>
		/// Creates the result.
		/// </summary>
		/// <param name="IsDomainId">If the ID has a DOMAIN property.</param>
		/// <param name="Domain">The domain the request comes from.</param>
		/// <param name="IsConfirmed">If the ID's DOMAIN is confirmed as that domain.</param>
		private RequestorDomain(bool IsDomainId, string Domain, bool IsConfirmed)
		{
			this.IsDomainId = IsDomainId;
			this.Domain = Domain;
			this.IsConfirmed = IsConfirmed;
		}

		/// <summary>
		/// If the ID of the one who asks claims a website: it has a DOMAIN property with a value.
		/// </summary>
		public bool IsDomainId { get; }

		/// <summary>
		/// The domain the request comes from, as the petition message names it, or an empty text when it is not known.
		/// </summary>
		public string Domain { get; }

		/// <summary>
		/// If <see cref="Domain"/> can be shown as it is: a plain domain, see <see cref="SignInRequest.IsPlainDomain"/>.
		/// </summary>
		public bool IsDomainPlain => SignInRequest.IsPlainDomain(this.Domain);

		/// <summary>
		/// If the ID's DOMAIN is confirmed as <see cref="Domain"/>, so the page shows only the domain.
		/// </summary>
		public bool IsConfirmed { get; }

		/// <summary>
		/// Finds out if a signature request comes from an ID that claims a website, and if the claim is confirmed.
		/// </summary>
		/// <param name="Properties">The properties of the requester's ID, as names and values, or null when the request
		/// carried no ID.</param>
		/// <param name="RequestorIdentityId">The ID's identifier, in the form local part @ trust provider.</param>
		/// <param name="IsApproved">If the ID is approved, as the request states it.</param>
		/// <param name="RequestorFullJid">The sender's address, as the petition message names it.</param>
		/// <returns>The result.</returns>
		public static RequestorDomain Of(IEnumerable<(string? Name, string? Value)>? Properties, string? RequestorIdentityId,
			bool IsApproved, string? RequestorFullJid)
		{
			string Domain = SignInRequest.DomainOf(RequestorFullJid);
			List<string> Claimed = [];
			bool HasInexactName = false;
			bool IsAgentId = false;

			if (Properties is not null)
			{
				foreach ((string? Name, string? Value) in Properties)
				{
					if (ReadsAs(Name, AgentProperty))
						IsAgentId = true;

					if (!IsDomainName(Name) || string.IsNullOrWhiteSpace(Value))
						continue;

					Claimed.Add(Value);

					if (!string.Equals(Name, DomainProperty, StringComparison.Ordinal))
						HasInexactName = true;
				}
			}

			if (Claimed.Count == 0)
				return new RequestorDomain(false, Domain, false);

			bool IsConfirmed = IsApproved &&
				!IsAgentId &&
				!HasInexactName &&
				SignInRequest.IsPlainDomain(Domain) &&
				Domain.Contains('.') &&
				IsProviderFor(ProviderOf(RequestorIdentityId), Domain) &&
				Claimed.All(Claim => string.Equals(Claim, Domain, StringComparison.OrdinalIgnoreCase));

			return new RequestorDomain(true, Domain, IsConfirmed);
		}

		/// <summary>
		/// Gets if a property name reads as DOMAIN: in any case, also with spaces around it, or with letters that only become
		/// DOMAIN in upper case. A page that names someone without their claimed domain leaves out all of these.
		/// </summary>
		/// <param name="Name">The property's name.</param>
		/// <returns>If it reads as DOMAIN.</returns>
		public static bool IsDomainName(string? Name)
		{
			return ReadsAs(Name, DomainProperty);
		}

		/// <summary>
		/// Gets if a property name reads as another: equal to it ignoring case, also with spaces around it, or with letters that
		/// only become it in upper case.
		/// </summary>
		/// <param name="Name">The property's name.</param>
		/// <param name="Expected">The name it is compared with, in capitals.</param>
		/// <returns>If it reads as the expected name.</returns>
		private static bool ReadsAs(string? Name, string Expected)
		{
			return Name is not null &&
				(string.Equals(Name, Expected, StringComparison.OrdinalIgnoreCase) ||
				string.Equals(Name.Trim().ToUpperInvariant(), Expected, StringComparison.Ordinal));
		}

		/// <summary>
		/// Gets the trust provider that issued an ID: the part after the @ of its identifier.
		/// </summary>
		/// <param name="IdentityId">The ID's identifier.</param>
		/// <returns>The provider's address, or an empty text.</returns>
		private static string ProviderOf(string? IdentityId)
		{
			if (string.IsNullOrWhiteSpace(IdentityId))
				return string.Empty;

			int At = IdentityId.IndexOf('@');
			return At < 0 ? string.Empty : IdentityId[(At + 1)..];
		}

		/// <summary>
		/// Gets if a trust provider is the broker's own for a domain: the domain itself, or legal.&lt;domain&gt;.
		/// </summary>
		/// <param name="Provider">The provider's address.</param>
		/// <param name="Domain">The domain.</param>
		/// <returns>If the provider is the domain's own.</returns>
		private static bool IsProviderFor(string Provider, string Domain)
		{
			if (Provider.Length == 0 || Domain.Length == 0)
				return false;

			return string.Equals(Provider, Domain, StringComparison.OrdinalIgnoreCase) ||
				string.Equals(Provider, providerLabel + Domain, StringComparison.OrdinalIgnoreCase);
		}
	}
}
