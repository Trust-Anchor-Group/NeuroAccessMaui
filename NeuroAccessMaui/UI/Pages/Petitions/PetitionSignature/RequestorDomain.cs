using System.Globalization;
using NeuroAccessMaui.UI.Pages.Signatures.SignIn;

namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature
{
	/// <summary>
	/// Whether the one who asks for a signature has a website's ID, and which domain the request page shows for it. A
	/// website's ID is shown by its domain only, never by the name, photo or other personal details it also holds.
	/// </summary>
	/// <remarks>
	/// <para>
	/// An ID is a website's when it has a property named DOMAIN, in any case of plain ASCII letters but otherwise exactly, and
	/// every such property holds a valid host name, all the same one. A valid host name has no white space or invisible
	/// characters anywhere. It is mapped to its ASCII form with <see cref="IdnMapping.GetAscii(string)"/>, so a name in
	/// another script shows as its xn-- form and never as letters that look like another domain's, and that form must be a
	/// plain domain of at least two labels, see <see cref="SignInRequest.IsPlainDomain"/>. It is shown in lower case.
	/// </para>
	/// <para>
	/// The domain shown is the one the ID claims, not the domain of the address the request comes from: a Neuron's gateway
	/// account, which sends the Neuron's requests, normally lives on the broker that issued its ID. Any other ID is a person's
	/// or an organization's, and is shown by its name; a name made for it leaves out every property that reads as DOMAIN in
	/// any spelling, see <see cref="ReadsAsDomain"/>. Plain .NET without MAUI, so unit tests can link it.
	/// </para>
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
		/// The longest label of a domain name there is.
		/// </summary>
		private const int maxLabelLength = 63;

		/// <summary>
		/// Creates the result.
		/// </summary>
		/// <param name="ShownDomain">The domain the page shows, or null when the ID is not a website's.</param>
		private RequestorDomain(string? ShownDomain)
		{
			this.ShownDomain = ShownDomain;
		}

		/// <summary>
		/// If the ID of the one who asks is a website's. The page then shows only <see cref="ShownDomain"/>, never the
		/// personal details the ID holds.
		/// </summary>
		public bool IsDomainId => this.ShownDomain is not null;

		/// <summary>
		/// The domain the page shows as who asks, in its ASCII form and lower case, or null when the ID is not a website's.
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
			string? Shown = null;

			if (Properties is null)
				return new RequestorDomain(null);

			foreach ((string? Name, string? Value) in Properties)
			{
				if (!IsDomainProperty(Name))
					continue;

				// Every DOMAIN property must hold a valid host name, and all the same one; else the ID is shown as a person's.
				string? Host = HostName(Value);
				if (Host is null || (Shown is not null && !string.Equals(Shown, Host, StringComparison.Ordinal)))
					return new RequestorDomain(null);

				Shown = Host;
			}

			return new RequestorDomain(Shown);
		}

		/// <summary>
		/// Gets if a property is the one that says which website an ID belongs to: named DOMAIN, in any case of plain ASCII
		/// letters, with nothing around it.
		/// </summary>
		/// <param name="Name">The property's name.</param>
		/// <returns>If it is the DOMAIN property.</returns>
		public static bool IsDomainProperty(string? Name)
		{
			return Name is not null &&
				Name.All(char.IsAscii) &&
				string.Equals(Name, DomainProperty, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets the host name a DOMAIN value holds, in the form the page shows it: its ASCII form, in lower case.
		/// </summary>
		/// <param name="Value">The value, as the ID holds it.</param>
		/// <returns>The host name, or null when the value is not a valid host name: it is empty, holds white space or invisible
		/// characters anywhere, can't be mapped to ASCII, or its ASCII form is not a plain domain of at least two labels.</returns>
		public static string? HostName(string? Value)
		{
			if (string.IsNullOrEmpty(Value) || Value.Any(IsSpaceOrHidden))
				return null;

			string Ascii;

			try
			{
				IdnMapping Mapping = new() { UseStd3AsciiRules = true };
				Ascii = Mapping.GetAscii(Value);
			}
			catch (ArgumentException)
			{
				return null;
			}

			// The ASCII form is checked before lower case, so lower case can't turn a letter from another script into a plain one.
			return IsDisplaySafe(Ascii) ? Ascii.ToLowerInvariant() : null;
		}

		/// <summary>
		/// Gets if a property name reads as DOMAIN in any spelling: in any case, with spaces around it, or with letters that only
		/// become DOMAIN in upper case. A name made for a person leaves such properties out, so a claimed domain never shows as
		/// part of who asks, as in "bank.example (Mallory)".
		/// </summary>
		/// <param name="Name">The property's name.</param>
		/// <returns>If it reads as DOMAIN.</returns>
		public static bool ReadsAsDomain(string? Name)
		{
			if (Name is null)
				return false;

			// The dotless and the dotted I become a plain I in upper case under Turkish and Azeri rules, which the invariant
			// rules leave alone, so they are folded to plain letters first.
			string Folded = Name.Trim().Replace('ı', 'i').Replace('İ', 'I');
			return string.Equals(Folded, DomainProperty, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Leaves out the properties whose names read as DOMAIN in any spelling, see <see cref="ReadsAsDomain"/>, so a name made
		/// from the rest holds no claimed domain.
		/// </summary>
		/// <typeparam name="T">The type of the properties.</typeparam>
		/// <param name="Properties">The properties.</param>
		/// <param name="NameOf">Gets a property's name.</param>
		/// <returns>The other properties, in order.</returns>
		public static IEnumerable<T> WithoutDomainClaims<T>(IEnumerable<T> Properties, Func<T, string?> NameOf)
		{
			return Properties.Where(Property => !ReadsAsDomain(NameOf(Property)));
		}

		/// <summary>
		/// Gets if an ID holds a property with a value whose name reads as DOMAIN in any spelling.
		/// </summary>
		/// <param name="Properties">The properties of the ID, as names and values, or null.</param>
		/// <returns>If it holds such a property.</returns>
		public static bool HasDomainClaim(IEnumerable<(string? Name, string? Value)>? Properties)
		{
			return Properties is not null && Properties.Any(Property => ReadsAsDomain(Property.Name) && !string.IsNullOrEmpty(Property.Value));
		}

		/// <summary>
		/// Gets if a character is white space, or invisible or steering how text is shown, such as a zero-width space or a
		/// right-to-left override.
		/// </summary>
		/// <param name="Character">The character.</param>
		/// <returns>If it is not allowed in a host name.</returns>
		private static bool IsSpaceOrHidden(char Character)
		{
			return char.IsWhiteSpace(Character) || char.IsControl(Character) ||
				CharUnicodeInfo.GetUnicodeCategory(Character) == UnicodeCategory.Format;
		}

		/// <summary>
		/// Gets if an ASCII host name can be shown: a plain domain of at least two labels, no longer than a domain or its
		/// labels can be.
		/// </summary>
		/// <param name="Domain">The host name.</param>
		/// <returns>If it can be shown.</returns>
		private static bool IsDisplaySafe(string Domain)
		{
			if (Domain.Length > maxDomainLength || !Domain.Contains('.') || !SignInRequest.IsPlainDomain(Domain))
				return false;

			return Domain.Split('.').All(Label => Label.Length <= maxLabelLength);
		}
	}
}
