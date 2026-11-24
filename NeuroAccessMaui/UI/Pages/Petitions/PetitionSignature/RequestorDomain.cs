using NeuroAccessMaui.UI.Pages.Signatures.SignIn;

namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature
{
	/// <summary>
	/// Whether the one who asks for a signature has a website's ID, an ID with a DOMAIN property, and which domain the request
	/// page shows for it. A website's ID is always shown by its domain only, never by the name, photo or other personal details
	/// the ID also holds.
	/// </summary>
	/// <remarks>
	/// The domain shown is the one the ID claims in its DOMAIN property, not the domain of the address the request comes from:
	/// a Neuron's gateway account, which sends the Neuron's requests, normally lives on the broker that issued its ID. The claim
	/// is shown only when it is safe to show: trimmed, a plain domain of at least two labels, without look-alike letters from
	/// another script or invisible characters (see <see cref="SignInRequest.IsPlainDomain"/>), and, when the ID holds several
	/// DOMAIN values, all of them the same, ignoring case. It is shown in lower case, so an upper-case I cannot pass for an l.
	/// Otherwise the page shows no domain and says that a website asks. Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class RequestorDomain
	{
		/// <summary>
		/// The name of the ID property that says which website the ID belongs to.
		/// </summary>
		public const string DomainProperty = "DOMAIN";

		/// <summary>
		/// The longest domain name there is.
		/// </summary>
		private const int maxDomainLength = 253;

		/// <summary>
		/// Creates the result.
		/// </summary>
		/// <param name="IsDomainId">If the ID has a DOMAIN property with a value.</param>
		/// <param name="ShownDomain">The domain the page shows, or null.</param>
		private RequestorDomain(bool IsDomainId, string? ShownDomain)
		{
			this.IsDomainId = IsDomainId;
			this.ShownDomain = ShownDomain;
		}

		/// <summary>
		/// If the ID of the one who asks is a website's: it has a DOMAIN property with a value. The page then shows only a
		/// domain, never the personal details the ID holds.
		/// </summary>
		public bool IsDomainId { get; }

		/// <summary>
		/// The domain the page shows as who asks, in lower case, or null when the ID is not a website's, or its claim is not
		/// safe to show.
		/// </summary>
		public string? ShownDomain { get; }

		/// <summary>
		/// Finds out if the one who asks has a website's ID, and which domain to show for it.
		/// </summary>
		/// <param name="Properties">The properties of the requester's ID, as names and values, or null when the request
		/// carried no ID.</param>
		/// <returns>The result.</returns>
		public static RequestorDomain Of(IEnumerable<(string? Name, string? Value)>? Properties)
		{
			bool IsDomainId = false;
			bool IsShowable = true;
			string? Shown = null;

			if (Properties is not null)
			{
				foreach ((string? Name, string? Value) in Properties)
				{
					if (!IsDomainName(Name) || string.IsNullOrWhiteSpace(Value))
						continue;

					IsDomainId = true;

					string Claim = Value.Trim();
					if (!IsDisplaySafe(Claim))
					{
						IsShowable = false;
						continue;
					}

					// The text is plain ASCII by now, so lower case can't turn a letter from another script into a plain one.
					string Lower = Claim.ToLowerInvariant();

					if (Shown is null)
						Shown = Lower;
					else if (!string.Equals(Shown, Lower, StringComparison.Ordinal))
						IsShowable = false;
				}
			}

			return new RequestorDomain(IsDomainId, IsDomainId && IsShowable ? Shown : null);
		}

		/// <summary>
		/// Gets if a property name reads as DOMAIN: in any case, also with spaces around it, or with letters that only become
		/// DOMAIN in upper case. Every such property counts as a claim to be a website, so the page never shows the personal
		/// details of an ID that makes one.
		/// </summary>
		/// <param name="Name">The property's name.</param>
		/// <returns>If it reads as DOMAIN.</returns>
		public static bool IsDomainName(string? Name)
		{
			return Name is not null &&
				(string.Equals(Name, DomainProperty, StringComparison.OrdinalIgnoreCase) ||
				string.Equals(Name.Trim().ToUpperInvariant(), DomainProperty, StringComparison.Ordinal));
		}

		/// <summary>
		/// Gets if a text is a domain that is safe to show as who asks: a plain domain of at least two labels, see
		/// <see cref="SignInRequest.IsPlainDomain"/>, and no longer than a domain can be.
		/// </summary>
		/// <param name="Domain">The text, trimmed.</param>
		/// <returns>If it is safe to show.</returns>
		public static bool IsDisplaySafe(string? Domain)
		{
			return Domain is not null &&
				Domain.Length <= maxDomainLength &&
				Domain.Contains('.') &&
				SignInRequest.IsPlainDomain(Domain);
		}
	}
}
