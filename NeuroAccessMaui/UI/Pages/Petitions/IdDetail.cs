using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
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
		/// the ID holds is listed, with the address spelled out.
		/// </summary>
		/// <param name="Identity">The ID that is shared.</param>
		/// <returns>The details, in the order the page shows them.</returns>
		public static IReadOnlyList<IdDetail> SharedBy(LegalIdentity? Identity)
		{
			List<(string Title, string? Value)> Items = [];

			if (Identity is null)
				return [];

			bool HasPhoto = Identity.Attachments?.Any(Attachment => Attachment.ContentType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ?? false) ?? false;
			bool HasName = Has(Identity, Constants.XmppProperties.FirstName) || Has(Identity, Constants.XmppProperties.LastNames) ||
				Has(Identity, Constants.XmppProperties.FullName);

			if (HasName || HasPhoto)
			{
				Items.Add((HasPhoto ? ServiceRef.Localizer[nameof(AppResources.PetitionSharedNameAndPhoto)].Value
					: ServiceRef.Localizer[nameof(AppResources.Name)].Value, null));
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
		/// Joins the values of some properties of an ID with commas, leaving out those it does not hold.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <param name="Names">The properties' names, in order.</param>
		/// <returns>The joined values, or an empty text.</returns>
		private static string JoinParts(LegalIdentity Identity, params string[] Names)
		{
			IEnumerable<string> Parts = Names
				.Select(Name => Identity[Name]?.Trim() ?? string.Empty)
				.Where(Value => Value.Length > 0);

			return string.Join(", ", Parts);
		}
	}
}
