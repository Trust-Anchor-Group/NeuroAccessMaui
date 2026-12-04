using System.Globalization;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Data;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using NeuroAccessMaui.UI.Pages.Main.Home;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Identity.IdentityCard
{
	/// <summary>
	/// Works out what the shared ID card shows for an ID, the one way Your ID and Show my ID both use, so the two always show
	/// an ID the same way.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The user's own ID takes its state, and whether it is a Personal ID or the basic ID, from the ID card service, so the
	/// card says the same as Home and Profile. Any other ID takes its state from the identity alone, in the same words, by the
	/// rules in <see cref="IdentityViewRules"/>.
	/// </para>
	/// <para>
	/// An ID from someone else that the app can't find authentic shows nothing it says: "Unverified" on a grey chip, and no
	/// person. One found authentic only before, while the app is offline, says when it was last checked instead of
	/// "Verified".
	/// </para>
	/// </remarks>
	public static class IdentityCardBuilder
	{
		/// <summary>
		/// The key of the card's state for an ID the app could not check, which keys the card's automation id.
		/// </summary>
		private const string unverifiedStateKey = "unverified";

		/// <summary>
		/// Works out what the card shows for an ID.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <param name="Viewer">Whose ID it is.</param>
		/// <param name="OwnCard">The user's ID card, for the user's own ID, if it could be read. Without it, the state is
		/// worked out from the ID.</param>
		/// <param name="Check">What the check of an ID that is not the user's own found. One that can't be found authentic is
		/// shown as an unverified ID, without anything it says.</param>
		/// <param name="LastCheckedUtc">When the ID was last found authentic, for an ID found authentic only before.</param>
		/// <returns>What the card shows, and the facts behind it.</returns>
		public static IdentityCardResult Build(LegalIdentity Identity, IdentityViewer Viewer, IdCard? OwnCard, IdCheck Check,
			DateTime LastCheckedUtc)
		{
			ArgumentNullException.ThrowIfNull(Identity);

			bool ShowsDetails = IdentityViewRules.ShowsDetails(Viewer, Check);
			IdCardIdentityStatus Status = OwnIdActions.StatusOf(Identity);
			string? FullName = IdentityViewRules.ShownName(OwnCard is null ? FullNameOf(Identity) : OwnCard.FullName, ShowsDetails);
			string? OrgName = IdentityViewRules.ShownName(Identity[Constants.XmppProperties.OrgName], ShowsDetails);

			// As on the ID card, an approved ID is verified only when it has a name; an organization's name counts.
			bool HasName = FullName is not null || !string.IsNullOrWhiteSpace(OrgName);
			IdCard Card = OwnCard ?? CardOf(Identity, Status, Viewer, FullName, HasName);
			HomeIdCard Shown = HomeIdCard.From(Card);
			string? FriendlyName = IdentityViewRules.ShownName(ContactInfo.GetFriendlyName(Identity), ShowsDetails);
			string Address = Identity.GetJid();

			if (!ShowsDetails)
				Shown = UnverifiedCardOf(Shown);
			else if (IdentityViewRules.ShowsLastChecked(Card.State, Check))
				Shown = LastCheckedCardOf(Shown, LastCheckedUtc);

			IdCheck ShownCheck = Viewer == IdentityViewer.Own ? IdCheck.Checked : Check;
			string? PersonName = IdentityViewRules.PersonNameOf(FullName, FriendlyName, Identity.Id);
			string? DisplayName = ShowsDetails
				? IdentityViewRules.DisplayNameOf(FullName, FriendlyName, Identity.Id,
					Identity[Constants.XmppProperties.Phone], Identity[Constants.XmppProperties.EMail])
				: null;
			string? Provider = IdentityViewRules.ProviderNameOf(Identity.Provider);

			IdentityCardFace Face = new()
			{
				StateKey = Shown.StateKey,
				KindText = KindTextOf(IdentityViewRules.KindOf(Viewer, Card.State, Card.FullName is not null)),
				ChipText = Shown.ChipText,
				ChipTint = Shown.ChipTint,
				ChipIcon = Shown.ChipIcon,
				UsesAccentCard = IdentityViewRules.UsesAccentCard(Card.State, ShownCheck),
				DisplayName = DisplayName,
				PersonName = PersonName,
				ColorKey = !ShowsDetails || string.IsNullOrEmpty(Address) ? Identity.Id : Address,
				AvatarTint = Shown.AvatarTint,
				PhotoDescription = PhotoDescriptionOf(PersonName),
				BornText = ShowsDetails ? BornTextOf(Identity) : null,
				NationalityText = ShowsDetails ? NationalityTextOf(Identity) : null,
				ValidUntilText = ValidUntilTextOf(Card, Shown, ShowsDetails),
				Body = Viewer == IdentityViewer.Own ? Shown.Body : null,
				VerifiedByText = IdentityCardRules.ShowsVerifiedBy(Card.State, ShownCheck, Provider)
					? ServiceRef.Localizer[nameof(AppResources.IdVerifiedBy), Provider ?? string.Empty].Value
					: null
			};

			return new IdentityCardResult(Card, Shown, ShownCheck, ShowsDetails, Status, DisplayName, Face);
		}

		/// <summary>
		/// Works out the card for an ID that the ID card service does not describe: someone else's, another of the user's,
		/// or the user's own when its card could not be read. The user's own ID gets its state by the service's rules.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <param name="Status">The ID's state.</param>
		/// <param name="Viewer">Whose ID it is.</param>
		/// <param name="FullName">The full name in the ID, if any.</param>
		/// <param name="HasName">If the ID has a person's or an organization's name, which an approved ID needs to be shown
		/// as verified.</param>
		/// <returns>The card.</returns>
		public static IdCard CardOf(LegalIdentity Identity, IdCardIdentityStatus Status, IdentityViewer Viewer, string? FullName,
			bool HasName)
		{
			DateTime Now = DateTime.UtcNow;
			DateTime? ValidTo = Identity.To == DateTime.MinValue || Identity.To == DateTime.MaxValue
				? null
				: IdCardStateMapper.ToUtc(Identity.To);

			IdCardFacts Facts = new()
			{
				IdentityStatus = Status,
				IdentityHasName = FullName is not null,
				IdentityValidTo = ValidTo,
				Now = Now,
				LocalOffset = TimeZoneInfo.Local.GetUtcOffset(Now)
			};

			bool IsOwn = Viewer == IdentityViewer.Own;

			return new IdCard
			{
				State = IsOwn ? IdCardStateMapper.Map(Facts) : IdentityViewRules.StateOf(Status, IdCardStateMapper.IsExpired(Facts), HasName),
				Identity = Identity,
				FullName = FullName,
				ValidTo = ValidTo,
				DaysLeft = IdCardStateMapper.DaysLeft(Facts),
				CanShowId = IsOwn && IdCardStateMapper.IsUsable(Facts)
			};
		}

		/// <summary>
		/// Gets the full name in an ID: its full name, or its first, middle and last names. An ID without both a first and a
		/// last name has none, as the ID card service sees it.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>The name, or null if the ID has none.</returns>
		public static string? FullNameOf(LegalIdentity Identity)
		{
			string? FullName = Identity[Constants.XmppProperties.FullName];
			if (!string.IsNullOrWhiteSpace(FullName))
				return PersonName.Capitalize(FullName);

			if (string.IsNullOrWhiteSpace(Identity[Constants.XmppProperties.FirstName]) ||
				string.IsNullOrWhiteSpace(Identity[Constants.XmppProperties.LastNames]))
			{
				return null;
			}

			string Name = ContactInfo.GetFullName(Identity);
			return string.IsNullOrWhiteSpace(Name) ? null : Name;
		}

		/// <summary>
		/// Writes a date as the ID card shows it, such as "19 Nov 2026", on the phone's calendar.
		/// </summary>
		/// <param name="Moment">The moment, in UTC or without a time zone, as the server sends it.</param>
		/// <returns>The date in words.</returns>
		public static string DateText(DateTime Moment)
		{
			return IdCardStateMapper.ToUtc(Moment).ToLocalTime().ToString("d MMM yyyy", CultureInfo.CurrentCulture);
		}

		/// <summary>
		/// Gets what the card shows for an ID the app could not check: "Unverified" on a grey chip with a warning sign, no
		/// person, and nothing the ID says, such as when it is valid until.
		/// </summary>
		/// <param name="Card">What the card would show for the ID.</param>
		/// <returns>What the card shows instead.</returns>
		private static HomeIdCard UnverifiedCardOf(HomeIdCard Card)
		{
			return Card with
			{
				StateKey = unverifiedStateKey,
				ShowsPerson = false,
				Name = null,
				AvatarTint = Tint.Grey,
				ChipText = ServiceRef.Localizer[nameof(AppResources.IdUnverifiedChip)].Value,
				ChipTint = Tint.Grey,
				ChipIcon = KitIcons.Warning,
				ValidUntilText = null,
				Title = null,
				Body = null,
				Action = IdCardAction.None,
				ApplicationActionText = null,
				ShowsShowId = false
			};
		}

		/// <summary>
		/// Gets what the card shows for an ID found authentic only before, while the app is offline, in a state that would read
		/// as verified: when it was last checked, on a grey chip, and never "Verified".
		/// </summary>
		/// <param name="Card">What the card would show for the ID.</param>
		/// <param name="LastCheckedUtc">When the ID was last found authentic.</param>
		/// <returns>What the card shows instead.</returns>
		private static HomeIdCard LastCheckedCardOf(HomeIdCard Card, DateTime LastCheckedUtc)
		{
			return Card with
			{
				AvatarTint = Tint.Grey,
				ChipText = ServiceRef.Localizer[nameof(AppResources.IdLastChecked), DateText(LastCheckedUtc)].Value,
				ChipTint = Tint.Grey,
				ChipIcon = KitIcons.Clock,
				ShowsShowId = false
			};
		}

		/// <summary>
		/// Gets what an ID is called on its card.
		/// </summary>
		/// <param name="Kind">What the ID is.</param>
		/// <returns>The name, or null when the card names no ID.</returns>
		private static string? KindTextOf(IdKind Kind)
		{
			return Kind switch
			{
				IdKind.PersonalId => ServiceRef.Localizer[nameof(AppResources.PersonalId)].Value,
				IdKind.BasicId => ServiceRef.Localizer[nameof(AppResources.IdCardChipBasic)].Value,
				_ => null
			};
		}

		/// <summary>
		/// Says when the person was born, from the date of birth in an ID.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>The text, or null when the ID has no valid date of birth.</returns>
		private static string? BornTextOf(LegalIdentity Identity)
		{
			DateTime? Born = IdentityCardRules.BirthDateOf(Identity[Constants.XmppProperties.BirthDay],
				Identity[Constants.XmppProperties.BirthMonth], Identity[Constants.XmppProperties.BirthYear]);

			if (!Born.HasValue)
				return null;

			string Date = Born.Value.ToString("d MMM yyyy", CultureInfo.CurrentCulture);
			return ServiceRef.Localizer[nameof(AppResources.IdBornOn), Date].Value;
		}

		/// <summary>
		/// Says the person's nationality, by the name of the country, from the nationality in an ID.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>The text, or null when the ID has no nationality.</returns>
		private static string? NationalityTextOf(LegalIdentity Identity)
		{
			string? Code = IdentityCardRules.NationalityCodeOf(Identity[Constants.XmppProperties.Nationality]);
			if (Code is null)
				return null;

			string Country = ISO_3166_1.ToName(Code) ?? Code;
			return ServiceRef.Localizer[nameof(AppResources.IdCardNationality), Country].Value;
		}

		/// <summary>
		/// Says when the ID is valid until: as Home says it for a verified ID, and also for one that expires soon, whose chip
		/// says how soon but not the day. An ID whose details don't show says nothing.
		/// </summary>
		/// <param name="Card">The ID card the state comes from.</param>
		/// <param name="Shown">The state of the ID, as the card shows it.</param>
		/// <param name="ShowsDetails">If the ID's details show.</param>
		/// <returns>The text, or null.</returns>
		private static string? ValidUntilTextOf(IdCard Card, HomeIdCard Shown, bool ShowsDetails)
		{
			if (!ShowsDetails)
				return null;

			if (!string.IsNullOrEmpty(Shown.ValidUntilText))
				return Shown.ValidUntilText;

			if (Card.State != IdCardState.ExpiresSoon || !Card.ValidTo.HasValue)
				return null;

			return ServiceRef.Localizer[nameof(AppResources.IdCardValidUntil), DateText(Card.ValidTo.Value)].Value;
		}

		/// <summary>
		/// Gets what screen readers say for the ID's photo.
		/// </summary>
		/// <param name="PersonName">The name of the person or organization the ID is for, if any.</param>
		/// <returns>The description.</returns>
		private static string PhotoDescriptionOf(string? PersonName)
		{
			return string.IsNullOrEmpty(PersonName)
				? ServiceRef.Localizer[nameof(AppResources.IdPhotoInId)].Value
				: ServiceRef.Localizer[nameof(AppResources.IdPhotoOf), PersonName].Value;
		}
	}
}
