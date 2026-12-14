using System.Globalization;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Data;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Identity.IdentityCard
{
	/// <summary>
	/// What an ID holds, grouped and named the one way Your ID and Show my ID both list it: personal details, an
	/// organization, other details, who issued the ID and when it was approved, and the technical details.
	/// </summary>
	/// <remarks>
	/// A detail the ID has no value for is left out, so a group can be empty. Each detail has a line above it but the first
	/// of its group. The automation ids of a detail are keyed by its schema key, never by its value.
	/// </remarks>
	public sealed class IdentityDetailGroups
	{
		/// <summary>
		/// The key of "Issued by" under "About this ID", which keys its automation ids. It differs from the provider's key
		/// among the technical details, so each id shows once.
		/// </summary>
		private const string aboutIssuedByKey = "ABOUT_ISSUED_BY";

		/// <summary>
		/// The key of "Approved" under "About this ID", which keys its automation ids.
		/// </summary>
		private const string aboutApprovedKey = "ABOUT_APPROVED";

		/// <summary>
		/// Creates the groups.
		/// </summary>
		/// <param name="Personal">The personal details.</param>
		/// <param name="Organization">The details about an organization.</param>
		/// <param name="Other">The other details.</param>
		/// <param name="About">Who issued the ID and when it was approved.</param>
		/// <param name="Technical">The technical details.</param>
		private IdentityDetailGroups(IReadOnlyList<IdentityFieldItem> Personal, IReadOnlyList<IdentityFieldItem> Organization,
			IReadOnlyList<IdentityFieldItem> Other, IReadOnlyList<IdentityFieldItem> About, IReadOnlyList<IdentityFieldItem> Technical)
		{
			this.Personal = Personal;
			this.Organization = Organization;
			this.Other = Other;
			this.About = About;
			this.Technical = Technical;
		}

		/// <summary>
		/// The personal details, such as the name, date of birth and address. An ID for a service, which names a domain, has
		/// none.
		/// </summary>
		public IReadOnlyList<IdentityFieldItem> Personal { get; }

		/// <summary>
		/// The details about an organization.
		/// </summary>
		public IReadOnlyList<IdentityFieldItem> Organization { get; }

		/// <summary>
		/// The other details.
		/// </summary>
		public IReadOnlyList<IdentityFieldItem> Other { get; }

		/// <summary>
		/// "About this ID": who issued the ID, and when it was approved.
		/// </summary>
		public IReadOnlyList<IdentityFieldItem> About { get; }

		/// <summary>
		/// The ID's exact state, number, chat address, provider, creation and update times, and device ID.
		/// </summary>
		public IReadOnlyList<IdentityFieldItem> Technical { get; }

		/// <summary>
		/// Groups what an ID holds.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>The groups.</returns>
		public static IdentityDetailGroups Of(LegalIdentity Identity)
		{
			ArgumentNullException.ThrowIfNull(Identity);

			IdentitySummaryFormatter.IdentityGroupsResult Groups = IdentitySummaryFormatter.BuildIdentityGroups(Identity);

			// An ID for a service, which names a domain, has no person to describe.
			bool IsForDomain = !string.IsNullOrEmpty(Identity.GetDomain());

			// Use the state of this ID even when the card describes its expiry or a property has the same key.
			IdentitySummaryFormatter.DisplayField State = new(Constants.CustomXmppProperties.State,
				ServiceRef.Localizer[nameof(AppResources.State)].Value, Identity.State.ToString(), false);

			return new IdentityDetailGroups(
				IsForDomain ? [] : ItemsOf(Groups.Personal),
				ItemsOf(Groups.Organization),
				ItemsOf(Groups.Other),
				AboutItemsOf(Identity),
				ItemsOf(Groups.Technical.Where(Field => IsTechnicalField(Field.Key)).Prepend(State)));
		}

		/// <summary>
		/// Gets the version of an ID whose details a page lists: its number, when it was last changed, and its state. A page
		/// lists the details again only when this changes.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>The version, as text.</returns>
		public static string VersionOf(LegalIdentity Identity)
		{
			ArgumentNullException.ThrowIfNull(Identity);

			return Identity.Id + "|" + Identity.Updated.Ticks.ToString(CultureInfo.InvariantCulture) + "|" + Identity.State.ToString();
		}

		/// <summary>
		/// Gets what "About this ID" says: who issued the ID, and when it was approved.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>The details, with a line above each but the first. A detail the ID does not have is left out.</returns>
		private static List<IdentityFieldItem> AboutItemsOf(LegalIdentity Identity)
		{
			List<IdentityFieldItem> Items = [];

			string? Provider = IdentityViewRules.ProviderNameOf(Identity.Provider);
			if (Provider is not null)
			{
				Items.Add(new IdentityFieldItem(aboutIssuedByKey,
					ServiceRef.Localizer[nameof(AppResources.IdIssuedBy)].Value, Provider, false));
			}

			// An approved ID was last changed when it was approved.
			if (Identity.State == IdentityState.Approved && Identity.Updated != DateTime.MinValue && Identity.Updated != DateTime.MaxValue)
			{
				Items.Add(new IdentityFieldItem(aboutApprovedKey,
					ServiceRef.Localizer[nameof(AppResources.Approved)].Value, IdentityCardBuilder.DateText(Identity.Updated), Items.Count > 0));
			}

			return Items;
		}

		/// <summary>
		/// Selects the technical fields to show after the raw state. Validity dates stay on the card.
		/// </summary>
		/// <param name="Key">The detail's schema key.</param>
		/// <returns>If the detail shows among the technical details.</returns>
		private static bool IsTechnicalField(string Key)
		{
			return Key is Constants.CustomXmppProperties.Neuro_Id or
				Constants.XmppProperties.Jid or
				Constants.CustomXmppProperties.Provider or
				Constants.CustomXmppProperties.Created or
				Constants.CustomXmppProperties.Updated or
				Constants.XmppProperties.DeviceId;
		}

		/// <summary>
		/// Turns details into the items the pages show, in plain words.
		/// </summary>
		/// <param name="Fields">The details.</param>
		/// <returns>The items, with a line above each but the first.</returns>
		private static List<IdentityFieldItem> ItemsOf(IEnumerable<IdentitySummaryFormatter.DisplayField> Fields)
		{
			List<IdentityFieldItem> Items = [];

			foreach (IdentitySummaryFormatter.DisplayField Field in Fields)
			{
				if (string.IsNullOrWhiteSpace(Field.Value))
					continue;

				// A name is shown with capitals where names have them, and copied as the ID writes it.
				string? Copied = IsName(Field.Key) ? Field.Value : null;
				Items.Add(new IdentityFieldItem(Field.Key, LabelOf(Field), ValueOf(Field), Items.Count > 0, Copied));
			}

			return Items;
		}

		/// <summary>
		/// Gets what a detail is, in plain words: the chat address and the ID number are named as on contact cards.
		/// </summary>
		/// <param name="Field">The detail.</param>
		/// <returns>The label.</returns>
		private static string LabelOf(IdentitySummaryFormatter.DisplayField Field)
		{
			return Field.Key switch
			{
				Constants.XmppProperties.Jid => ServiceRef.Localizer[nameof(AppResources.ContactChatAddress)].Value,
				Constants.CustomXmppProperties.Neuro_Id => ServiceRef.Localizer[nameof(AppResources.ContactIdNumber)].Value,
				_ => Field.Label
			};
		}

		/// <summary>
		/// Gets a detail's value as it is shown: a country by its name and a gender in words.
		/// </summary>
		/// <param name="Field">The detail.</param>
		/// <returns>The value.</returns>
		private static string ValueOf(IdentitySummaryFormatter.DisplayField Field)
		{
			switch (Field.Key)
			{
				case Constants.XmppProperties.Country:
				case Constants.XmppProperties.Nationality:
				case Constants.XmppProperties.OrgCountry:
					return ISO_3166_1.ToName(Field.Value) ?? Field.Value;

				case Constants.XmppProperties.Gender:
					return GenderOf(Field.Value);

				case Constants.XmppProperties.FirstName:
				case Constants.XmppProperties.LastNames:
					return PersonName.Capitalize(Field.Value);

				case Constants.XmppProperties.MiddleNames:
					return PersonName.Capitalize(Field.Value, false);

				case Constants.XmppProperties.FullName:
					return PersonName.Capitalize(Field.Value);

				default:
					return Field.Value;
			}
		}

		/// <summary>
		/// Tells if a detail is one of the person's names, which is shown with capitals where names have them.
		/// </summary>
		/// <param name="Key">The detail's schema key.</param>
		/// <returns>If the detail is a name.</returns>
		private static bool IsName(string Key)
		{
			return Key is Constants.XmppProperties.FirstName or Constants.XmppProperties.MiddleNames or
				Constants.XmppProperties.LastNames or Constants.XmppProperties.FullName;
		}

		/// <summary>
		/// Gets a gender in words, from its letter or its code.
		/// </summary>
		/// <param name="Value">The letter or code.</param>
		/// <returns>The gender in words, or the value if it is not known.</returns>
		private static string GenderOf(string Value)
		{
			ISO_5218_Gender? Gender;

			if (ISO_5218.LetterToGender(Value.ToUpperInvariant(), out Gender) && Gender is not null)
				return ServiceRef.Localizer[Gender.LocalizedNameId].Value;

			if (int.TryParse(Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int Code) &&
				ISO_5218.CodeToGender(Code, out Gender) && Gender is not null)
			{
				return ServiceRef.Localizer[Gender.LocalizedNameId].Value;
			}

			return Value;
		}
	}
}
