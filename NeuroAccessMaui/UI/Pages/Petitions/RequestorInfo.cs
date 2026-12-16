using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Contracts;
using Contact = NeuroAccessMaui.Services.Contacts.Contact;

namespace NeuroAccessMaui.UI.Pages.Petitions
{
	/// <summary>
	/// Who sent a request, as the request pages show them: the name the user knows them by, the key that picks their avatar's
	/// colour, and whether they are in the user's contacts.
	/// </summary>
	/// <param name="Name">The name to show.</param>
	/// <param name="ColorKey">A stable key for the avatar's colour: the chat address, else the ID.</param>
	/// <param name="BareJid">The chat address, if known.</param>
	/// <param name="IsInContacts">If the one who asks is in the user's contacts.</param>
	public sealed class RequestorInfo(string Name, string ColorKey, string? BareJid, bool IsInContacts)
	{
		/// <summary>
		/// The name to show: the contact's name, else the name on their ID, else their chat address.
		/// </summary>
		public string Name { get; } = Name;

		/// <summary>
		/// A stable key for the avatar's colour: the chat address, else the ID.
		/// </summary>
		public string ColorKey { get; } = ColorKey;

		/// <summary>
		/// The chat address, if known.
		/// </summary>
		public string? BareJid { get; } = BareJid;

		/// <summary>
		/// If the one who asks is in the user's contacts.
		/// </summary>
		public bool IsInContacts { get; } = IsInContacts;

		/// <summary>
		/// Finds out who sent a request.
		/// </summary>
		/// <param name="Identity">Their ID, if the request carried it.</param>
		/// <param name="FullJid">The address the request came from, if known.</param>
		/// <returns>Who they are, as far as the app knows.</returns>
		public static async Task<RequestorInfo> ResolveAsync(LegalIdentity? Identity, string? FullJid)
		{
			string? BareJid = null;

			if (!string.IsNullOrEmpty(FullJid))
				BareJid = XmppClient.GetBareJID(FullJid);
			else if (Identity is not null)
				BareJid = Identity.GetJid();

			if (string.IsNullOrEmpty(BareJid))
				BareJid = null;

			Contact? Card = null;
			ContactInfo? Info = null;

			try
			{
				Card = await ContactStore.FindAsync(BareJid, Identity?.Id);
				if (BareJid is not null)
					Info = await ContactInfo.FindByBareJid(BareJid);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			string Name;
			if (!string.IsNullOrWhiteSpace(Card?.DisplayName))
				Name = Card.DisplayName;
			else if (Identity is not null && !string.IsNullOrWhiteSpace(ContactInfo.GetFriendlyName(Identity)))
				Name = ContactInfo.GetFriendlyName(Identity);
			else if (!string.IsNullOrWhiteSpace(Info?.FriendlyName))
				Name = Info.FriendlyName;
			else
				Name = BareJid ?? ServiceRef.Localizer[nameof(AppResources.PetitionSomeone)].Value;

			string ColorKey = BareJid ?? Identity?.Id ?? Name;

			return new RequestorInfo(Name, ColorKey, BareJid, Card is not null || Info is not null);
		}
	}
}
