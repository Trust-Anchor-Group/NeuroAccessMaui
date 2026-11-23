using System.Globalization;
using System.Net;

namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// A request to sign in to a website with the user's ID, as a <c>tagsign:</c> code holds it: the address that asks, and
	/// the website's key for this sign-in.
	/// </summary>
	/// <remarks>
	/// Signing in has two steps on the wire. First the app tells the address which ID signs in, sending the key and the ID
	/// number. Then the server behind that address sends a signature petition whose petition ID is the key, and whose content is
	/// the key's bytes, which the app signs. The user confirms both at once, see <see cref="SignInSessions"/>. Plain .NET
	/// without MAUI, so unit tests can link it.
	/// </remarks>
	public sealed class SignInRequest
	{
		/// <summary>
		/// Creates a sign-in request.
		/// </summary>
		/// <param name="Address">The address that asks: a server's domain, or a full chat address.</param>
		/// <param name="Key">The website's key for this sign-in.</param>
		private SignInRequest(string Address, string Key)
		{
			this.Address = Address;
			this.Key = Key;
			this.Domain = DomainOf(Address);
			this.ShownAddress = Address.Contains('@') ? BareOf(Address) : this.Domain;
		}

		/// <summary>
		/// The address that asks, where the app sends which ID signs in.
		/// </summary>
		public string Address { get; }

		/// <summary>
		/// The website's key for this sign-in, as the code holds it.
		/// </summary>
		public string Key { get; }

		/// <summary>
		/// The domain of the address.
		/// </summary>
		public string Domain { get; }

		/// <summary>
		/// Who asks, as the page shows it: the account when the code names one, else the domain. Both come from the code, so
		/// whoever asks cannot choose them.
		/// </summary>
		public string ShownAddress { get; }

		/// <summary>
		/// Reads a sign-in request: the part of a <c>tagsign:</c> code after the scheme, which is the URL-encoded address, a
		/// comma, and the key.
		/// </summary>
		/// <remarks>
		/// The key must be Base64 for URLs, as the server makes it. The domain must be plain ASCII, so a name written with look-alike
		/// letters from another script is refused; such a domain is written in its <c>xn--</c> form. Invisible characters,
		/// such as zero-width spaces and right-to-left overrides, are refused anywhere.
		/// </remarks>
		/// <param name="Request">The request.</param>
		/// <param name="Parsed">The request, if it could be read.</param>
		/// <returns>If the request could be read.</returns>
		public static bool TryParse(string? Request, out SignInRequest? Parsed)
		{
			Parsed = null;

			if (string.IsNullOrWhiteSpace(Request) || Request.Any(IsHidden))
				return false;

			int Separator = Request.IndexOf(',');
			if (Separator <= 0 || Separator == Request.Length - 1)
				return false;

			string Address = WebUtility.UrlDecode(Request[..Separator]).Trim();
			string Key = Request[(Separator + 1)..];

			if (!IsValidAddress(Address) || !Key.All(IsKeyCharacter))
				return false;

			Parsed = new SignInRequest(Address, Key);
			return true;
		}

		/// <summary>
		/// Gets if a signature petition has the form the server gives the second step of a website sign-in: its petition ID
		/// is its content, encoded as Base64 for URLs.
		/// </summary>
		/// <remarks>
		/// The form alone proves nothing, because anyone can choose a petition ID. See <see cref="SignInSessions"/> for when a
		/// petition really completes a sign-in the user started.
		/// </remarks>
		/// <param name="PetitionId">The petition's ID.</param>
		/// <param name="ContentToSign">What the petition asks to have signed.</param>
		/// <returns>If the petition has the form of a sign-in.</returns>
		public static bool IsSignInPetition(string? PetitionId, byte[]? ContentToSign)
		{
			if (string.IsNullOrEmpty(PetitionId) || ContentToSign is null || ContentToSign.Length == 0)
				return false;

			return string.Equals(PetitionId, Base64UrlEncode(ContentToSign), StringComparison.Ordinal);
		}

		/// <summary>
		/// Gets if a petition's sender belongs to the address the app told which ID signs in: the same account when the code
		/// names one, else an account on the same domain.
		/// </summary>
		/// <param name="RequestorFullJid">The sender's address, as the petition message names it. The trust provider that passed
		/// the petition on writes it: the user's own, or the one that issued the requester's ID.</param>
		/// <returns>If the sender belongs to the address.</returns>
		public bool IsFrom(string? RequestorFullJid)
		{
			if (string.IsNullOrWhiteSpace(RequestorFullJid))
				return false;

			string Bare = BareOf(RequestorFullJid);

			if (this.Address.Contains('@'))
				return string.Equals(Bare, BareOf(this.Address), StringComparison.OrdinalIgnoreCase);

			return string.Equals(DomainOf(Bare), this.Domain, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Gets the domain of an address: what follows the @ of a chat address, without the resource; or the address itself
		/// when it is a domain.
		/// </summary>
		/// <param name="Address">The address.</param>
		/// <returns>The domain, or an empty text.</returns>
		public static string DomainOf(string? Address)
		{
			if (string.IsNullOrWhiteSpace(Address))
				return string.Empty;

			string Result = BareOf(Address);

			int At = Result.IndexOf('@');
			if (At >= 0)
				Result = Result[(At + 1)..];

			return Result;
		}

		/// <summary>
		/// Gets if a text is a domain that can be shown as it is: plain ASCII letters, digits, hyphens and dots, with no empty
		/// part, so it cannot be written with look-alike letters from another script or hide invisible characters.
		/// </summary>
		/// <param name="Domain">The text.</param>
		/// <returns>If it is a plain domain.</returns>
		public static bool IsPlainDomain(string? Domain)
		{
			return !string.IsNullOrEmpty(Domain) && !Domain.StartsWith('.') && !Domain.EndsWith('.') && !Domain.Contains("..") &&
				Domain.All(IsDomainCharacter);
		}

		/// <summary>
		/// Gets an address without its resource, the part after the first /.
		/// </summary>
		/// <param name="Address">The address.</param>
		/// <returns>The address without its resource.</returns>
		private static string BareOf(string Address)
		{
			string Result = Address.Trim();

			int Slash = Result.IndexOf('/');
			if (Slash >= 0)
				Result = Result[..Slash];

			return Result;
		}

		/// <summary>
		/// Gets if an address can be shown and used as it is: a domain, or an account with a domain, with an optional
		/// resource. The domain is plain ASCII letters, digits, hyphens and dots, and the account plain ASCII letters, digits,
		/// dots, hyphens, underscores and plus signs, so neither can be written with look-alike letters from another script.
		/// </summary>
		/// <param name="Address">The address.</param>
		/// <returns>If the address is valid.</returns>
		private static bool IsValidAddress(string Address)
		{
			if (Address.Length == 0 || Address.Any(char.IsWhiteSpace) || Address.Any(IsHidden))
				return false;

			string Bare = BareOf(Address);
			string Domain = DomainOf(Address);

			if (!IsPlainDomain(Domain))
				return false;

			int At = Bare.IndexOf('@');
			if (At < 0)
				return true;

			string Account = Bare[..At];
			return Account.Length > 0 && Account.All(IsAccountCharacter);
		}

		/// <summary>
		/// Gets if a character is invisible or steers how text is shown: a control or format character, such as a zero-width
		/// space or a right-to-left override.
		/// </summary>
		/// <param name="Character">The character.</param>
		/// <returns>If the character is hidden.</returns>
		private static bool IsHidden(char Character)
		{
			return char.IsControl(Character) || CharUnicodeInfo.GetUnicodeCategory(Character) == UnicodeCategory.Format;
		}

		/// <summary>
		/// Gets if a character may be in a key: Base64 for URLs, without padding.
		/// </summary>
		/// <param name="Character">The character.</param>
		/// <returns>If the character is allowed.</returns>
		private static bool IsKeyCharacter(char Character)
		{
			return char.IsAsciiLetterOrDigit(Character) || Character == '-' || Character == '_';
		}

		/// <summary>
		/// Gets if a character may be in a domain: an ASCII letter or digit, a hyphen or a dot.
		/// </summary>
		/// <param name="Character">The character.</param>
		/// <returns>If the character is allowed.</returns>
		private static bool IsDomainCharacter(char Character)
		{
			return char.IsAsciiLetterOrDigit(Character) || Character == '-' || Character == '.';
		}

		/// <summary>
		/// Gets if a character may be in the account part of an address: an ASCII letter or digit, a dot, a hyphen, an
		/// underscore or a plus sign.
		/// </summary>
		/// <param name="Character">The character.</param>
		/// <returns>If the character is allowed.</returns>
		private static bool IsAccountCharacter(char Character)
		{
			return char.IsAsciiLetterOrDigit(Character) || Character is '.' or '-' or '_' or '+';
		}

		/// <summary>
		/// Encodes bytes as Base64 for URLs, without padding, as the server encodes sign-in keys.
		/// </summary>
		/// <param name="Data">The bytes.</param>
		/// <returns>The encoded text.</returns>
		private static string Base64UrlEncode(byte[] Data)
		{
			return Convert.ToBase64String(Data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
		}
	}
}
