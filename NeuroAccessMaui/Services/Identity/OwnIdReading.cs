using NeuroAccessMaui.Services.Identity.Card;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.Services.Identity
{
	/// <summary>
	/// Reads what the rules about the user's own IDs (<see cref="OwnIdRules"/>, <see cref="BurnedKeyRules"/>) need to know
	/// from the IDs themselves.
	/// </summary>
	internal static class OwnIdReading
	{
		/// <summary>
		/// Gets the facts of one of the user's IDs, all read from that very copy.
		/// </summary>
		/// <param name="Identity">The ID, as the server listed it.</param>
		/// <returns>The facts.</returns>
		public static OwnIdFacts FactsOf(LegalIdentity Identity)
		{
			ArgumentNullException.ThrowIfNull(Identity);

			return new OwnIdFacts(
				Identity.Id ?? string.Empty,
				StatusOf(Identity.State),
				IdCardStateMapper.ToUtc(Identity.Created),
				IdCardStateMapper.ToUtc(Identity.From),
				IdCardStateMapper.ToUtc(Identity.To),
				KeyTextOf(Identity.ClientPubKey));
		}

		/// <summary>
		/// Gets the chat address of the account in use, without a resource: the address the user's own IDs hold, and the
		/// account a burned key is tied to.
		/// </summary>
		/// <returns>The address, or null when the app has no account.</returns>
		public static string? OwnAddress()
		{
			string? Account = ServiceRef.TagProfile.Account;
			string? Domain = ServiceRef.TagProfile.Domain;

			return string.IsNullOrEmpty(Account) || string.IsNullOrEmpty(Domain) ? null : Account + "@" + Domain;
		}

		/// <summary>
		/// Writes the public key an ID was signed with as text, so keys can be compared and kept.
		/// </summary>
		/// <param name="Key">The key, if any.</param>
		/// <returns>The key as Base64 text, or null when there is none.</returns>
		public static string? KeyTextOf(byte[]? Key)
		{
			return Key is null || Key.Length == 0 ? null : Convert.ToBase64String(Key);
		}

		/// <summary>
		/// Gets if an ID holds a person's name, by <see cref="OwnIdRules.HasPersonName"/>, which makes it a Personal ID. Your ID,
		/// Profile and the service that follows the server all use this one rule.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>If the ID holds a person's name.</returns>
		public static bool HasPersonName(LegalIdentity Identity)
		{
			ArgumentNullException.ThrowIfNull(Identity);

			if (Identity.Properties is null)
				return false;

			return OwnIdRules.HasPersonName(
				Identity[Constants.XmppProperties.FullName],
				Identity[Constants.XmppProperties.FirstName],
				Identity[Constants.XmppProperties.LastNames]);
		}

		/// <summary>
		/// Gets the ID card's view of an identity's state, as the rules about the user's own IDs read it.
		/// </summary>
		/// <param name="State">The identity's state.</param>
		/// <returns>The state.</returns>
		public static IdCardIdentityStatus StatusOf(IdentityState State)
		{
			return State switch
			{
				IdentityState.Created => IdCardIdentityStatus.Created,
				IdentityState.Approved => IdCardIdentityStatus.Approved,
				IdentityState.Rejected => IdCardIdentityStatus.Rejected,
				IdentityState.Obsoleted => IdCardIdentityStatus.Obsoleted,
				IdentityState.Compromised => IdCardIdentityStatus.Compromised,
				_ => IdCardIdentityStatus.None
			};
		}
	}
}
