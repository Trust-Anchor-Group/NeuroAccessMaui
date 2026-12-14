using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EDaler;
using EDaler.Uris;
using NeuroAccessMaui.Models;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.Profiles;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.QR;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Pages.Contacts.ContactCard;
using NeuroAccessMaui.UI.Pages.Contacts.ContactsBackup;
using NeuroAccessMaui.UI.Pages.Contacts.EditContact;
using NeuroAccessMaui.UI.Pages.Contacts.Export;
using NeuroAccessMaui.UI.Pages.Contacts.Import;
using NeuroAccessMaui.UI.Pages.Contacts.MyCard;
using NeuroAccessMaui.UI.Pages.Identity;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using NeuroAccessMaui.UI.Pages.Wallet;
using NeuroAccessMaui.UI.Pages.Wallet.Payment;
using NeuroAccessMaui.UI.Popups.Contacts;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Events;
using Waher.Persistence;
using Contact = NeuroAccessMaui.Services.Contacts.Contact;

namespace NeuroAccessMaui.UI.Pages.Contacts.MyContacts
{
	/// <summary>
	/// The contacts with names starting with the same letter.
	/// </summary>
	public class GroupedContacts : ObservableCollection<ContactInfoModel>
	{
		/// <summary>
		/// The contacts with names starting with the same letter.
		/// </summary>
		/// <param name="Group">The letter.</param>
		/// <param name="Contacts">The contacts.</param>
		public GroupedContacts(char Group, IEnumerable<ContactInfoModel> Contacts)
			: base(Contacts)
		{
			this.Group = Group;
		}

		/// <summary>
		/// The letter.
		/// </summary>
		public char Group { get; }

		/// <summary>
		/// Where the letter sits in the one card that holds all contacts: at the top for the first letter, inside it for
		/// the rest.
		/// </summary>
		public ListCardPosition HeaderPosition { get; set; } = ListCardPosition.First;
	}

	/// <summary>
	/// The view model of the contacts list: the user's own row, requests waiting for an answer, and the contacts from A to
	/// Z. The same list is used to pick a contact, for example to pay or share with.
	/// </summary>
	public partial class ContactListViewModel : BaseViewModel
	{
		private readonly Dictionary<CaseInsensitiveString, List<ContactInfoModel>> byBareJid = [];
		private readonly TaskCompletionSource<ContactInfoModel?>? selection;
		private readonly ContactListNavigationArgs? navigationArguments;
		private readonly List<ContactInfoModel> all = [];
		private readonly bool onlyDigitalIds;
		private CancellationTokenSource? searchDelay;
		private bool reloadPending;
		private bool checkingRestore;

		/// <summary>
		/// Creates the view model of the contacts list.
		/// </summary>
		/// <param name="Args">Navigation arguments.</param>
		public ContactListViewModel(ContactListNavigationArgs? Args)
		{
			this.navigationArguments = Args;

			if (Args is not null && Args.Action.HasValue && Args.Action.Value != SelectContactAction.View)
			{
				this.Description = Args.Description;
				this.onlyDigitalIds = Args.OnlyDigitalIds;
				this.Subtitle = ContactPickerRules.SubtextOf(Args.Subtitle,
					Args.OnlyDigitalIds ? ServiceRef.Localizer[nameof(AppResources.ContactPickOnlyDigitalIds)].Value : null);
				this.Action = Args.Action;
				this.selection = Args.Selection;
				this.CanScanQrCode = Args.CanScanQrCode;
				this.AllowAnonymous = Args.AllowAnonymous;
				this.AnonymousText = string.IsNullOrEmpty(Args.AnonymousText) ?
					ServiceRef.Localizer[nameof(AppResources.Anonymous)] : Args.AnonymousText;
			}
			else
			{
				this.Description = ServiceRef.Localizer[nameof(AppResources.Contacts)];
				this.Action = SelectContactAction.View;
				this.selection = Args?.Selection;
			}

			this.IsViewMode = this.Action == SelectContactAction.View;
		}

		#region Properties

		/// <summary>
		/// If the header has a Back button. The Contacts tab shows the list as part of the main page, and turns it off.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HeaderBackCommand))]
		private bool showsBackButton = true;

		/// <summary>
		/// What the header's Back button does: going back when the list is a page of its own, or nothing, which hides the
		/// button, when the Contacts tab shows the list.
		/// </summary>
		public IAsyncRelayCommand? HeaderBackCommand => this.ShowsBackButton ? this.GoBackCommand : null;

		/// <summary>
		/// If the list is shown as the user's contacts, rather than to pick a contact.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsPicking))]
		[NotifyPropertyChangedFor(nameof(ShowsMe))]
		[NotifyPropertyChangedFor(nameof(ShowsRequests))]
		private bool isViewMode;

		/// <summary>
		/// If a contact is picked, for example to pay or share with. The header then has a short, smaller title.
		/// </summary>
		public bool IsPicking => !this.IsViewMode;

		/// <summary>
		/// If the contacts are being loaded.
		/// </summary>
		[ObservableProperty]
		private bool isLoading = true;

		/// <summary>
		/// The title: Contacts, or the short title of a pick, such as "Send credits to".
		/// </summary>
		[ObservableProperty]
		private string? description;

		/// <summary>
		/// The line under the title when a contact is picked: what the pick is for, and which contacts are listed. Null when
		/// there is nothing to say.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasSubtitle))]
		private string? subtitle;

		/// <summary>
		/// If the line under the title shows.
		/// </summary>
		public bool HasSubtitle => !string.IsNullOrEmpty(this.Subtitle);

		/// <summary>
		/// If a contact can be picked by scanning their code.
		/// </summary>
		[ObservableProperty]
		private bool canScanQrCode;

		/// <summary>
		/// If the user can choose no one in particular.
		/// </summary>
		[ObservableProperty]
		private bool allowAnonymous;

		/// <summary>
		/// What choosing no one in particular says.
		/// </summary>
		[ObservableProperty]
		private string? anonymousText;

		/// <summary>
		/// What happens when a contact is picked.
		/// </summary>
		[ObservableProperty]
		private SelectContactAction? action;

		/// <summary>
		/// The contact that was picked, if any.
		/// </summary>
		[ObservableProperty]
		private ContactInfoModel? selectedContact;

		/// <summary>
		/// What the list says when it shows no one, if anything.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsEmptyCard))]
		[NotifyPropertyChangedFor(nameof(ShowsAddFirst))]
		[NotifyPropertyChangedFor(nameof(EmptyKey))]
		private ContactListEmptyKind emptyKind;

		/// <summary>
		/// The line in the card that says the list shows no one, such as "No contacts match "ann"".
		/// </summary>
		[ObservableProperty]
		private string? emptyTitle;

		/// <summary>
		/// The quiet line under it, "Scan their code instead.", or null when there is none.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasEmptyBody))]
		private string? emptyBody;

		/// <summary>
		/// If the card that says the list shows no one shows: for a search or filter that finds no one, and when there is no
		/// one to pick.
		/// </summary>
		public bool ShowsEmptyCard => ContactPickerRules.ShowsCard(this.EmptyKind);

		/// <summary>
		/// If the user's own contacts are empty, so the page offers to add the first one.
		/// </summary>
		public bool ShowsAddFirst => this.EmptyKind == ContactListEmptyKind.AddFirst;

		/// <summary>
		/// If the card has a quiet line under its text.
		/// </summary>
		public bool HasEmptyBody => !string.IsNullOrEmpty(this.EmptyBody);

		/// <summary>
		/// The automation key that tells the card's states apart, or null while it doesn't show.
		/// </summary>
		public string? EmptyKey => ContactPickerRules.KeyOf(this.EmptyKind);

		/// <summary>
		/// The text searched for.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsMe))]
		[NotifyPropertyChangedFor(nameof(ShowsRequests))]
		private string? searchText;

		/// <summary>
		/// The selected filter chip's key.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsMe))]
		[NotifyPropertyChangedFor(nameof(ShowsRequests))]
		[NotifyPropertyChangedFor(nameof(ShowsContacts))]
		private string filter = ContactFilterChip.AllKey;

		/// <summary>
		/// The user's own row shows: in the contacts, unfiltered, and not searching.
		/// </summary>
		public bool ShowsMe => this.IsViewMode && string.IsNullOrWhiteSpace(this.SearchText) && this.Filter == ContactFilterChip.AllKey &&
			!string.IsNullOrEmpty(ServiceRef.XmppService.BareJid);

		/// <summary>
		/// The user's own photo, on the Me row, if they have chosen one.
		/// </summary>
		[ObservableProperty]
		private ImageSource? myPhoto;

		/// <summary>
		/// If the requests show: in the contacts, when there are any, and the filter shows them.
		/// </summary>
		public bool ShowsRequests => this.IsViewMode && this.Requests.Count > 0 && string.IsNullOrWhiteSpace(this.SearchText) &&
			(this.Filter == ContactFilterChip.AllKey || this.Filter == ContactFilterChip.RequestsKey);

		/// <summary>
		/// If the contacts from A to Z show. Not when only requests are shown.
		/// </summary>
		public bool ShowsContacts => this.Filter != ContactFilterChip.RequestsKey;

		/// <summary>
		/// The number of requests waiting, as shown on their heading.
		/// </summary>
		public string RequestCount => this.Requests.Count.ToString(CultureInfo.CurrentCulture);

		/// <summary>
		/// Requests waiting for an answer.
		/// </summary>
		public ObservableCollection<ContactRequestItem> Requests { get; } = [];

		/// <summary>
		/// The chips that filter the list.
		/// </summary>
		public ObservableCollection<ContactFilterChip> Chips { get; } = [];

		/// <summary>
		/// The contacts shown, grouped by first letter.
		/// </summary>
		public ObservableCollection<GroupedContacts> FilteredContacts { get; } = [];

		#endregion

		#region Life cycle

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			ServiceRef.XmppService.OnPresence += this.Xmpp_OnPresence;
			ServiceRef.NotificationService.OnNewNotification += this.NotificationService_OnNewNotification;
			ServiceRef.NotificationService.OnNotificationsDeleted += this.NotificationService_OnNotificationsDeleted;
			ContactStore.Changed += this.ContactStore_Changed;
			ContactRequests.Changed += this.ContactRequests_Changed;
			PhotoCache.Changed += this.PhotoCache_Changed;

			ServiceRef.XmppService.ConnectionStateChanged += this.ConnectionChangedAsync;
			await this.LoadAsync();
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			if (this.selection is not null && this.selection.Task.IsCompleted)
			{
				await this.GoBack();
				return;
			}

			this.SelectedContact = null;
			_ = this.OfferRestoreAsync();

			if (this.reloadPending)
			{
				this.reloadPending = false;
				await this.LoadAsync();
			}
		}

		/// <inheritdoc/>
		public override Task OnDisposeAsync()
		{
			ServiceRef.XmppService.OnPresence -= this.Xmpp_OnPresence;
			ServiceRef.NotificationService.OnNewNotification -= this.NotificationService_OnNewNotification;
			ServiceRef.NotificationService.OnNotificationsDeleted -= this.NotificationService_OnNotificationsDeleted;
			ContactStore.Changed -= this.ContactStore_Changed;
			ServiceRef.XmppService.ConnectionStateChanged -= this.ConnectionChangedAsync;
			ContactRequests.Changed -= this.ContactRequests_Changed;
			PhotoCache.Changed -= this.PhotoCache_Changed;

			this.searchDelay?.Cancel();
			this.selection?.TrySetResult(this.SelectedContact);

			return base.OnDisposeAsync();
		}

		#endregion

		#region Loading and filtering

		private async Task LoadAsync()
		{
			try
			{
				List<ContactInfoModel> Rows = [];
				IReadOnlyList<Contact> Cards = await ContactStore.GetAllAsync();

				if (this.navigationArguments?.Contacts is IEnumerable<ContactInfo> Given)
				{
					// The people a caller passes in are shown with their contact cards, when they have one, as in the contacts.
					Dictionary<CaseInsensitiveString, Contact> ByAddress = [];
					Dictionary<CaseInsensitiveString, Contact> ByLegalId = [];

					foreach (Contact Card in Cards)
					{
						if (!string.IsNullOrEmpty(Card.ChatAddress?.Value))
							ByAddress.TryAdd(Card.ChatAddress, Card);

						if (!string.IsNullOrEmpty(Card.LegalId?.Value))
							ByLegalId.TryAdd(Card.LegalId, Card);
					}

					foreach (ContactInfo Info in Given)
					{
						if (Info.IsThing.HasValue && Info.IsThing.Value)
							continue;

						Rows.Add(new ContactInfoModel(Info, CardOf(Info, ByAddress, ByLegalId), EventsOf(Info.BareJid)));
					}
				}
				else
				{
					foreach (Contact Card in Cards)
					{
						if (!this.IsViewMode && (Card.IsBlocked || !Card.CanChat))
							continue;

						Rows.Add(new ContactInfoModel(Card, EventsOf(Card.ChatAddress)));
					}
				}

				if (this.onlyDigitalIds)
					Rows.RemoveAll(Row => string.IsNullOrEmpty(Row.LegalId?.Value));

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.all.Clear();
					this.all.AddRange(Rows);

					this.byBareJid.Clear();
					foreach (ContactInfoModel Row in Rows)
					{
						if (string.IsNullOrEmpty(Row.BareJid))
							continue;

						if (!this.byBareJid.TryGetValue(Row.BareJid, out List<ContactInfoModel>? List))
						{
							List = [];
							this.byBareJid[Row.BareJid] = List;
						}

						List.Add(Row);
					}

					this.LoadRequests();
					this.BuildChips();
					this.ApplyFilter();
					this.IsLoading = false;
				});

				_ = this.LoadPhotosAsync(Rows);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await MainThread.InvokeOnMainThreadAsync(() => this.IsLoading = false);
			}
		}

		/// <summary>
		/// Places the letters and contacts in one card: the first letter at its top, the last contact at its bottom, and
		/// dividers only between contacts under the same letter.
		/// </summary>
		/// <param name="Letters">The letters, in the order they are shown.</param>
		private static void PlaceInOneCard(List<GroupedContacts> Letters)
		{
			for (int i = 0; i < Letters.Count; i++)
			{
				GroupedContacts Letter = Letters[i];
				Letter.HeaderPosition = i == 0 ? ListCardPosition.First : ListCardPosition.Middle;

				for (int j = 0; j < Letter.Count; j++)
				{
					bool IsLast = i == Letters.Count - 1 && j == Letter.Count - 1;
					Letter[j].CardPosition = IsLast ? ListCardPosition.Last : ListCardPosition.Middle;
					Letter[j].ShowsDivider = j > 0;
				}
			}
		}

		/// <summary>
		/// Finds the contact card of a person a caller passes in: by chat address, or else by legal ID.
		/// </summary>
		/// <param name="Info">The person.</param>
		/// <param name="ByAddress">The contact cards by chat address.</param>
		/// <param name="ByLegalId">The contact cards by legal ID.</param>
		/// <returns>The card, or null if the person has none.</returns>
		private static Contact? CardOf(ContactInfo Info, Dictionary<CaseInsensitiveString, Contact> ByAddress,
			Dictionary<CaseInsensitiveString, Contact> ByLegalId)
		{
			if (!string.IsNullOrEmpty(Info.BareJid?.Value) && ByAddress.TryGetValue(Info.BareJid, out Contact? ByChat))
				return ByChat;

			if (!string.IsNullOrEmpty(Info.LegalId?.Value) && ByLegalId.TryGetValue(Info.LegalId, out Contact? ById))
				return ById;

			return null;
		}

		private static NotificationEvent[] EventsOf(CaseInsensitiveString? ChatAddress)
		{
			if (string.IsNullOrEmpty(ChatAddress) ||
				!ServiceRef.NotificationService.TryGetNotificationEvents(NotificationEventType.Contacts, ChatAddress, out NotificationEvent[]? Events))
			{
				return [];
			}

			return Events;
		}

		private void LoadRequests()
		{
			this.Requests.Clear();

			if (this.IsViewMode)
			{
				foreach (ContactRequest Request in ContactRequests.Pending)
					this.Requests.Add(new ContactRequestItem(Request));
			}

			this.OnPropertyChanged(nameof(this.ShowsRequests));
			this.OnPropertyChanged(nameof(this.RequestCount));
		}

		private void BuildChips()
		{
			this.Chips.Clear();

			if (!this.IsViewMode)
				return;

			int Count = this.all.Count(Row => !Row.IsBlocked);
			this.Chips.Add(new ContactFilterChip(ContactFilterChip.AllKey,
				ServiceRef.Localizer[nameof(AppResources.ContactFilterAll), Count]));

			if (this.Requests.Count > 0)
			{
				this.Chips.Add(new ContactFilterChip(ContactFilterChip.RequestsKey,
					ServiceRef.Localizer[nameof(AppResources.ContactFilterRequests), this.Requests.Count]));
			}

			if (this.all.Any(Row => Row.IsVerified))
				this.Chips.Add(new ContactFilterChip(ContactFilterChip.VerifiedKey, ServiceRef.Localizer[nameof(AppResources.ContactFilterVerified)]));

			SortedSet<string> Labels = new(StringComparer.CurrentCultureIgnoreCase);
			foreach (ContactInfoModel Row in this.all)
			{
				foreach (string Label in Row.Card?.Labels ?? [])
				{
					if (!string.IsNullOrWhiteSpace(Label))
						Labels.Add(Label.Trim());
				}
			}

			foreach (string Label in Labels)
				this.Chips.Add(new ContactFilterChip(ContactFilterChip.LabelPrefix + Label, Label));

			if (this.all.Any(Row => Row.IsBlocked))
				this.Chips.Add(new ContactFilterChip(ContactFilterChip.BlockedKey, ServiceRef.Localizer[nameof(AppResources.ContactFilterBlocked)]));

			if (!this.Chips.Any(Chip => Chip.Key == this.Filter))
				this.Filter = ContactFilterChip.AllKey;

			foreach (ContactFilterChip Chip in this.Chips)
				Chip.IsSelected = Chip.Key == this.Filter;
		}

		private void ApplyFilter()
		{
			string Search = (this.SearchText ?? string.Empty).Trim();
			string Key = this.Filter;
			Dictionary<char, List<ContactInfoModel>> Groups = [];

			foreach (ContactInfoModel Row in this.all)
			{
				bool Include = Key switch
				{
					ContactFilterChip.BlockedKey => Row.IsBlocked,
					ContactFilterChip.VerifiedKey => !Row.IsBlocked && Row.IsVerified,
					ContactFilterChip.RequestsKey => false,
					_ when Key.StartsWith(ContactFilterChip.LabelPrefix, StringComparison.Ordinal) =>
						!Row.IsBlocked && (Row.Card?.Labels?.Contains(Key[ContactFilterChip.LabelPrefix.Length..], StringComparer.CurrentCultureIgnoreCase) ?? false),
					_ => !Row.IsBlocked || !this.IsViewMode
				};

				if (!Include)
					continue;

				if (Search.Length > 0)
				{
					string Haystack = string.IsNullOrEmpty(Row.SearchText) ? Row.FriendlyName ?? string.Empty : Row.SearchText;
					if (Haystack.IndexOf(Search, StringComparison.CurrentCultureIgnoreCase) < 0)
						continue;
				}

				string Name = Row.FriendlyName ?? string.Empty;
				char Group = Name.Length > 0 ? char.ToUpper(Name[0], CultureInfo.CurrentCulture) : '#';
				if (!char.IsLetter(Group))
					Group = '#';

				if (!Groups.TryGetValue(Group, out List<ContactInfoModel>? List))
				{
					List = [];
					Groups[Group] = List;
				}

				List.Add(Row);
			}

			this.FilteredContacts.Clear();

			List<GroupedContacts> Letters = [];

			foreach (char Group in Groups.Keys.OrderBy(Letter => Letter == '#' ? char.MaxValue : Letter))
			{
				IEnumerable<ContactInfoModel> Sorted = Groups[Group].OrderBy(Row => Row.FriendlyName, StringComparer.CurrentCultureIgnoreCase);
				Letters.Add(new GroupedContacts(Group, Sorted));
			}

			PlaceInOneCard(Letters);

			foreach (GroupedContacts Letter in Letters)
				this.FilteredContacts.Add(Letter);

			this.ShowEmpty(Search, Key);
		}

		/// <summary>
		/// Says what the list says when it shows no one: that a search or filter finds no one, that no contact has a digital
		/// ID, or that there are no contacts yet.
		/// </summary>
		/// <param name="Search">The text searched for, trimmed.</param>
		/// <param name="Key">The filter's key.</param>
		private void ShowEmpty(string Search, string Key)
		{
			bool IsFiltered = Key != ContactFilterChip.AllKey;
			ContactListEmptyKind Kind = ContactPickerRules.EmptyKindOf(this.FilteredContacts.Count, Key == ContactFilterChip.RequestsKey,
				Search.Length > 0, IsFiltered, this.IsPicking, this.onlyDigitalIds);

			// A search names what was searched for, and a filter, such as a label, names itself.
			string Term = Search.Length > 0 ? Search : this.Chips.FirstOrDefault(Chip => Chip.Key == Key)?.Text ?? string.Empty;

			this.EmptyTitle = Kind switch
			{
				ContactListEmptyKind.NoMatch => ServiceRef.Localizer[nameof(AppResources.ContactsNoMatch), Term].Value,
				ContactListEmptyKind.NoDigitalIds => ServiceRef.Localizer[nameof(AppResources.ContactPickNoDigitalIds)].Value,
				ContactListEmptyKind.NoContacts => ServiceRef.Localizer[nameof(AppResources.ContactsNoneYet)].Value,
				_ => null
			};
			this.EmptyBody = ContactPickerRules.ShowsScanInstead(Kind, this.CanScanQrCode) ?
				ServiceRef.Localizer[nameof(AppResources.ContactPickScanInstead)].Value : null;
			this.EmptyKind = Kind;
		}

		partial void OnSearchTextChanged(string? value)
		{
			this.searchDelay?.Cancel();
			CancellationTokenSource Delay = new();
			this.searchDelay = Delay;

			_ = Task.Delay(250, Delay.Token).ContinueWith(T =>
			{
				if (!T.IsCanceled)
					MainThread.BeginInvokeOnMainThread(this.ApplyFilter);
			}, TaskScheduler.Default);
		}

		/// <summary>
		/// Filters the list by a chip.
		/// </summary>
		/// <param name="Chip">The chip.</param>
		[RelayCommand]
		private void SelectChip(ContactFilterChip? Chip)
		{
			if (Chip is null)
				return;

			this.Filter = Chip.Key;

			foreach (ContactFilterChip Other in this.Chips)
				Other.IsSelected = Other.Key == Chip.Key;

			this.ApplyFilter();
		}

		#endregion

		#region The user's own row

		/// <summary>
		/// Shows the user's own ID, with the code others scan to add them.
		/// </summary>
		private async Task ViewMyIdAsync()
		{
			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			if (Identity is not null)
				await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage), new ViewIdentityNavigationArgs(Identity));
		}

		#endregion

		#region Adding and the menu

		/// <summary>
		/// Shows the ways to add a contact, and goes on with the one the user picks.
		/// </summary>
		[RelayCommand]
		private async Task AddContactAsync()
		{
			AddContactChoice? Choice = await AddContactPopup.ShowAsync();

			switch (Choice)
			{
				case AddContactChoice.ScanCode:
					await this.ScanToAddAsync();
					break;

				case AddContactChoice.ShowMyCode:
					await this.ViewMyIdAsync();
					break;

				case AddContactChoice.ImportFile:
					await ServiceRef.NavigationService.GoToAsync(nameof(ImportContactsPage), new ImportContactsNavigationArgs(), BackMethod.Pop);
					break;

				case AddContactChoice.TypeIn:
					await ServiceRef.NavigationService.GoToAsync(nameof(EditContactPage), new EditContactNavigationArgs(), BackMethod.Pop);
					break;
			}
		}

		/// <summary>
		/// Shows the list's menu: import, export and blocked people.
		/// </summary>
		[RelayCommand]
		private async Task ShowMenuAsync()
		{
			ContactsMenuChoice? Choice = await ContactsMenuPopup.ShowAsync();

			switch (Choice)
			{
				case ContactsMenuChoice.Import:
					await ServiceRef.NavigationService.GoToAsync(nameof(ImportContactsPage), new ImportContactsNavigationArgs(), BackMethod.Pop);
					break;

				case ContactsMenuChoice.Export:
					await ServiceRef.NavigationService.GoToAsync(nameof(ExportContactsPage), new ExportContactsNavigationArgs(), BackMethod.Pop);
					break;

				case ContactsMenuChoice.Blocked:
					ContactFilterChip? Blocked = this.Chips.FirstOrDefault(Chip => Chip.Key == ContactFilterChip.BlockedKey);
					if (Blocked is not null)
						this.SelectChip(Blocked);
					else
						await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ContactNoneBlocked)]);
					break;

				case ContactsMenuChoice.Backup:
					await ServiceRef.NavigationService.GoToAsync(nameof(BackupPage), BackMethod.Pop);
					break;
			}
		}

		/// <summary>
		/// Opens the user's own card, where they choose the name and photo others see.
		/// </summary>
		[RelayCommand]
		private Task OpenMyCardAsync()
		{
			return ServiceRef.NavigationService.GoToAsync(nameof(MyCardPage), BackMethod.Pop);
		}

		/// <summary>
		/// Offers an unreviewed backup even when the roster has already supplied local contacts.
		/// </summary>
		private async Task OfferRestoreAsync()
		{
			if (!this.IsViewMode || !this.IsAppearing || this.checkingRestore)
				return;

			this.checkingRestore = true;
			string Account = ContactStore.Owner;
			bool Restoring = false;
			try
			{
				string? Revision = await ContactBackup.RestoreOfferAsync();
				if (Revision is null || !this.IsAppearing || Account != ContactStore.Owner)
					return;

				if (!await ServiceRef.AlertService.AskAsync(ServiceRef.Localizer[nameof(AppResources.AlertContactRestoreTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertContactRestoreOfferBody)],
					ServiceRef.Localizer[nameof(AppResources.AlertContactRestoreAction)],
					ServiceRef.Localizer[nameof(AppResources.AlertNotNowAction)]))
				{
					await ContactBackup.MarkRestoreOfferedAsync(Account, Revision);
					return;
				}

				ContactStore.CheckOwner(Account);
				Restoring = true;
				int Count = await ContactBackup.RestoreAsync();
				await ServiceRef.ToastService.ShowTextAsync(Count == 1 ?
					ServiceRef.Localizer[nameof(AppResources.ContactBackupRestoredOne)] :
					ServiceRef.Localizer[nameof(AppResources.ContactBackupRestoredMany), Count]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				if (Restoring)
					await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertContactRestoreFailedTitle)]);
			}
			finally
			{
				this.checkingRestore = false;
			}
		}

		private Task ConnectionChangedAsync(object? Sender, XmppState State)
		{
			if (State == XmppState.Connected)
				MainThread.BeginInvokeOnMainThread(() => _ = this.OfferRestoreAsync());

			return Task.CompletedTask;
		}

		/// <summary>
		/// Shows the photos of the contacts in the list, and the user's own.
		/// </summary>
		private async Task LoadPhotosAsync(IReadOnlyList<ContactInfoModel> Rows)
		{
			try
			{
				ImageSource? Own = await PhotoCache.GetAsync(ServiceRef.XmppService.BareJid);
				await MainThread.InvokeOnMainThreadAsync(() => this.MyPhoto = Own);

				foreach (ContactInfoModel Row in Rows)
				{
					if (string.IsNullOrEmpty(Row.BareJid))
						continue;

					ImageSource? Photo = await PhotoCache.GetAsync(Row.BareJid);
					if (Photo is not null)
						MainThread.BeginInvokeOnMainThread(() => Row.SetPhoto(Photo));
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		private void PhotoCache_Changed(object? Sender, string Address)
		{
			MainThread.BeginInvokeOnMainThread(() =>
			{
				List<ContactInfoModel> Rows = [.. this.all.Where(Row => string.Equals(Row.BareJid, Address, StringComparison.OrdinalIgnoreCase))];
				_ = this.LoadPhotosAsync(Rows);
			});
		}

		/// <summary>
		/// Scans someone's code and adds them: their card is saved from their ID, and they get a request. Nothing is saved or
		/// sent unless the ID read for the code is the one the code names, is found authentic now, and is valid now. When the
		/// check can't run, the user is told why and can try again. An ID that isn't open to the user is asked for in one
		/// request that also asks to add them, so they are added once they share it.
		/// </summary>
		private async Task ScanToAddAsync()
		{
			IdentityReference? Scan = await QrCode.GetQrService().ScanIdentityAsync(nameof(AppResources.ScanQRCode));
			if (Scan is null)
				return;

			try
			{
				if (Scan.Identity is null)
				{
					// Their ID is not open to everyone, so they are asked for it, and to become contacts, in one request.
					await ServiceRef.ContractOrchestratorService.PetitionLegalIdentity(Scan.Identifier,
						ServiceRef.Localizer[nameof(AppResources.ScannedQrCode)], true);
					return;
				}

				// The request carries the user's whole ID, so it goes only to the address of an ID checked now and valid now. The
				// ID read for the code may be a copy kept with the contacts, so it is checked as any ID from someone else.
				LegalIdentity? Checked = await CheckScannedAsync(Scan.Identifier, Scan.Identity);
				if (Checked is null)
					return;

				string? ChatAddress = Checked[Constants.XmppProperties.Jid];

				if (!ReceivedIdCheck.IsCurrent(Checked))
				{
					await ServiceRef.AlertService.ShowErrorAsync(ServiceRef.Localizer[nameof(AppResources.AlertContactScanNotCurrentTitle)],
						ServiceRef.Localizer[nameof(AppResources.AlertContactScanNotCurrentBody)]);
					return;
				}

				if (string.IsNullOrEmpty(ChatAddress))
				{
					await ServiceRef.AlertService.ShowErrorAsync(ServiceRef.Localizer[nameof(AppResources.AlertContactNoChatAddressTitle)],
						ServiceRef.Localizer[nameof(AppResources.AlertContactNoChatAddressBody)]);
					return;
				}

				Contact Card = await ContactStore.AddOrUpdateAsync(ChatAddress, Checked, null);

				// The request carries the user's whole ID, so the user first sees what they get and confirms who they are. If the
				// user stops, the contact is kept without a request.
				if (await OwnIdActions.SendContactRequestAsync(Card.ChatAddress, ContactInfo.GetFriendlyName(Checked)))
					await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ContactRequestSent), Card.DisplayName]);

				await this.OpenCardAsync(Card);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertContactAddFailedTitle)]);
			}
		}

		/// <summary>
		/// Checks the ID read for a scanned code, and says why when it can't be used. While the check can't run, for example
		/// offline, the user can try again. A copy that doesn't check out, such as an old one kept with the contacts, is
		/// replaced by the provider's own copy when the provider gives one.
		/// </summary>
		/// <param name="Identifier">The ID number the code names.</param>
		/// <param name="Scanned">The ID read for the code.</param>
		/// <returns>The copy found authentic now, or null.</returns>
		private static async Task<LegalIdentity?> CheckScannedAsync(string Identifier, LegalIdentity Scanned)
		{
			IdCheck Check = string.Equals(Scanned.Id, Identifier, StringComparison.OrdinalIgnoreCase)
				? (await ReceivedIdCheck.CheckAsync(Scanned)).Check
				: IdCheck.NotAuthentic;

			while (IdCheckRules.CanTryAgain(Check))
			{
				if (!await ServiceRef.AlertService.ShowErrorAsync(ServiceRef.Localizer[nameof(AppResources.AlertContactScanCheckFailedTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertContactScanCheckFailedBody)],
					ServiceRef.Localizer[nameof(AppResources.TryAgain)]))
				{
					return null;
				}

				Check = (await ReceivedIdCheck.CheckAsync(Scanned)).Check;
			}

			if (Check == IdCheck.Checked)
				return Scanned;

			LegalIdentity? ProviderCopy = await ReceivedIdCheck.FromProviderAsync(Identifier);
			if (ProviderCopy is not null)
				return ProviderCopy;

			await ServiceRef.AlertService.ShowErrorAsync(ServiceRef.Localizer[nameof(AppResources.AlertContactScanNotCheckedTitle)],
				ServiceRef.Localizer[nameof(AppResources.AlertContactScanNotCheckedBody)]);

			return null;
		}

		#endregion

		#region Opening and picking

		/// <summary>
		/// Shows a request, where the user can accept it or not.
		/// </summary>
		/// <param name="Item">The request.</param>
		[RelayCommand]
		private Task ReviewRequestAsync(ContactRequestItem? Item)
		{
			return Item is null ? Task.CompletedTask : ContactRequestPopup.ShowAsync(Item.Request);
		}

		/// <summary>
		/// Opens a contact's card, or picks the contact.
		/// </summary>
		/// <param name="Contact">The contact.</param>
		[RelayCommand]
		private void SelectContact(ContactInfoModel? Contact)
		{
			if (Contact is not null)
				this.SelectedContact = Contact;
		}

		private Task OpenCardAsync(Contact Card)
		{
			return ServiceRef.NavigationService.GoToAsync(nameof(ContactCardPage), new ContactCardNavigationArgs(Card), BackMethod.Pop);
		}

		/// <inheritdoc/>
		protected override void OnPropertyChanged(PropertyChangedEventArgs e)
		{
			base.OnPropertyChanged(e);

			if (e.PropertyName == nameof(this.SelectedContact) && this.SelectedContact is ContactInfoModel Contact)
				MainThread.BeginInvokeOnMainThread(async () => await this.ContactSelectedAsync(Contact));
		}

		private async Task ContactSelectedAsync(ContactInfoModel Contact)
		{
			this.IsOverlayVisible = true;

			try
			{
				switch (this.Action)
				{
					case SelectContactAction.MakePayment:
						await this.PayAsync(Contact);
						break;

					case SelectContactAction.Select:
						await this.GoBack();
						this.selection?.TrySetResult(Contact);
						break;

					case SelectContactAction.View:
					default:
						if (Contact.Card is not null)
							await this.OpenCardAsync(Contact.Card);
						else if (Contact.LegalIdentity is not null)
							await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage), new ViewIdentityNavigationArgs(Contact.LegalIdentity));
						else if (!string.IsNullOrEmpty(Contact.LegalId))
							await ServiceRef.ContractOrchestratorService.OpenLegalIdentity(Contact.LegalId, ServiceRef.Localizer[nameof(AppResources.ScannedQrCode)]);
						break;
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);

				string Title = this.Action switch
				{
					SelectContactAction.MakePayment => ServiceRef.Localizer[nameof(AppResources.AlertContactPayFailedTitle)],
					SelectContactAction.Select => ServiceRef.Localizer[nameof(AppResources.AlertContactPickFailedTitle)],
					_ => ServiceRef.Localizer[nameof(AppResources.AlertContactOpenFailedTitle)]
				};

				await ServiceRef.AlertService.ShowExceptionAsync(Ex, Title);
			}
			finally
			{
				this.IsOverlayVisible = false;
			}
		}

		private async Task PayAsync(ContactInfoModel Contact)
		{
			StringBuilder Sb = new();

			Sb.Append("edaler:");

			if (ServiceRef.TagProfile.LegalIdentity is null)
			{
				Sb.Append("f=");
				Sb.Append(ServiceRef.XmppService.BareJid);
			}
			else
			{
				Sb.Append("fi=");
				Sb.Append(ServiceRef.TagProfile.LegalIdentity.Id);
			}

			if (!string.IsNullOrEmpty(Contact.LegalId))
			{
				Sb.Append(";ti=");
				Sb.Append(Contact.LegalId);
			}
			else if (!string.IsNullOrEmpty(Contact.BareJid))
			{
				Sb.Append(";t=");
				Sb.Append(Contact.BareJid);
			}

			Balance Balance = await ServiceRef.XmppService.GetEDalerBalance();

			Sb.Append(";cu=");
			Sb.Append(Balance.Currency);

			if (!EDalerUri.TryParse(Sb.ToString(), out EDalerUri Parsed))
				return;

			await ServiceRef.NavigationService.GoToAsync(nameof(PaymentPage), new EDalerUriNavigationArgs(Parsed), BackMethod.Pop2);
		}

		/// <summary>
		/// Picks a contact by scanning their code.
		/// </summary>
		[RelayCommand]
		private async Task ScanQrCodeAsync()
		{
			IdentityReference? Scan = await QrCode.GetQrService().ScanIdentityAsync(nameof(AppResources.ScanQRCode));
			if (Scan is null)
				return;

			// The scanner already resolved the identity when it is accessible, so viewing it does not fetch it again.
			this.SelectedContact = new ContactInfoModel(new ContactInfo()
			{
				LegalId = Scan.Identifier,
				LegalIdentity = Scan.Identity
			});
		}

		/// <summary>
		/// Picks no one in particular.
		/// </summary>
		[RelayCommand]
		private void Anonymous()
		{
			this.SelectedContact = new ContactInfoModel((ContactInfo?)null, []);
		}

		#endregion

		#region Events

		private Task Xmpp_OnPresence(object? Sender, PresenceEventArgs e)
		{
			MainThread.BeginInvokeOnMainThread(() =>
			{
				if (this.byBareJid.TryGetValue(e.FromBareJID, out List<ContactInfoModel>? Rows))
				{
					foreach (ContactInfoModel Row in Rows)
						Row.PresenceUpdated();
				}
			});

			return Task.CompletedTask;
		}

		private void ContactStore_Changed(object? Sender, EventArgs e)
		{
			// The list reloads when it shows again, so a page on top of it, such as a contact card, isn't slowed down.
			this.reloadPending = true;
		}

		private void ContactRequests_Changed(object? Sender, EventArgs e)
		{
			MainThread.BeginInvokeOnMainThread(() =>
			{
				this.LoadRequests();
				this.BuildChips();
				this.ApplyFilter();
			});
		}

		private Task NotificationService_OnNewNotification(object? Sender, NotificationEventArgs e)
		{
			if (e.Event.Type == NotificationEventType.Contacts)
				MainThread.BeginInvokeOnMainThread(() => this.UpdateNotifications(e.Event.Category ?? string.Empty));

			return Task.CompletedTask;
		}

		private Task NotificationService_OnNotificationsDeleted(object? Sender, NotificationEventsArgs e)
		{
			HashSet<CaseInsensitiveString> Categories = [.. e.Events.Select(Event => Event.Category ?? string.Empty)];

			MainThread.BeginInvokeOnMainThread(() =>
			{
				foreach (CaseInsensitiveString Category in Categories)
					this.UpdateNotifications(Category);
			});

			return Task.CompletedTask;
		}

		private void UpdateNotifications(CaseInsensitiveString Category)
		{
			if (this.byBareJid.TryGetValue(Category, out List<ContactInfoModel>? Rows))
			{
				NotificationEvent[] Events = EventsOf(Category);

				foreach (ContactInfoModel Row in Rows)
					Row.NotificationsUpdated(Events);
			}
		}

		#endregion
	}
}
