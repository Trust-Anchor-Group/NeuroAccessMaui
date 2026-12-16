using NeuroAccessMaui.Services.Contacts.VCard;

namespace NeuroAccessMaui.Services.Contacts
{
	/// <summary>
	/// Address parsing and non-destructive merges shared by upgrades, recovery and file imports.
	/// </summary>
	internal static class ContactCardRules
	{
		internal const int MaxLength = 8 * 1024 * 1024;
		internal const string ChatScheme = "xmpp:";
		internal const string LegalIdProperty = "X-NEURO-LEGAL-ID";
		private static readonly string[] olderChatAddressProperties = ["X-JABBER", "X-XMPP"];

		internal static string Export(VCard.VCard Card, bool Photos, bool Notes, bool Labels, bool LegalId)
		{
			if (!Photos)
				Card.RemovePhoto();
			if (!Notes)
				Card.Note = null;
			if (!Labels)
				Card.RemoveAll("CATEGORIES");
			if (!LegalId)
				Card.RemoveAll(LegalIdProperty);

			return VCardWriter.Write(Card);
		}

		/// <summary>
		/// Preserves the old friendly name when it was more than a roster fallback. Even an invalid address
		/// can serve as a display name for a local contact.
		/// </summary>
		/// <param name="Card">Card already populated from any stored identity.</param>
		/// <param name="Address">Normalized chat address if available.</param>
		/// <param name="Id">Stored legal identity reference.</param>
		/// <param name="FriendlyName">Previous display name.</param>
		/// <param name="OriginalAddress">Address from the old row.</param>
		internal static void ApplyLegacyFields(VCard.VCard Card, string? Address, string? Id, string? FriendlyName, string? OriginalAddress)
		{
			if (!string.IsNullOrWhiteSpace(Id))
				Card.SetSingle(LegalIdProperty, Id);
			if (Address is not null)
				Card.AddImpp(ChatLinkOf(Address));

			if (!string.IsNullOrWhiteSpace(FriendlyName) && !string.Equals(FriendlyName.Trim(), Address, StringComparison.OrdinalIgnoreCase))
				Card.FormattedName = FriendlyName.Trim();
			else if (Address is null)
				Card.FormattedName ??= string.IsNullOrWhiteSpace(Id) ? OriginalAddress : Id;
		}

		internal static bool IsFallback(VCard.VCard Card, string? Address)
		{
			return !string.IsNullOrEmpty(Address) && Card.Name is null &&
				(Card.FormattedName == Address || Card.FormattedName == Address.Split('@')[0]);
		}

		/// <summary>
		/// The chat address in a card: its xmpp: link, or else the X-JABBER or X-XMPP value older contact files use.
		/// </summary>
		/// <param name="Card">The card.</param>
		/// <returns>The chat address, or null.</returns>
		public static string? ChatAddressOf(VCard.VCard Card)
		{
			foreach (string Link in Card.Impp)
			{
				if (!Link.StartsWith(ChatScheme, StringComparison.OrdinalIgnoreCase))
					continue;

				string? Address = ParseChatAddress(Link[ChatScheme.Length..]);
				if (Address is not null)
					return Address;
			}

			foreach (string PropertyName in olderChatAddressProperties)
			{
				string? Address = ParseChatAddress(Card.GetValue(PropertyName));
				if (Address is not null)
					return Address;
			}

			return null;
		}

		/// <summary>
		/// Makes sure a card has its chat address as an xmpp: link, which is where the app keeps it. Cards from older contact
		/// files may only have it in an X-JABBER or X-XMPP value.
		/// </summary>
		/// <param name="Card">The card.</param>
		/// <returns>The chat address, or null if the card has none.</returns>
		public static string? EnsureChatLink(VCard.VCard Card)
		{
			string? Address = ChatAddressOf(Card);
			if (Address is null)
				return null;

			bool HasLink = Card.Impp.Any(Link => Link.StartsWith(ChatScheme, StringComparison.OrdinalIgnoreCase) &&
				string.Equals(ParseChatAddress(Link[ChatScheme.Length..]), Address, StringComparison.OrdinalIgnoreCase));

			if (!HasLink)
				Card.AddImpp(ChatScheme + Address);

			return Address;
		}

		/// <summary>
		/// The xmpp: link for a chat address, as a card holds it.
		/// </summary>
		/// <param name="ChatAddress">The chat address.</param>
		/// <returns>The link.</returns>
		public static string ChatLinkOf(string ChatAddress)
		{
			return ChatScheme + ChatAddress;
		}

		/// <summary>
		/// Reads a chat address, as typed or as the part of an xmpp: link after the scheme. A query after it is left out.
		/// </summary>
		/// <param name="Value">The text.</param>
		/// <returns>The chat address, or null if the text isn't one.</returns>
		public static string? ParseChatAddress(string? Value)
		{
			if (string.IsNullOrWhiteSpace(Value))
				return null;

			Value = Value.Trim();
			if (Value.StartsWith(ChatScheme, StringComparison.OrdinalIgnoreCase))
				Value = Value[ChatScheme.Length..];

			int i = Value.IndexOf('?');
			if (i >= 0)
				Value = Value[..i];

			Value = Uri.UnescapeDataString(Value.Trim());
			Value = Value.Split('/', 2)[0];
			int At = Value.IndexOf('@');
			if (At <= 0 || At != Value.LastIndexOf('@') || At == Value.Length - 1 || Value.Any(char.IsWhiteSpace))
				return null;

			return Value;
		}

		internal static bool SamePhone(string A, string B)
		{
			return string.Equals(DigitsOf(A), DigitsOf(B), StringComparison.Ordinal);
		}

		internal static bool Conflicts(string? Current, string? Incoming)
		{
			return !string.IsNullOrEmpty(Current) && !string.IsNullOrEmpty(Incoming) &&
				!string.Equals(Current, Incoming, StringComparison.OrdinalIgnoreCase);
		}

		internal static string ImportKey(VCard.VCard Card)
		{
			if (ChatAddressOf(Card) is string Address)
				return "jid:" + Address.ToLowerInvariant();
			if (!string.IsNullOrWhiteSpace(Card.Uid))
				return "uid:" + Card.Uid;

			string? Phone = Card.Telephones.FirstOrDefault()?.Value;
			string? Detail = Phone is null ? Card.Emails.FirstOrDefault()?.Value : DigitsOf(Phone);
			return Detail is null ? VCardWriter.Write(Card) : (Card.DisplayName + "/" + Detail).ToLowerInvariant();
		}

		internal static bool SameDetails(VCard.VCard Card, VCard.VCard Other)
		{
			return Card.Telephones.Any(T => Other.Telephones.Any(O => SamePhone(T.Value, O.Value))) ||
				Card.Emails.Any(E => Other.Emails.Any(O => string.Equals(E.Value, O.Value, StringComparison.OrdinalIgnoreCase)));
		}

		private static string DigitsOf(string Phone)
		{
			return new string([.. Phone.Where(char.IsDigit)]);
		}

		/// <summary>
		/// Adds to a card what another card has and it does not: phone numbers, email addresses, postal addresses and labels
		/// are added, and a name, organization, birthday, photo, notes and chat address are filled in where missing.
		/// </summary>
		/// <param name="Target">The stored card.</param>
		/// <param name="Source">The incoming card.</param>
		/// <param name="AutomaticName">Whether a generated name can be replaced.</param>
		/// <returns>What was added or changed.</returns>
		internal static ContactFields Merge(VCard.VCard Target, VCard.VCard Source, bool AutomaticName = false)
		{
			ContactFields Changes = ContactFields.None;

			if ((AutomaticName || string.IsNullOrWhiteSpace(Target.DisplayName)) &&
				!string.IsNullOrWhiteSpace(Source.DisplayName) && Source.DisplayName != Target.DisplayName)
			{
				Target.FormattedName = Source.DisplayName;
				if (Source.Name is not null)
					Target.Name = Source.Name;

				Changes |= ContactFields.Name;
			}

			foreach (VCardTypedValue Phone in Source.Telephones)
			{
				if (!Target.Telephones.Any(T => SamePhone(T.Value, Phone.Value)))
				{
					Target.AddTelephone(Phone.Value, [.. Phone.Types]);
					Changes |= ContactFields.Phone;
				}
			}

			foreach (VCardTypedValue Email in Source.Emails)
			{
				if (!Target.Emails.Any(T => string.Equals(T.Value, Email.Value, StringComparison.OrdinalIgnoreCase)))
				{
					Target.AddEmail(Email.Value, [.. Email.Types]);
					Changes |= ContactFields.Email;
				}
			}

			foreach (VCardAddress Address in Source.Addresses)
			{
				string Line = Address.ToSingleLine();
				if (!Target.Addresses.Any(T => string.Equals(T.ToSingleLine(), Line, StringComparison.OrdinalIgnoreCase)))
				{
					Target.AddAddress(Address);
					Changes |= ContactFields.Address;
				}
			}

			if (Target.Organization.Count == 0 && Source.Organization.Count > 0)
			{
				Target.SetOrganization([.. Source.Organization]);
				Changes |= ContactFields.Organization;
			}

			if (string.IsNullOrWhiteSpace(Target.Title) && !string.IsNullOrWhiteSpace(Source.Title))
			{
				Target.Title = Source.Title;
				Changes |= ContactFields.Organization;
			}

			if (string.IsNullOrWhiteSpace(Target.Birthday) && !string.IsNullOrWhiteSpace(Source.Birthday))
			{
				Target.Birthday = Source.Birthday;
				Changes |= ContactFields.Birthday;
			}

			if (Target.Photo is null && Source.Photo is VCardPhoto Photo && Photo.Data is not null && !string.IsNullOrEmpty(Photo.MediaType))
			{
				Target.SetPhoto(Photo.Data, Photo.MediaType);
				Changes |= ContactFields.Photo;
			}

			if (!string.IsNullOrWhiteSpace(Source.Note) && Target.Note?.Contains(Source.Note, StringComparison.Ordinal) != true)
			{
				Target.Note = string.IsNullOrWhiteSpace(Target.Note) ? Source.Note : Target.Note + "\n\n" + Source.Note;
				Changes |= ContactFields.Notes;
			}

			List<string> Labels = [.. Target.Categories];
			foreach (string Label in Source.Categories)
			{
				if (!Labels.Contains(Label, StringComparer.CurrentCultureIgnoreCase))
				{
					Labels.Add(Label);
					Changes |= ContactFields.Labels;
				}
			}

			if ((Changes & ContactFields.Labels) != 0)
				Target.Categories = Labels;

			string? ChatAddress = ChatAddressOf(Source);
			if (ChatAddressOf(Target) is null && ChatAddress is not null)
			{
				Target.AddImpp(ChatScheme + ChatAddress);
				Changes |= ContactFields.ChatAddress;
			}

			if (string.IsNullOrWhiteSpace(Target.GetValue(LegalIdProperty)) && !string.IsNullOrWhiteSpace(Source.GetValue(LegalIdProperty)))
			{
				Target.SetSingle(LegalIdProperty, Source.GetValue(LegalIdProperty));
				Changes |= ContactFields.LegalId;
			}

			return Changes;
		}
	}
}
