using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Data;
using NeuroAccessMaui.UI.Pages.Identity;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Petitions
{
	/// <summary>
	/// One thing an ID holds, as a request page lists what the other side gets: "Address", and the address.
	/// </summary>
	/// <param name="Title">What it is.</param>
	/// <param name="Value">Its value, when the page shows it.</param>
	/// <param name="ShowsDivider">If a line is drawn above it. Off for the first of a card.</param>
	public sealed class IdDetail(string Title, string? Value, bool ShowsDivider)
	{
		/// <summary>
		/// What it is, such as "Date of birth".
		/// </summary>
		public string Title { get; } = Title;

		/// <summary>
		/// Its value, when the page shows it, or null.
		/// </summary>
		public string? Value { get; } = Value;

		/// <summary>
		/// If the value shows.
		/// </summary>
		public bool HasValue => !string.IsNullOrWhiteSpace(this.Value);

		/// <summary>
		/// If a line is drawn above it. Off for the first of a card.
		/// </summary>
		public bool ShowsDivider { get; } = ShowsDivider;

		/// <summary>
		/// Lists what sharing an ID gives the other side. The whole ID is shared, never a part of it, so every kind of detail
		/// the ID holds is listed, with the address spelled out, and the list says that the photo and attached files are
		/// included and can be opened for an hour. Details of other kinds, and files that are not photos, get a row of their
		/// own. Every sheet and page that shares or sends the user's ID, or asks for someone else's, uses this one list.
		/// </summary>
		/// <param name="Identity">The ID that is shared.</param>
		/// <returns>The details, in the order the page shows them.</returns>
		public static IReadOnlyList<IdDetail> SharedBy(LegalIdentity? Identity)
		{
			List<(string Title, string? Value)> Items = [];

			if (Identity is null)
				return [];

			string?[] ContentTypes = [.. (Identity.Attachments ?? []).Select(Attachment => Attachment.ContentType)];
			bool HasPhoto = ContentTypes.Any(SharedDetailRules.IsPhoto);
			bool HasOtherFiles = SharedDetailRules.HasOtherFiles(ContentTypes);
			bool HasOtherDetails = SharedDetailRules.HasOtherDetails((Identity.Properties ?? [])
				.Where(Property => !string.IsNullOrWhiteSpace(Property.Value))
				.Select(Property => Property.Name));
			bool HasName = Has(Identity, Constants.XmppProperties.FirstName) || Has(Identity, Constants.XmppProperties.LastNames) ||
				Has(Identity, Constants.XmppProperties.FullName);

			// The photo row says how long the photo, and any other attached files, can be opened. Without a photo, the row of
			// other details says it for the files.
			if (HasName || HasPhoto)
			{
				string Title = HasName && HasPhoto ? ServiceRef.Localizer[nameof(AppResources.PetitionSharedNameAndPhoto)].Value
					: HasName ? ServiceRef.Localizer[nameof(AppResources.Name)].Value
					: ServiceRef.Localizer[nameof(AppResources.Photo)].Value;
				string? ForAnHour = !HasPhoto ? null
					: HasOtherFiles ? ServiceRef.Localizer[nameof(AppResources.IdSharedFilesForAnHour)].Value
					: ServiceRef.Localizer[nameof(AppResources.IdSharedPhotoForAnHour)].Value;

				Items.Add((Title, ForAnHour));
			}

			if (Has(Identity, Constants.XmppProperties.BirthYear))
				Items.Add((ServiceRef.Localizer[nameof(AppResources.PetitionSharedBirthDate)].Value, null));

			if (Has(Identity, Constants.XmppProperties.PersonalNumber))
				Items.Add((ServiceRef.Localizer[nameof(AppResources.PersonalNumber)].Value, null));

			string Address = JoinParts(Identity, Constants.XmppProperties.Address, Constants.XmppProperties.Address2,
				Constants.XmppProperties.Area, Constants.XmppProperties.ZipCode, Constants.XmppProperties.City,
				Constants.XmppProperties.Region, Constants.XmppProperties.Country);
			if (Address.Length > 0)
				Items.Add((ServiceRef.Localizer[nameof(AppResources.Address)].Value, Address));

			if (Has(Identity, Constants.XmppProperties.Nationality))
				Items.Add((ServiceRef.Localizer[nameof(AppResources.Nationality)].Value, null));

			if (Has(Identity, Constants.XmppProperties.Gender))
				Items.Add((ServiceRef.Localizer[nameof(AppResources.Gender)].Value, null));

			string Organization = JoinParts(Identity, Constants.XmppProperties.OrgName, Constants.XmppProperties.OrgNumber,
				Constants.XmppProperties.OrgRole, Constants.XmppProperties.OrgDepartment, Constants.XmppProperties.OrgAddress,
				Constants.XmppProperties.OrgAddress2, Constants.XmppProperties.OrgArea, Constants.XmppProperties.OrgZipCode,
				Constants.XmppProperties.OrgCity, Constants.XmppProperties.OrgRegion, Constants.XmppProperties.OrgCountry);
			if (Organization.Length > 0)
				Items.Add((ServiceRef.Localizer[nameof(AppResources.PetitionSharedOrganization)].Value, Organization));

			if (Has(Identity, Constants.XmppProperties.Phone) || Has(Identity, Constants.XmppProperties.EMail))
				Items.Add((ServiceRef.Localizer[nameof(AppResources.PetitionSharedPhoneAndEmail)].Value, null));

			// Everything else the ID holds is shared too, so the list says so rather than leave it out, naming only what the ID
			// has.
			if (HasOtherDetails || HasOtherFiles)
			{
				string Title = HasOtherDetails && HasOtherFiles ? ServiceRef.Localizer[nameof(AppResources.IdSharedOtherDetailsAndFiles)].Value
					: HasOtherDetails ? ServiceRef.Localizer[nameof(AppResources.IdSharedOtherDetails)].Value
					: ServiceRef.Localizer[nameof(AppResources.IdSharedAttachedFiles)].Value;
				string? ForAnHour = HasOtherFiles && !HasPhoto ? ServiceRef.Localizer[nameof(AppResources.IdSharedFilesOnlyForAnHour)].Value : null;

				Items.Add((Title, ForAnHour));
			}

			List<IdDetail> Result = [];
			for (int i = 0; i < Items.Count; i++)
				Result.Add(new IdDetail(Items[i].Title, Items[i].Value, i > 0));

			return Result;
		}

		/// <summary>
		/// Gets if an ID holds a property.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <param name="Name">The property's name.</param>
		/// <returns>If it holds a value for it.</returns>
		private static bool Has(LegalIdentity Identity, string Name)
		{
			return !string.IsNullOrWhiteSpace(Identity[Name]);
		}

		/// <summary>
		/// Joins the values of some properties of an ID with commas, leaving out those it does not hold. A country is written
		/// by its name, not its code.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <param name="Names">The properties' names, in order.</param>
		/// <returns>The joined values, or an empty text.</returns>
		private static string JoinParts(LegalIdentity Identity, params string[] Names)
		{
			IEnumerable<string> Parts = Names
				.Select(Name => ShownValue(Name, Identity[Name]?.Trim() ?? string.Empty))
				.Where(Value => Value.Length > 0);

			return string.Join(", ", Parts);
		}

		/// <summary>
		/// Gets a property's value as the list shows it: a country by its name and a name with capitals where names have them,
		/// as the ID page shows them, and anything else as it is.
		/// </summary>
		/// <param name="Name">The property's name.</param>
		/// <param name="Value">The property's value, trimmed.</param>
		/// <returns>The value to show.</returns>
		private static string ShownValue(string Name, string Value)
		{
			if (Value.Length == 0)
				return Value;

			return Name switch
			{
				Constants.XmppProperties.Country or Constants.XmppProperties.OrgCountry => ISO_3166_1.ToName(Value) ?? Value,
				Constants.XmppProperties.FirstName or Constants.XmppProperties.LastNames or
					Constants.XmppProperties.FullName => PersonName.Capitalize(Value),
				Constants.XmppProperties.MiddleNames => PersonName.Capitalize(Value, false),
				_ => Value
			};
		}
	}
}
