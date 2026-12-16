using NeuroAccessMaui.Services.Identity.Card;

namespace NeuroAccessMaui.UI.Pages.Identity.ViewIdentity
{
	/// <summary>
	/// Decides what the ID page shows: whose ID it is, the state its card shows, what the ID is called, which actions it
	/// offers, and the name at the top.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </para>
	/// <para>
	/// The user's own ID takes its state, and whether it is a Personal ID or the basic ID, from the ID card service, so the
	/// page says the same as Home and Profile. Other IDs take their state from the identity alone, in the same words.
	/// </para>
	/// </remarks>
	public static class IdentityViewRules
	{
		/// <summary>
		/// Decides whose ID the page shows.
		/// </summary>
		/// <param name="IdentityId">The ID of the identity shown.</param>
		/// <param name="IdentityAddress">The chat address in the identity shown, if any.</param>
		/// <param name="OwnIdentityId">The ID of the identity the app uses for the user, if any.</param>
		/// <param name="OwnAddress">The user's chat address, if known.</param>
		/// <returns>Whose ID it is.</returns>
		public static IdentityViewer ViewerOf(string? IdentityId, string? IdentityAddress, string? OwnIdentityId, string? OwnAddress)
		{
			if (!string.IsNullOrEmpty(IdentityId) && string.Equals(IdentityId, OwnIdentityId, StringComparison.Ordinal))
				return IdentityViewer.Own;

			if (!string.IsNullOrEmpty(IdentityAddress) && !string.IsNullOrEmpty(OwnAddress) &&
				string.Equals(IdentityAddress, OwnAddress, StringComparison.OrdinalIgnoreCase))
			{
				return IdentityViewer.OwnOther;
			}

			return IdentityViewer.Other;
		}

		/// <summary>
		/// Gets the state the card shows for an ID that is not the one the app uses for the user, from the identity alone.
		/// The states are the ID card's, so the chip uses the same words as Home. As on the ID card, an approved ID is a
		/// verified ID only when it has a name; without one it is a basic ID, such as the one from sign up, which only
		/// confirms a phone number or an email address.
		/// </summary>
		/// <param name="Status">The identity's state.</param>
		/// <param name="IsExpired">If the identity has passed its last valid moment.</param>
		/// <param name="HasName">If the identity has a person's name, or an organization's name.</param>
		/// <returns>The state. A state that is not known is never shown as valid.</returns>
		public static IdCardState StateOf(IdCardIdentityStatus Status, bool IsExpired, bool HasName)
		{
			if (Status == IdCardIdentityStatus.Approved && !IsExpired)
				return HasName ? IdCardState.Verified : IdCardState.BasicId;

			return Status switch
			{
				IdCardIdentityStatus.Approved => IdCardState.Expired,
				IdCardIdentityStatus.Created => IdCardState.Checking,
				IdCardIdentityStatus.Obsoleted => IdCardState.Replaced,
				IdCardIdentityStatus.Compromised => IdCardState.Blocked,
				_ => IdCardState.NotApproved
			};
		}

		/// <summary>
		/// Gets what the ID is called at the top of its card. Only the user's own ID is named, from the ID card service: a
		/// Personal ID has the user's name, and the basic ID from sign up has none. When the chip already says "Basic ID", the
		/// name is left out, so it is not said twice.
		/// </summary>
		/// <param name="Viewer">Whose ID it is.</param>
		/// <param name="State">The state the card shows.</param>
		/// <param name="HasName">If the ID card service found the user's name in the ID, that is, if <c>IdCard.FullName</c>
		/// is set.</param>
		/// <returns>What the ID is called.</returns>
		public static IdKind KindOf(IdentityViewer Viewer, IdCardState State, bool HasName)
		{
			if (Viewer != IdentityViewer.Own)
				return IdKind.None;

			if (HasName)
				return IdKind.PersonalId;

			// The basic ID's chip already says what it is, and without an ID there is nothing to name.
			return State is IdCardState.BasicId or IdCardState.NoId ? IdKind.None : IdKind.BasicId;
		}

		/// <summary>
		/// Decides which actions the page offers.
		/// </summary>
		/// <param name="Viewer">Whose ID it is.</param>
		/// <param name="Status">The state of the identity shown.</param>
		/// <param name="CanShowId">If the user's own ID can be shown, from the ID card service: it is approved and has not
		/// expired.</param>
		/// <param name="HasChatAddress">If the identity shown has a chat address, which messages and contacts need.</param>
		/// <param name="IsContact">If the person whose ID it is, is a contact.</param>
		/// <param name="Check">What the check of an ID that is not the user's own found. Only an ID checked now offers
		/// anything: one checked before, while the app is offline, or one that can't be found authentic offers nothing, so
		/// nothing is sent to the address it holds.</param>
		/// <param name="IsCurrent">If the ID is approved and valid now, from <see cref="IsCurrent"/>. Message and Add contact,
		/// which send to the ID's address and treat it as current, need it.</param>
		/// <param name="IsPersonalId">If the user's own ID is a Personal ID, with the user's name, rather than the basic ID. A
		/// Personal ID offers "Stop using this Personal ID" in place of starting over.</param>
		/// <returns>The actions.</returns>
		public static IdentityPageActions ActionsFor(IdentityViewer Viewer, IdCardIdentityStatus Status, bool CanShowId,
			bool HasChatAddress, bool IsContact, IdCheck Check = IdCheck.Checked, bool IsCurrent = true, bool IsPersonalId = false)
		{
			if (Viewer != IdentityViewer.Own && Check != IdCheck.Checked)
				return new IdentityPageActions();

			switch (Viewer)
			{
				case IdentityViewer.Own:
					bool HasId = Status != IdCardIdentityStatus.None;
					bool ShowsStop = ShowsStopPersonalId(Status, IsPersonalId);
					return new IdentityPageActions
					{
						ShowsShowId = CanShowId && Status == IdCardIdentityStatus.Approved,
						ShowsRenew = true,
						ShowsMove = HasId,
						ShowsReportMisused = Status is IdCardIdentityStatus.Approved or IdCardIdentityStatus.Created,
						ShowsStopPersonalId = ShowsStop,
						ShowsStartOver = HasId && !ShowsStop
					};

				case IdentityViewer.Other:
					return new IdentityPageActions
					{
						ShowsMessage = HasChatAddress && IsCurrent,
						ShowsAddContact = HasChatAddress && !IsContact && IsCurrent,
						ShowsRemoveContact = HasChatAddress && IsContact,
						ShowsTheirCode = true
					};

				default:
					return new IdentityPageActions();
			}
		}

		/// <summary>
		/// Gets if "Stop using this Personal ID" shows for the user's own ID: a Personal ID that is approved, also when it has
		/// expired or expires soon. The basic ID, and an ID that waits for approval or has ended, keep "Start over with a new
		/// ID" instead.
		/// </summary>
		/// <param name="Status">The state of the user's own ID.</param>
		/// <param name="IsPersonalId">If the ID is a Personal ID, with the user's name.</param>
		/// <returns>If the action shows.</returns>
		public static bool ShowsStopPersonalId(IdCardIdentityStatus Status, bool IsPersonalId)
		{
			return Status == IdCardIdentityStatus.Approved && IsPersonalId;
		}

		/// <summary>
		/// Gets if the card is drawn in the main colour, as an ID that can be used is. Other states use a plain card, so an
		/// ID that can't be used never looks like one that can.
		/// </summary>
		/// <param name="State">The state the card shows.</param>
		/// <returns>If the card is drawn in the main colour.</returns>
		public static bool UsesAccentCard(IdCardState State)
		{
			return State is IdCardState.Verified or IdCardState.ExpiresSoon;
		}

		/// <summary>
		/// Gets if the card is drawn in the main colour, with the shield, as a verified ID is: only for an ID checked now, in a
		/// state that can be used. An ID checked only before, while the app is offline, is never drawn as verified.
		/// </summary>
		/// <param name="State">The state the card shows.</param>
		/// <param name="Check">What the check found; the user's own ID counts as checked.</param>
		/// <returns>If the card is drawn as a verified ID.</returns>
		public static bool UsesAccentCard(IdCardState State, IdCheck Check)
		{
			return Check == IdCheck.Checked && UsesAccentCard(State);
		}

		/// <summary>
		/// Gets if the page shows what an ID holds: its name, details and photos. The user's own ID always does. Any other ID,
		/// such as one in a chat message, does when it was found authentic, now or before, whatever its state.
		/// </summary>
		/// <param name="Viewer">Whose ID it claims to be.</param>
		/// <param name="Check">What the check found.</param>
		/// <returns>If the ID's details show.</returns>
		public static bool ShowsDetails(IdentityViewer Viewer, IdCheck Check)
		{
			return Viewer == IdentityViewer.Own || IdCheckRules.ShowsDetails(Check);
		}

		/// <summary>
		/// Gets if the state the card shows means the ID can be used now: verified, about to expire, or the basic ID, also when
		/// it is about to expire. Other states, such as expired, replaced, waiting for approval or turned down, can't.
		/// </summary>
		/// <param name="State">The state the card shows.</param>
		/// <returns>If the ID is current.</returns>
		public static bool IsCurrent(IdCardState State)
		{
			return State is IdCardState.Verified or IdCardState.ExpiresSoon or IdCardState.BasicId or IdCardState.BasicExpiresSoon;
		}

		/// <summary>
		/// Gets if the card's chip says when the ID was last checked instead of its state: for an ID checked only before, in a
		/// state that would otherwise read as verified.
		/// </summary>
		/// <param name="State">The state the card shows.</param>
		/// <param name="Check">What the check found.</param>
		/// <returns>If the chip says when the ID was last checked.</returns>
		public static bool ShowsLastChecked(IdCardState State, IdCheck Check)
		{
			return Check == IdCheck.CheckedEarlier && State is IdCardState.Verified or IdCardState.ExpiresSoon;
		}

		/// <summary>
		/// Gets the name the app may show for an ID: the name it holds when the page shows its details, and none otherwise.
		/// </summary>
		/// <param name="Name">The name the ID holds, if any.</param>
		/// <param name="ShowsDetails">If the page shows the ID's details, from <see cref="ShowsDetails"/>.</param>
		/// <returns>The name, or null.</returns>
		public static string? ShownName(string? Name, bool ShowsDetails)
		{
			return ShowsDetails ? Name : null;
		}

		/// <summary>
		/// Gets the heading of the ID page.
		/// </summary>
		/// <param name="Viewer">Whose ID it is.</param>
		/// <param name="Check">What the check of an ID that is not the user's own found. An ID that can't be found authentic is
		/// headed "Unverified ID", never by the name or owner it claims.</param>
		/// <returns>Which heading the page shows.</returns>
		public static IdHeading HeadingOf(IdentityViewer Viewer, IdCheck Check = IdCheck.Checked)
		{
			if (!ShowsDetails(Viewer, Check))
				return IdHeading.Unverified;

			return Viewer switch
			{
				IdentityViewer.Own => IdHeading.YourId,
				IdentityViewer.OwnOther => IdHeading.YourOtherId,
				_ => IdHeading.TheirId
			};
		}

		/// <summary>
		/// Gets if another ID of the user's is one of the older IDs Your ID lists: it was made before the ID the app uses for
		/// the user, and it is not the application that waits for approval. A newer ID, such as a pending application, is not
		/// an older one.
		/// </summary>
		/// <param name="Id">The other ID's number.</param>
		/// <param name="Created">When the other ID was made.</param>
		/// <param name="OwnId">The number of the ID the app uses for the user.</param>
		/// <param name="OwnCreated">When the ID the app uses for the user was made.</param>
		/// <param name="ApplicationId">The number of the application that waits for approval, if any.</param>
		/// <returns>If the ID is listed as an older ID.</returns>
		public static bool IsOlderId(string? Id, DateTime Created, string? OwnId, DateTime OwnCreated, string? ApplicationId)
		{
			if (string.IsNullOrEmpty(Id) || string.Equals(Id, OwnId, StringComparison.OrdinalIgnoreCase))
				return false;

			if (!string.IsNullOrEmpty(ApplicationId) && string.Equals(Id, ApplicationId, StringComparison.OrdinalIgnoreCase))
				return false;

			return Created < OwnCreated;
		}

		/// <summary>
		/// Gets the name of the service that checked and issued an ID, from the address in the ID: the domain, without the
		/// account and without the "legal." part that names the service's ID component.
		/// </summary>
		/// <param name="Provider">The provider's address in the ID, such as <c>legal.example.org</c>, if any.</param>
		/// <returns>The name, such as <c>example.org</c>, or null if the ID names no provider.</returns>
		public static string? ProviderNameOf(string? Provider)
		{
			if (string.IsNullOrWhiteSpace(Provider))
				return null;

			string Name = Provider.Trim();

			int At = Name.IndexOf('@');
			if (At >= 0)
				Name = Name[(At + 1)..];

			int Slash = Name.IndexOf('/');
			if (Slash >= 0)
				Name = Name[..Slash];

			if (Name.StartsWith("legal.", StringComparison.OrdinalIgnoreCase))
				Name = Name["legal.".Length..];

			return Name.Length == 0 ? null : Name;
		}

		/// <summary>
		/// Gets the name of the person or organization the ID is for, for the picture's initials. An ID number is never a
		/// name.
		/// </summary>
		/// <param name="FullName">The full name in the ID, if any.</param>
		/// <param name="FriendlyName">The name the app uses for the ID elsewhere, such as an organization's, if any.</param>
		/// <param name="IdentityId">The ID's number.</param>
		/// <returns>The name, or null if the ID has none.</returns>
		public static string? PersonNameOf(string? FullName, string? FriendlyName, string? IdentityId)
		{
			if (!string.IsNullOrWhiteSpace(FullName))
				return FullName.Trim();

			if (!string.IsNullOrWhiteSpace(FriendlyName) && !string.Equals(FriendlyName, IdentityId, StringComparison.Ordinal))
				return FriendlyName.Trim();

			return null;
		}

		/// <summary>
		/// Gets the name at the top of the card: the person's or organization's name, or else the phone number or email
		/// address the ID holds, as the basic ID from sign up has no name.
		/// </summary>
		/// <param name="FullName">The full name in the ID, if any.</param>
		/// <param name="FriendlyName">The name the app uses for the ID elsewhere, such as an organization's, if any.</param>
		/// <param name="IdentityId">The ID's number.</param>
		/// <param name="Phone">The phone number in the ID, if any.</param>
		/// <param name="EMail">The email address in the ID, if any.</param>
		/// <returns>The name, or null if the ID holds none of them.</returns>
		public static string? DisplayNameOf(string? FullName, string? FriendlyName, string? IdentityId, string? Phone, string? EMail)
		{
			string? Name = PersonNameOf(FullName, FriendlyName, IdentityId);
			if (Name is not null)
				return Name;

			if (!string.IsNullOrWhiteSpace(Phone))
				return Phone.Trim();

			if (!string.IsNullOrWhiteSpace(EMail))
				return EMail.Trim();

			return null;
		}
	}
}
