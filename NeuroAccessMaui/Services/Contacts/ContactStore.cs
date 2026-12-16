using System.Globalization;
using NeuroAccessMaui.Services.Contacts.VCard;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Profiles;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Contracts;
using Waher.Persistence;
using Waher.Persistence.Filters;
using Waher.Runtime.Settings;
using Waher.Security;
using static NeuroAccessMaui.Services.Contacts.ContactCardRules;

namespace NeuroAccessMaui.Services.Contacts
{
	/// <summary>
	/// The user's contacts, each stored as a contact card. Finds, saves, removes, imports and exports contacts, and keeps
	/// them in step with the server's contact list.
	/// </summary>
	public static class ContactStore
	{
		/// <summary>
		/// The largest contact file that is read, in characters.
		/// </summary>
		public const int MaxImportLength = MaxLength;

		private static readonly SemaphoreSlim syncLock = new(1, 1);

		/// <summary>
		/// Raised when a contact has been added, changed or removed.
		/// </summary>
		public static event EventHandler? Changed;

		internal static string Owner => OwnIdReading.OwnAddress()?.ToLowerInvariant() ?? string.Empty;

		internal static FilterFieldEqualTo OwnerFilter()
		{
			return new FilterFieldEqualTo(nameof(Contact.OwnerBareJid), Owner.Length == 0 ? "-" : Owner);
		}

		internal static void CheckOwner(string Account)
		{
			if (Account.Length == 0 || Account != Owner)
				throw new InvalidOperationException("The contact account changed.");
		}

		#region Finding

		/// <summary>
		/// Gets all contacts, sorted by name.
		/// </summary>
		/// <returns>The contacts.</returns>
		public static async Task<IReadOnlyList<Contact>> GetAllAsync()
		{
			IEnumerable<Contact> Found = await Database.Find<Contact>(OwnerFilter(), "SortKey");
			return [.. Found];
		}

		/// <summary>
		/// Finds the contact that chats at an address.
		/// </summary>
		/// <param name="ChatAddress">The chat address.</param>
		/// <returns>The contact, if found.</returns>
		public static async Task<Contact?> FindByChatAddressAsync(string? ChatAddress)
		{
			if (string.IsNullOrWhiteSpace(ChatAddress))
				return null;

			return await Database.FindFirstIgnoreRest<Contact>(new FilterAnd(OwnerFilter(), new FilterFieldEqualTo("ChatAddress", new CaseInsensitiveString(ChatAddress))));
		}

		/// <summary>
		/// Finds the contact with a legal ID.
		/// </summary>
		/// <param name="LegalId">The legal ID.</param>
		/// <returns>The contact, if found.</returns>
		public static async Task<Contact?> FindByLegalIdAsync(string? LegalId)
		{
			if (string.IsNullOrWhiteSpace(LegalId))
				return null;

			return await Database.FindFirstIgnoreRest<Contact>(new FilterAnd(OwnerFilter(), new FilterFieldEqualTo("LegalId", new CaseInsensitiveString(LegalId))));
		}

		/// <summary>
		/// Finds the contact with a card's unique ID.
		/// </summary>
		/// <param name="Uid">The unique ID.</param>
		/// <returns>The contact, if found.</returns>
		public static async Task<Contact?> FindByUidAsync(string? Uid)
		{
			if (string.IsNullOrWhiteSpace(Uid))
				return null;

			return await Database.FindFirstIgnoreRest<Contact>(new FilterAnd(OwnerFilter(), new FilterFieldEqualTo("Uid", Uid)));
		}

		/// <summary>
		/// Finds a contact by chat address, or else by legal ID.
		/// </summary>
		/// <param name="ChatAddress">The chat address, if known.</param>
		/// <param name="LegalId">The legal ID, if known.</param>
		/// <returns>The contact, if found.</returns>
		public static async Task<Contact?> FindAsync(string? ChatAddress, string? LegalId)
		{
			return await FindByChatAddressAsync(ChatAddress) ?? await FindByLegalIdAsync(LegalId);
		}

		/// <summary>
		/// The name to show for a person, from the contacts: by chat address, or else by legal ID.
		/// </summary>
		/// <param name="Address">A chat address or a legal ID.</param>
		/// <returns>The contact's name, or null if the person is not a contact.</returns>
		public static async Task<string?> TryGetNameAsync(string? Address)
		{
			if (string.IsNullOrWhiteSpace(Address))
				return null;

			Contact? Found = await FindAsync(Address, Address);
			return string.IsNullOrWhiteSpace(Found?.DisplayName) ? null : Found.DisplayName;
		}

		#endregion

		#region Saving

		/// <summary>
		/// Saves a contact with its card. The card's unique ID and change time are set, and the contact's derived fields are
		/// updated from it. Imported address book entries can be local to the phone.
		/// </summary>
		/// <param name="Contact">The contact, new or stored.</param>
		/// <param name="Card">The contact's card.</param>
		/// <returns>A task that completes when the card is saved.</returns>
		public static async Task SaveAsync(Contact Contact, VCard.VCard Card)
		{
			await syncLock.WaitAsync();
			try
			{
				await SaveCardAsync(Contact, Card);
				if (Contact.CanChat)
					await RuntimeSettings.SetAsync(RemovalKey(Contact.OwnerBareJid, Contact.ChatAddress), false);
			}
			finally
			{
				syncLock.Release();
			}

			RaiseChanged();
		}

		private static async Task SaveCardAsync(Contact Contact, VCard.VCard Card)
		{
			CheckOwner(Contact.OwnerBareJid);
			string ChatAddress = EnsureChatLink(Card) ?? string.Empty;

			if (string.IsNullOrWhiteSpace(Card.Uid))
				Card.Uid = "urn:uuid:" + Guid.NewGuid().ToString();

			if (string.IsNullOrWhiteSpace(Card.FormattedName))
			{
				if (ChatAddress.Length > 0 && string.IsNullOrWhiteSpace(Card.DisplayName) && Card.Emails.Count == 0 && Card.Telephones.Count == 0)
					Contact.AutomaticName = true;

				Card.FormattedName = NameOf(Card);
			}

			DateTime Now = DateTime.UtcNow;
			Card.Rev = Now.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

			Contact.Uid = Card.Uid ?? string.Empty;
			Contact.VCardText = VCardWriter.Write(Card);
			Contact.DisplayName = NameOf(Card);
			Contact.SortKey = SortKeyOf(Contact.DisplayName);
			Contact.ChatAddress = ChatAddress;
			Contact.LegalId = Card.GetValue(LegalIdProperty)?.Trim() ?? string.Empty;
			Contact.Labels = Card.Categories.Count > 0 ? [.. Card.Categories] : null;
			Contact.Updated = Now;

			if (string.IsNullOrEmpty(Contact.ObjectId))
			{
				Contact.Created = Now;
				await Database.Insert(Contact);
			}
			else
				await Database.Update(Contact);
		}

		/// <summary>
		/// Removes a contact and remembers to remove its roster entry even if the phone is offline.
		/// </summary>
		/// <param name="Contact">The contact.</param>
		/// <returns>A task that completes when the local removal is saved.</returns>
		public static async Task DeleteAsync(Contact Contact)
		{
			await syncLock.WaitAsync();
			try
			{
				CheckOwner(Contact.OwnerBareJid);
				if (Contact.CanChat)
				{
					await ContactPairings.RemoveAsync(Contact.ChatAddress);
					await RuntimeSettings.SetAsync(RemovalKey(Contact.OwnerBareJid, Contact.ChatAddress), true);
				}

				if (!string.IsNullOrEmpty(Contact.ObjectId))
					await Database.Delete(Contact);
			}
			finally
			{
				syncLock.Release();
			}

			RaiseChanged();
			if (Contact.CanChat && AccountConnection.IsConnected)
				await SyncAsync();
		}

		/// <summary>
		/// Adds a person as a contact, or updates their contact, from what is known about them: their ID, their chat address
		/// and the name they gave. Fields the user has typed are kept.
		/// </summary>
		/// <param name="ChatAddress">Their chat address.</param>
		/// <param name="Identity">Their ID, if known. It should have been checked by the app.</param>
		/// <param name="Name">The name they gave, if any, such as in a request.</param>
		/// <returns>The contact.</returns>
		/// <exception cref="ArgumentException">If the chat address is empty.</exception>
		public static async Task<Contact> AddOrUpdateAsync(string ChatAddress, LegalIdentity? Identity, string? Name)
		{
			if (string.IsNullOrWhiteSpace(ChatAddress))
				throw new ArgumentException("A contact needs a chat address.", nameof(ChatAddress));

			string Account = Owner;
			await syncLock.WaitAsync();
			Contact Contact;
			try
			{
				CheckOwner(Account);
				Contact = await FindByChatAddressAsync(ChatAddress) ?? new Contact { OwnerBareJid = Account };
				VCard.VCard Card = string.IsNullOrEmpty(Contact.ObjectId) ? new VCard.VCard() : Contact.GetCard();

				if (Identity is not null)
				{
					bool FromIdentity = Contact.LegalIdentity is not null && Card.Name is VCardName Parts &&
						PersonName.IsWholeName(Card.FormattedName, Parts.Given, Parts.Additional, Parts.Family);
					string? Alias = Contact.AutomaticName || FromIdentity ? null : Card.FormattedName;
					FillFromIdentity(Card, Identity);
					if (Alias is not null)
						Card.FormattedName = Alias;

					Contact.AutomaticName = false;
					Contact.LegalIdentity = Identity;
					Contact.IsVerified = Identity.State == IdentityState.Approved;
				}

				if (ChatAddressOf(Card) is null)
					Card.AddImpp(ChatScheme + XmppClient.GetBareJID(ChatAddress.Trim()));

				if ((Contact.AutomaticName || string.IsNullOrWhiteSpace(Card.DisplayName)) && !string.IsNullOrWhiteSpace(Name))
				{
					Card.FormattedName = Name.Trim();
					Contact.AutomaticName = false;
				}

				await SaveCardAsync(Contact, Card);
				await RuntimeSettings.SetAsync(RemovalKey(Account, ChatAddress), false);
			}
			finally
			{
				syncLock.Release();
			}

			RaiseChanged();
			return Contact;
		}

		/// <summary>
		/// Fills a card with what a person's ID says: name, organization, phone, email, address and birthday, and the legal ID.
		/// Values the card has already are kept, and values the ID adds are added.
		/// </summary>
		/// <param name="Card">The card.</param>
		/// <param name="Identity">The ID.</param>
		public static void FillFromIdentity(VCard.VCard Card, LegalIdentity Identity)
		{
			string First = Identity[Constants.XmppProperties.FirstName] ?? string.Empty;
			string Middle = Identity[Constants.XmppProperties.MiddleNames] ?? string.Empty;
			string Last = Identity[Constants.XmppProperties.LastNames] ?? string.Empty;
			string OrgName = Identity[Constants.XmppProperties.OrgName] ?? string.Empty;

			if (!string.IsNullOrWhiteSpace(First) || !string.IsNullOrWhiteSpace(Last))
			{
				Card.Name = new VCardName(Last.Trim(), First.Trim(), Middle.Trim(), string.Empty, string.Empty);
				Card.FormattedName = ContactInfo.GetFullName(First, Middle, Last);
			}
			else if (string.IsNullOrWhiteSpace(Card.FormattedName))
				Card.FormattedName = ContactInfo.GetFriendlyName(Identity);

			if (!string.IsNullOrWhiteSpace(OrgName) && Card.Organization.Count == 0)
			{
				string Department = Identity[Constants.XmppProperties.OrgDepartment] ?? string.Empty;
				Card.SetOrganization(string.IsNullOrWhiteSpace(Department) ? [OrgName.Trim()] : [OrgName.Trim(), Department.Trim()]);
			}

			string Role = Identity[Constants.XmppProperties.OrgRole] ?? string.Empty;
			if (!string.IsNullOrWhiteSpace(Role) && string.IsNullOrWhiteSpace(Card.Title))
				Card.Title = Role.Trim();

			string Phone = Identity[Constants.XmppProperties.Phone] ?? string.Empty;
			if (!string.IsNullOrWhiteSpace(Phone) && !Card.Telephones.Any(T => SamePhone(T.Value, Phone)))
				Card.AddTelephone(Phone, "cell");

			string Email = Identity[Constants.XmppProperties.EMail] ?? string.Empty;
			if (!string.IsNullOrWhiteSpace(Email) && !Card.Emails.Any(E => string.Equals(E.Value, Email.Trim(), StringComparison.OrdinalIgnoreCase)))
				Card.AddEmail(Email);

			string Street = Identity[Constants.XmppProperties.Address] ?? string.Empty;
			string City = Identity[Constants.XmppProperties.City] ?? string.Empty;
			if ((!string.IsNullOrWhiteSpace(Street) || !string.IsNullOrWhiteSpace(City)) && Card.Addresses.Count == 0)
			{
				string Street2 = Identity[Constants.XmppProperties.Address2] ?? string.Empty;
				Card.AddAddress(new VCardAddress(string.Empty, Street2.Trim(), Street.Trim(), City.Trim(),
					(Identity[Constants.XmppProperties.Region] ?? string.Empty).Trim(),
					(Identity[Constants.XmppProperties.ZipCode] ?? string.Empty).Trim(),
					(Identity[Constants.XmppProperties.Country] ?? string.Empty).Trim(), ["home"], null));
			}

			string Year = Identity[Constants.XmppProperties.BirthYear] ?? string.Empty;
			string Month = Identity[Constants.XmppProperties.BirthMonth] ?? string.Empty;
			string Day = Identity[Constants.XmppProperties.BirthDay] ?? string.Empty;
			if (string.IsNullOrWhiteSpace(Card.Birthday) &&
				int.TryParse(Year, NumberStyles.None, CultureInfo.InvariantCulture, out int Y) &&
				int.TryParse(Month, NumberStyles.None, CultureInfo.InvariantCulture, out int M) &&
				int.TryParse(Day, NumberStyles.None, CultureInfo.InvariantCulture, out int D) &&
				Y > 0 && M is >= 1 and <= 12 && D is >= 1 and <= 31)
			{
				Card.Birthday = Y.ToString("D4", CultureInfo.InvariantCulture) + "-" + M.ToString("D2", CultureInfo.InvariantCulture) + "-" +
					D.ToString("D2", CultureInfo.InvariantCulture);
			}

			Card.SetSingle(LegalIdProperty, Identity.Id);
		}

		/// <summary>
		/// The name to show for a card: its name, or else its first email address or phone number, or else its chat address.
		/// </summary>
		/// <param name="Card">The card.</param>
		/// <returns>The name. Never empty.</returns>
		public static string NameOf(VCard.VCard Card)
		{
			string? Name = Card.DisplayName;

			// A card made from someone's ID shows the name they go by, unless the user gave them a name of their own.
			if (Card.Name is VCardName Parts && !string.IsNullOrWhiteSpace(Card.GetValue(LegalIdProperty)) &&
				PersonName.IsWholeName(Name, Parts.Given, Parts.Additional, Parts.Family))
			{
				string Short = PersonName.Short(Parts.Given, Parts.Family);
				if (Short.Length > 0)
					return Short;
			}

			if (!string.IsNullOrWhiteSpace(Name))
				return Name.Trim();

			if (Card.Emails.Count > 0)
				return Card.Emails[0].Value;

			if (Card.Telephones.Count > 0)
				return Card.Telephones[0].Value;

			string? ChatAddress = ChatAddressOf(Card);
			if (!string.IsNullOrEmpty(ChatAddress))
			{
				int i = ChatAddress.IndexOf('@');
				return i > 0 ? ChatAddress[..i] : ChatAddress;
			}

			return "?";
		}

		private static string SortKeyOf(string Name)
		{
			string Key = Name.Trim();
			return Key.Length == 0 ? "~" : Key.ToUpper(CultureInfo.InvariantCulture);
		}

		private static void RaiseChanged()
		{
			try
			{
				Changed?.Invoke(null, EventArgs.Empty);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		#endregion

		#region Upgrade and roster

		private const string legacyOwner = "CONTACTS.LEGACY_OWNER";
		private const string upgradeComplete = "CONTACTS.CARDS_V2";

		/// <summary>
		/// Binds the old device-wide collections to the profile present at upgrade. An empty profile must never
		/// give its abandoned rows to the next account. A row is marked only after its card has been saved.
		/// </summary>
		/// <returns>A task that completes after local conversion, without requiring XMPP.</returns>
		internal static async Task MigrateAsync()
		{
			if (await RuntimeSettings.GetAsync(upgradeComplete, false))
				return;

			string Account = Owner;
			string Original = await RuntimeSettings.GetAsync(legacyOwner, string.Empty);
			if (Original.Length == 0)
			{
				Original = Account.Length == 0 ? "-" : Account;
				await RuntimeSettings.SetAsync(legacyOwner, Original);
				await Database.Provider.Flush();
			}

			if (Account != Original)
				return;

			foreach (MyProfile Profile in await Database.Find<MyProfile>())
			{
				if (string.IsNullOrEmpty(Profile.OwnerBareJid))
				{
					Profile.OwnerBareJid = Account;
					await Database.Update(Profile);
				}
			}

			foreach (Contact Contact in await Database.Find<Contact>())
			{
				if (!string.IsNullOrEmpty(Contact.OwnerBareJid))
					continue;

				Contact.OwnerBareJid = Account;
				VCard.VCard Card = Contact.GetCard();
				Contact.DisplayName = NameOf(Card);
				Contact.SortKey = SortKeyOf(Contact.DisplayName);
				Contact.AutomaticName = IsFallback(Card, Contact.ChatAddress);
				await Database.Update(Contact);
			}

			bool AlreadyMoved = await RuntimeSettings.GetAsync(Constants.Settings.ContactsMovedToCards, false);
			string Pending = await RuntimeSettings.GetAsync(Constants.Settings.ContactsMovedToCards + ".PendingIds", string.Empty);
			HashSet<string> Failed = new(Pending.Split(',', StringSplitOptions.RemoveEmptyEntries));
			bool Complete = true;
			List<ContactInfo> Converted = [];
			foreach (ContactInfo Info in await Database.Find<ContactInfo>())
			{
				if (!string.IsNullOrEmpty(Info.OwnerBareJid) || IsThing(Info))
					continue;

				try
				{
					// Early card builds left the source row behind even after the user removed its card.
					bool CanCreate = !AlreadyMoved && (Failed.Count == 0 || Failed.Contains(Info.ObjectId ?? string.Empty));
					await MigrateRowAsync(Account, Info, CanCreate);
					Converted.Add(Info);
				}
				catch (Exception Ex)
				{
					Complete = false;
					ServiceRef.LogService.LogException(Ex);
				}
			}

			// Persist the cards before marking any source rows. A restart can safely repeat a merge.
			await Database.Provider.Flush();
			foreach (ContactInfo Info in Converted)
			{
				Info.OwnerBareJid = Account;
				await Database.Update(Info);
			}

			if (Complete)
			{
				await ContactBackup.MigrateSettingsAsync(Account);
				await Database.Provider.Flush();
				await RuntimeSettings.SetAsync(upgradeComplete, true);
			}
		}

		/// <summary>Waits for an in-progress merge or roster update before taking the backup snapshot.</summary>
		/// <returns>The contacts after the current batch finishes.</returns>
		internal static async Task<IReadOnlyList<Contact>> GetSnapshotAsync()
		{
			await syncLock.WaitAsync();
			try
			{
				return await GetAllAsync();
			}
			finally
			{
				syncLock.Release();
			}
		}

		internal static async Task<bool> IsReadyAsync(string Account)
		{
			return await RuntimeSettings.GetAsync(upgradeComplete, false) ||
				await RuntimeSettings.GetAsync(legacyOwner, string.Empty) != Account;
		}

		private static async Task MigrateRowAsync(string Account, ContactInfo Info, bool CanCreate)
		{
			string? Address = ParseChatAddress(Info.BareJid?.Value) ??
				ParseChatAddress(Info.LegalIdentity?[Constants.XmppProperties.Jid]);
			string? Id = Info.LegalId?.Value;
			string Uid = "urn:neuroaccess:legacy:" + Info.ObjectId;
			Contact? Existing = Address is null ? await FindByUidAsync(Uid) : await FindByChatAddressAsync(Address);
			if (Existing is null && Address is not null && !CanCreate && !string.IsNullOrWhiteSpace(Info.BareJid))
				return;

			VCard.VCard Source = new() { Uid = Uid };
			if (Info.LegalIdentity is not null)
				FillFromIdentity(Source, Info.LegalIdentity);
			ApplyLegacyFields(Source, Address, Id, Info.FriendlyName, Info.BareJid);

			Contact Target = Existing ?? new Contact { OwnerBareJid = Account };
			VCard.VCard Card = Existing?.GetCard() ?? Source;
			if (Existing is not null)
				Merge(Card, Source, Target.AutomaticName);

			Target.AutomaticName = string.IsNullOrWhiteSpace(Card.DisplayName) || IsFallback(Card, Address);
			Target.IsBlocked |= Info.AllowSubscriptionFrom is false;
			if (Target.LegalIdentity is null && Info.LegalIdentity is LegalIdentity Identity &&
				string.Equals(Identity.Id, Card.GetValue(LegalIdProperty), StringComparison.OrdinalIgnoreCase))
			{
				Target.LegalIdentity = Identity;
				Target.IsVerified = Identity.State == IdentityState.Approved &&
					string.Equals(Identity[Constants.XmppProperties.Jid], Address, StringComparison.OrdinalIgnoreCase) && Address is not null;
			}

			await SaveCardAsync(Target, Card);
		}

		private static bool IsThing(ContactInfo Info)
		{
			return Info.IsThing is true || !string.IsNullOrEmpty(Info.NodeId) ||
				!string.IsNullOrEmpty(Info.SourceId) || !string.IsNullOrEmpty(Info.Partition);
		}

		private static string RemovalKey(string Account, string Address)
		{
			return "CONTACTS.REMOVE." + Account + "/" + Address.ToLowerInvariant();
		}

		/// <summary>
		/// Reconciles roster changes without granting presence or replacing names chosen by the user.
		/// </summary>
		/// <param name="Item">One pushed change, or null for the full roster.</param>
		/// <param name="Removed">Whether the server confirmed removal of the pushed item.</param>
		/// <returns>A task that completes when the available roster has been processed.</returns>
		internal static async Task SyncAsync(RosterItem? Item = null, bool Removed = false)
		{
			string Account = Owner;
			await syncLock.WaitAsync();
			try
			{
				if (!IsConnectedAs(Account))
					return;

				if (!await IsReadyAsync(Account))
				{
					await MigrateAsync();
					if (!await IsReadyAsync(Account))
						return;
				}

				bool Changed = false;
				RosterItem[] Items = Item is null ? ServiceRef.XmppService.Roster : [Item];
				foreach (RosterItem Entry in Items)
				{
					if (!IsConnectedAs(Account))
						return;

					try
					{
						if (Removed || Entry.State == SubscriptionState.Remove)
							await RuntimeSettings.SetAsync(RemovalKey(Account, Entry.BareJid), false);
						else
							Changed |= await ReconcileAsync(Account, Entry);
					}
					catch (Exception Ex)
					{
						ServiceRef.LogService.LogException(Ex);
					}
				}

				if (Changed)
					RaiseChanged();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
			finally
			{
				syncLock.Release();
			}
		}

		internal static bool IsConnectedAs(string Account)
		{
			return Account.Length > 0 && Account == Owner && AccountConnection.IsConnected &&
				string.Equals(Account, AccountConnection.OwnAddress, StringComparison.OrdinalIgnoreCase);
		}

		private static async Task<bool> ReconcileAsync(string Account, RosterItem Entry)
		{
			string Address = Entry.BareJid;
			if (string.Equals(Address, Account, StringComparison.OrdinalIgnoreCase) || ParseChatAddress(Address) is null)
				return false;

			Contact? Card = await FindByChatAddressAsync(Address);
			if (Card is null)
			{
				if (await RuntimeSettings.GetAsync(RemovalKey(Account, Address), false))
				{
					if (IsConnectedAs(Account) && ServiceRef.XmppService.GetRosterItem(Address) is not null)
						ServiceRef.XmppService.RemoveRosterItem(Address);

					return false;
				}

				IEnumerable<ContactInfo> Records = await Database.Find<ContactInfo>(new FilterFieldEqualTo("BareJid", Address));
				if (Records.Any(IsThing))
					return false;

				Card = new Contact { OwnerBareJid = Account, AutomaticName = true };
			}
			else
			{
				if (Card.IsBlocked || Card.StoppedSharing)
				{
					if (Entry.State is SubscriptionState.Both or SubscriptionState.From && IsConnectedAs(Account))
						ServiceRef.XmppService.RequestRevokePresenceSubscription(Address);

					if (Card.IsBlocked && Entry.State is SubscriptionState.Both or SubscriptionState.To && IsConnectedAs(Account))
						ServiceRef.XmppService.RequestPresenceUnsubscription(Address);
				}

				if (!Card.AutomaticName || string.IsNullOrWhiteSpace(Entry.Name) || Entry.Name.Trim() == Card.DisplayName)
					return false;
			}

			VCard.VCard Data = Card.GetCard();
			if (string.IsNullOrEmpty(Card.ObjectId))
				Data.AddImpp(ChatLinkOf(Address));
			Data.FormattedName = Entry.Name?.Trim();
			await SaveCardAsync(Card, Data);
			return true;
		}

		#endregion

		#region Import and export

		/// <summary>
		/// Previews usable cards, consolidating repeated entries before presenting the selection.
		/// </summary>
		/// <param name="Text">The contents of the contact file.</param>
		/// <returns>Import actions and the number of skipped or conflicting entries.</returns>
		public static async Task<ContactImportPreview> PreviewImportAsync(string Text)
		{
			if (Text.Length > MaxImportLength)
				throw new InvalidDataException();

			string Account = Owner;
			IReadOnlyList<Contact> Contacts = await GetAllAsync();
			CheckOwner(Account);
			List<ContactImportItem> Result = [];
			Dictionary<string, VCard.VCard> Seen = new(StringComparer.Ordinal);
			Dictionary<string, VCard.VCard> ByUid = new(StringComparer.Ordinal);
			int Skipped = 0;

			foreach (VCard.VCard Card in VCardReader.Parse(Text))
			{
				string? Address = EnsureChatLink(Card);
				if (Address is null && string.IsNullOrWhiteSpace(Card.DisplayName) &&
					Card.Emails.Count == 0 && Card.Telephones.Count == 0 && Card.GetValue(LegalIdProperty) is null)
				{
					Skipped++;
					continue;
				}

				Contact? Existing = Match(Card, Contacts);
				if (Existing is not null && (Conflicts(Existing.ChatAddress, Address) ||
					Conflicts(Existing.LegalId, Card.GetValue(LegalIdProperty))))
				{
					Skipped++;
					continue;
				}

				string Key = Existing is not null ? "stored:" + Existing.ObjectId : ImportKey(Card);
				if (Seen.TryGetValue(Key, out VCard.VCard? Previous) ||
					Card.Uid is string Id && ByUid.TryGetValue(Id, out Previous))
				{
					if (Conflicts(ChatAddressOf(Previous), Address) ||
						Conflicts(Previous.GetValue(LegalIdProperty), Card.GetValue(LegalIdProperty)))
						Skipped++;
					else
						Merge(Previous, Card);

					continue;
				}

				if (!string.IsNullOrEmpty(Card.Uid))
					ByUid.Add(Card.Uid, Card);
				Seen.Add(Key, Card);
				Result.Add(new ContactImportItem(Card, Existing, ContactImportKind.New, ContactFields.None) { Owner = Account });
			}

			for (int i = 0; i < Result.Count; i++)
			{
				ContactImportItem Item = Result[i];
				if (Item.Existing is not Contact Existing)
					continue;

				ContactFields Changes = Merge(Existing.GetCard(), Item.Card, Existing.AutomaticName);
				Result[i] = Item with
				{
					Kind = Changes == ContactFields.None ? ContactImportKind.Unchanged : ContactImportKind.Update,
					Changes = Changes
				};
			}

			return new ContactImportPreview(Result, Skipped);
		}

		/// <summary>
		/// Rechecks matches under the write lock so a roster update during the preview cannot create duplicates.
		/// Only account recovery can supply private preferences.
		/// </summary>
		/// <param name="Items">Chosen cards.</param>
		/// <param name="Backup">Account preferences when restoring.</param>
		/// <returns>The number of inserted or updated contacts.</returns>
		internal static async Task<int> ImportAsync(IEnumerable<ContactImportItem> Items, ContactBackupInfo? Backup = null)
		{
			int Count = 0;
			await syncLock.WaitAsync();
			try
			{
				List<Contact> Contacts = [.. await GetAllAsync()];
				foreach (ContactImportItem Item in Items)
				{
					CheckOwner(Item.Owner);
					Contact? Existing = Match(Item.Card, Contacts);
					if (Existing is not null && (Conflicts(Existing.ChatAddress, ChatAddressOf(Item.Card)) ||
						Conflicts(Existing.LegalId, Item.Card.GetValue(LegalIdProperty))))
						throw new InvalidDataException();

					Contact Contact = Existing ?? new Contact { OwnerBareJid = Item.Owner };
					VCard.VCard Card = Existing?.GetCard() ?? Item.Card;
					bool Changed = Existing is null;
					string Uid = Item.Card.Uid ?? string.Empty;
					if (Existing is not null)
					{
						ContactFields Fields = Merge(Card, Item.Card, Contact.AutomaticName);
						if ((Fields & ContactFields.Name) != 0)
							Contact.AutomaticName = false;

						Changed = Fields != ContactFields.None;
					}

					if (Backup is not null)
					{
						Changed |= !Contact.IsBlocked && Backup.Blocked.Contains(Uid) ||
							!Contact.StoppedSharing && Backup.Stopped.Contains(Uid);
						Contact.IsBlocked |= Backup.Blocked.Contains(Uid);
						Contact.StoppedSharing |= Backup.Stopped.Contains(Uid);
						if (Existing is null)
							Contact.AutomaticName = Backup.Automatic.Contains(Uid);
					}

					if (!Changed)
						continue;

					await SaveCardAsync(Contact, Card);
					if (Existing is null)
						Contacts.Add(Contact);

					Count++;
				}

				return Count;
			}
			finally
			{
				syncLock.Release();
				if (Count > 0)
					RaiseChanged();
			}
		}

		private static Contact? Match(VCard.VCard Card, IReadOnlyList<Contact> Contacts)
		{
			string? Uid = Card.Uid;
			if (!string.IsNullOrEmpty(Uid) && Contacts.FirstOrDefault(C => C.Uid == Uid) is Contact ByUid)
				return ByUid;

			string? Address = ChatAddressOf(Card);
			if (Address is not null)
				return Contacts.FirstOrDefault(C => string.Equals(C.ChatAddress.Value, Address, StringComparison.OrdinalIgnoreCase));

			string? Id = Card.GetValue(LegalIdProperty);
			if (!string.IsNullOrWhiteSpace(Id))
				return Contacts.FirstOrDefault(C => string.Equals(C.LegalId.Value, Id, StringComparison.OrdinalIgnoreCase));

			if (!string.IsNullOrEmpty(Uid))
				return null;

			string Name = NameOf(Card);
			return Contacts.FirstOrDefault(C => !C.CanChat && string.Equals(C.DisplayName, Name, StringComparison.OrdinalIgnoreCase) &&
				SameDetails(Card, C.GetCard()));
		}

		#endregion
	}
}
