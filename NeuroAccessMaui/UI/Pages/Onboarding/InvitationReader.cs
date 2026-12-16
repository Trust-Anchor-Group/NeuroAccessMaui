using System.Collections.Generic;
using System.Xml;

namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Reads what a decrypted invitation sets up, without applying any of it.
	/// </summary>
	/// <remarks>
	/// <para>Plain .NET without MAUI, so unit tests can link it.</para>
	/// <para>An invitation holds an <c>ApiKey</c> element that chooses a provider, or a <c>Transfer</c> element with an
	/// <c>Account</c> and an optional <c>LegalId</c> that move an account from an old phone. The elements are read in order,
	/// and the last one that names a provider wins, as the app always did. An <c>Account</c> brings no key, since the
	/// account already exists. An element without a provider domain makes the invitation invalid.</para>
	/// </remarks>
	public static class InvitationReader
	{
		/// <summary>
		/// Reads an invitation.
		/// </summary>
		/// <param name="Root">The invitation's root element.</param>
		/// <returns>What the invitation sets up, or null if it chooses no provider, names one without a domain, or moves an
		/// account without a username.</returns>
		public static InvitationContents? Read(XmlElement? Root)
		{
			if (Root is null)
				return null;

			string Domain = string.Empty;
			string ApiKey = string.Empty;
			string ApiSecret = string.Empty;
			string AccountName = string.Empty;
			string Password = string.Empty;
			string PasswordMethod = string.Empty;
			XmlElement? LegalIdentity = null;
			bool HasProvider = false;

			Queue<XmlElement> ToRead = new();
			ToRead.Enqueue(Root);

			while (ToRead.Count > 0)
			{
				XmlElement Element = ToRead.Dequeue();

				switch (Element.LocalName)
				{
					case "ApiKey":
						Domain = Element.GetAttribute("domain");
						ApiKey = Element.GetAttribute("key");
						ApiSecret = Element.GetAttribute("secret");
						if (string.IsNullOrWhiteSpace(Domain))
							return null;
						HasProvider = true;
						break;

					case "Account":
						Domain = Element.GetAttribute("domain");
						ApiKey = string.Empty;
						ApiSecret = string.Empty;
						AccountName = Element.GetAttribute("userName");
						Password = Element.GetAttribute("password");
						PasswordMethod = Element.GetAttribute("passwordMethod");
						if (string.IsNullOrWhiteSpace(Domain) || string.IsNullOrEmpty(AccountName))
							return null;
						HasProvider = true;
						break;

					case "LegalId":
						LegalIdentity = Element;
						break;

					case "Transfer":
						foreach (XmlNode Node in Element.ChildNodes)
						{
							if (Node is XmlElement Child)
								ToRead.Enqueue(Child);
						}
						break;
				}
			}

			if (!HasProvider)
				return null;

			return new InvitationContents(Domain.Trim(), ApiKey, ApiSecret, AccountName, Password, PasswordMethod, LegalIdentity);
		}
	}
}
