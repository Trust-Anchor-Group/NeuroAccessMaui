using System;
using System.Collections.Generic;

namespace NeuroAccessMaui.Services.Kyc
{
	/// <summary>
	/// Decides if an address a review service pushed may be opened: only a web page, over <c>https</c> or <c>http</c>.
	/// Nothing that runs code, reads files on the phone, acts inside this app or starts another app is opened.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The rules, in order: the address is given, at most <see cref="MaxLength"/> characters, without white space, control
	/// characters or backslashes, and is a whole address with a valid scheme that is not a file path. Its scheme is one of
	/// <see cref="AllowedSchemes"/>; one of this app's own schemes (<see cref="AppSchemes"/>) is named as such, and every
	/// other scheme is refused. The web address has a host and no user name or password before it.
	/// </para>
	/// <para>
	/// Links to other apps are refused because the app's link service opens only web pages; such a link would only show an
	/// error. Who may push an address, and when, is decided elsewhere: only for a request to a review service that still
	/// waits, from the address that holds its legal ID (see <see cref="KycReviewRequests.WaitsForService"/>). Plain .NET
	/// without MAUI, so unit tests can link it.
	/// </para>
	/// </remarks>
	public static class KycServiceUrlRules
	{
		/// <summary>
		/// The longest address that is opened.
		/// </summary>
		public const int MaxLength = 4096;

		/// <summary>
		/// The only schemes that are opened: web pages.
		/// </summary>
		public static readonly IReadOnlySet<string> AllowedSchemes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			"https", "http"
		};

		/// <summary>
		/// The schemes this app registers on the phone, which would act inside the app.
		/// </summary>
		public static readonly IReadOnlySet<string> AppSchemes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			"neuroaccess", "iotid", "iotdisco", "iotsc", "tagsign", "edaler", "nfeat", "obinfo", "xmpp", "aes256"
		};

		/// <summary>
		/// Checks an address a review service pushed.
		/// </summary>
		/// <param name="Url">The address.</param>
		/// <returns><see cref="KycServiceUrlCheck.Allowed"/> when it may be opened, or why not.</returns>
		public static KycServiceUrlCheck Check(string? Url)
		{
			if (string.IsNullOrWhiteSpace(Url))
				return KycServiceUrlCheck.Empty;

			string Address = Url.Trim();
			if (Address.Length > MaxLength)
				return KycServiceUrlCheck.TooLong;

			foreach (char Character in Address)
			{
				if (char.IsWhiteSpace(Character) || char.IsControl(Character) || Character == '\\')
					return KycServiceUrlCheck.Malformed;
			}

			string? Scheme = SchemeOf(Address);
			if (Scheme is null)
				return KycServiceUrlCheck.Malformed;

			if (AppSchemes.Contains(Scheme))
				return KycServiceUrlCheck.AppScheme;

			if (!AllowedSchemes.Contains(Scheme))
				return KycServiceUrlCheck.BlockedScheme;

			if (!Uri.TryCreate(Address, UriKind.Absolute, out Uri? Parsed) ||
				Parsed.IsFile ||
				Parsed.IsUnc ||
				!string.Equals(Parsed.Scheme, Scheme, StringComparison.OrdinalIgnoreCase))
			{
				return KycServiceUrlCheck.Malformed;
			}

			if (string.IsNullOrEmpty(Parsed.Host) || !string.IsNullOrEmpty(Parsed.UserInfo))
				return KycServiceUrlCheck.BadWebAddress;

			return KycServiceUrlCheck.Allowed;
		}

		/// <summary>
		/// Gets the scheme of an address: the letters before the first colon, when they form a valid scheme.
		/// </summary>
		/// <param name="Address">The address, trimmed.</param>
		/// <returns>The scheme, or null when the address has none.</returns>
		public static string? SchemeOf(string? Address)
		{
			if (string.IsNullOrEmpty(Address))
				return null;

			int Colon = Address.IndexOf(':');
			if (Colon <= 0)
				return null;

			string Scheme = Address[..Colon];
			if (!IsAsciiLetter(Scheme[0]))
				return null;

			foreach (char Character in Scheme)
			{
				if (!IsAsciiLetter(Character) && !(Character >= '0' && Character <= '9') && Character != '+' && Character != '-' && Character != '.')
					return null;
			}

			return Scheme;
		}

		/// <summary>
		/// Gets if a character is an ASCII letter.
		/// </summary>
		/// <param name="Character">The character.</param>
		/// <returns>If it is a letter from a to z, in either case.</returns>
		private static bool IsAsciiLetter(char Character)
		{
			return (Character >= 'a' && Character <= 'z') || (Character >= 'A' && Character <= 'Z');
		}
	}
}
