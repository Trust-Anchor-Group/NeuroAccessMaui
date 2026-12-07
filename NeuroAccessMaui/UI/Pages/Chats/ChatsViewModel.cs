using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Chat;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Groups;
using NeuroAccessMaui.Services.Profiles;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Pages.Contacts.Chat;
using NeuroAccessMaui.UI.Pages.Contacts.MyContacts;
using NeuroAccessMaui.UI.Pages.Groups.NewGroup;
using NeuroAccessMaui.UI.Popups.Chats;
using NeuroAccessMaui.UI.Popups.Contacts;
using Waher.Networking.XMPP.Events;
using Contact = NeuroAccessMaui.Services.Contacts.Contact;

namespace NeuroAccessMaui.UI.Pages.Chats
{
	/// <summary>
	/// The view model of the Chats tab: the user's chats, pinned ones first and then the latest first, with contact requests
	/// at the top.
	/// </summary>
	public partial class ChatsViewModel : BaseViewModel
	{
		/// <summary>
		/// The filter that shows all chats.
		/// </summary>
		public const string AllFilter = "All";

		/// <summary>
		/// The filter that shows only chats with unread messages.
		/// </summary>
		public const string UnreadFilter = "Unread";

		/// <summary>
		/// The filter that shows only groups' chats.
		/// </summary>
		public const string GroupsFilter = "Groups";

		private readonly List<ConversationItem> all = [];
		private int loading;
		private bool loadAgain;
		private bool initialized;
		private CancellationTokenSource? searchDelay;
		private CancellationTokenSource? reloadDelay;

		#region Properties

		/// <summary>
		/// The chats shown, after search and filter.
		/// </summary>
		public ObservableCollection<ConversationItem> Items { get; } = [];

		/// <summary>
		/// Contact requests that wait for an answer.
		/// </summary>
		public ObservableCollection<ContactRequestItem> Requests { get; } = [];

		/// <summary>
		/// Invites to groups that wait for an answer.
		/// </summary>
		public ObservableCollection<GroupInviteItem> Invites { get; } = [];

		/// <summary>
		/// If the group invites show: when there are any, and the whole list is shown.
		/// </summary>
		public bool ShowsInvites => this.Invites.Count > 0 && this.IsAllSelected && string.IsNullOrWhiteSpace(this.SearchText);

		/// <summary>
		/// The text the chats are searched for.
		/// </summary>
		[ObservableProperty]
		private string searchText = string.Empty;

		/// <summary>
		/// Which chats are shown: <see cref="AllFilter"/>, <see cref="UnreadFilter"/> or <see cref="GroupsFilter"/>.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsAllSelected))]
		[NotifyPropertyChangedFor(nameof(IsUnreadSelected))]
		[NotifyPropertyChangedFor(nameof(IsGroupsSelected))]
		[NotifyPropertyChangedFor(nameof(ShowsRequests))]
		[NotifyPropertyChangedFor(nameof(ShowsInvites))]
		[NotifyPropertyChangedFor(nameof(AllChipDescription))]
		[NotifyPropertyChangedFor(nameof(UnreadChipDescription))]
		[NotifyPropertyChangedFor(nameof(GroupsChipDescription))]
		private string filter = AllFilter;

		/// <summary>
		/// If all chats are shown.
		/// </summary>
		public bool IsAllSelected => this.Filter == AllFilter;

		/// <summary>
		/// If only chats with unread messages are shown.
		/// </summary>
		public bool IsUnreadSelected => this.Filter == UnreadFilter;

		/// <summary>
		/// If only groups' chats are shown.
		/// </summary>
		public bool IsGroupsSelected => this.Filter == GroupsFilter;

		/// <summary>
		/// What screen readers say for the chip that shows all chats, with whether it is on.
		/// </summary>
		public string AllChipDescription => DescribeChip(ServiceRef.Localizer[nameof(AppResources.All)], this.IsAllSelected);

		/// <summary>
		/// What screen readers say for the chip that shows only unread chats, with whether it is on.
		/// </summary>
		public string UnreadChipDescription => DescribeChip(this.UnreadChipText, this.IsUnreadSelected);

		/// <summary>
		/// What screen readers say for the chip that shows only groups' chats, with whether it is on.
		/// </summary>
		public string GroupsChipDescription => DescribeChip(ServiceRef.Localizer[nameof(AppResources.ChatsFilterGroups)], this.IsGroupsSelected);

		/// <summary>
		/// If the chats are being loaded the first time.
		/// </summary>
		[ObservableProperty]
		private bool isLoading = true;

		/// <summary>
		/// If no chats are shown.
		/// </summary>
		[ObservableProperty]
		private bool isEmpty;

		/// <summary>
		/// Why no chats are shown.
		/// </summary>
		[ObservableProperty]
		private string emptyText = string.Empty;

		/// <summary>
		/// The text of the action under the empty list, which starts a new chat, when the user has no chats at all. Otherwise
		/// null, and no action shows.
		/// </summary>
		[ObservableProperty]
		private string? emptyActionText;

		/// <summary>
		/// The text of the chip that shows only unread chats, with how many there are.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(UnreadChipDescription))]
		private string unreadChipText = string.Empty;

		/// <summary>
		/// If the contact requests show: when there are any, and the whole list is shown.
		/// </summary>
		public bool ShowsRequests => this.Requests.Count > 0 && this.IsAllSelected && string.IsNullOrWhiteSpace(this.SearchText);

		/// <summary>
		/// The number of requests waiting, as shown on their heading.
		/// </summary>
		public string RequestCount => this.Requests.Count.ToString(CultureInfo.CurrentCulture);

		#endregion

		#region Life cycle

		/// <inheritdoc/>
		/// <remarks>
		/// A tab can be started both through its page and directly, so the events are only followed once.
		/// </remarks>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			if (this.initialized)
				return;

			this.initialized = true;

			ConversationStore.Changed += this.Store_Changed;
			ContactStore.Changed += this.Store_Changed;
			GroupStore.Changed += this.Store_Changed;
			ContactRequests.Changed += this.ContactRequests_Changed;
			ServiceRef.XmppService.OnPresence += this.Xmpp_OnPresence;
			PhotoCache.Changed += this.PhotoCache_Changed;

			try
			{
				await ConversationStore.EnsureNotesAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			await this.LoadAsync();
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();
			await this.LoadAsync();
		}

		/// <inheritdoc/>
		public override Task OnDisposeAsync()
		{
			if (!this.initialized)
				return base.OnDisposeAsync();

			this.initialized = false;

			ConversationStore.Changed -= this.Store_Changed;
			ContactStore.Changed -= this.Store_Changed;
			GroupStore.Changed -= this.Store_Changed;
			ContactRequests.Changed -= this.ContactRequests_Changed;
			ServiceRef.XmppService.OnPresence -= this.Xmpp_OnPresence;
			PhotoCache.Changed -= this.PhotoCache_Changed;

			this.searchDelay?.Cancel();
			this.reloadDelay?.Cancel();

			return base.OnDisposeAsync();
		}

		#endregion

		#region Loading and filtering

		/// <summary>
		/// Reads the chats and the contacts they are with, and shows them. A load asked for while one runs is done right after
		/// it, so the last change is always shown.
		/// </summary>
		private async Task LoadAsync()
		{
			if (Interlocked.Exchange(ref this.loading, 1) == 1)
			{
				this.loadAgain = true;
				return;
			}

			try
			{
				do
				{
					this.loadAgain = false;
					await this.LoadOnceAsync();
				}
				while (this.loadAgain);
			}
			finally
			{
				Volatile.Write(ref this.loading, 0);
			}
		}

		/// <summary>
		/// Reads the chats and the contacts they are with, and shows them.
		/// </summary>
		private async Task LoadOnceAsync()
		{
			try
			{
				IReadOnlyList<Conversation> Conversations = await ConversationStore.GetAllAsync();
				Dictionary<string, Contact> Contacts = new(StringComparer.OrdinalIgnoreCase);

				foreach (Contact Contact in await ContactStore.GetAllAsync())
				{
					if (!string.IsNullOrEmpty(Contact.ChatAddress.Value))
						Contacts[Contact.ChatAddress.Value] = Contact;
				}

				List<ConversationItem> Items = [];

				foreach (Conversation Conversation in Conversations)
				{
					Contacts.TryGetValue(Conversation.Address.Value, out Contact? Contact);
					Items.Add(new ConversationItem(Conversation, Contact, this.OpenChatAsync, this.ShowActionsAsync));
				}

				List<GroupInviteItem> Invites = [];

				foreach (ChatGroup Group in await GroupStore.GetInvitesAsync())
				{
					string Inviter = Contacts.TryGetValue(Group.InvitedBy, out Contact? From) ? From.DisplayName : Group.InvitedBy;
					Invites.Add(new GroupInviteItem(Group, Inviter));
				}

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.all.Clear();
					this.all.AddRange(Items);
					this.Invites.Clear();
					foreach (GroupInviteItem Invite in Invites)
						this.Invites.Add(Invite);
					this.OnPropertyChanged(nameof(this.ShowsInvites));
					this.LoadRequests();
					this.ApplyFilter();
					this.IsLoading = false;
				});

				await LoadPhotosAsync(Items);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await MainThread.InvokeOnMainThreadAsync(() => this.IsLoading = false);
			}
		}

		/// <summary>
		/// Shows the chats that match the search and the filter.
		/// </summary>
		private void ApplyFilter()
		{
			string Search = this.SearchText.Trim();
			int UnreadChats = this.all.Count(Item => Item.HasUnread);

			this.Items.Clear();

			foreach (ConversationItem Item in this.all)
			{
				if (this.IsUnreadSelected && !Item.HasUnread)
					continue;

				if (this.IsGroupsSelected && !Item.IsGroup)
					continue;

				if (Search.Length > 0 && Item.SearchText.IndexOf(Search, StringComparison.CurrentCultureIgnoreCase) < 0)
					continue;

				this.Items.Add(Item);
			}

			for (int i = 0; i < this.Items.Count; i++)
			{
				this.Items[i].CardPosition = this.Items.Count == 1 ? ListCardPosition.Only :
					i == 0 ? ListCardPosition.First :
					i == this.Items.Count - 1 ? ListCardPosition.Last :
					ListCardPosition.Middle;
			}

			this.UnreadChipText = UnreadChats > 0 ?
				ServiceRef.Localizer[nameof(AppResources.ChatsFilterUnreadCount), UnreadChats] :
				ServiceRef.Localizer[nameof(AppResources.ChatsFilterUnread)];

			this.IsEmpty = this.Items.Count == 0;

			if (Search.Length > 0)
				this.EmptyText = ServiceRef.Localizer[nameof(AppResources.ChatsNoMatches)];
			else if (this.IsUnreadSelected)
				this.EmptyText = ServiceRef.Localizer[nameof(AppResources.ChatsNoUnread)];
			else if (this.IsGroupsSelected)
				this.EmptyText = ServiceRef.Localizer[nameof(AppResources.ChatsNoGroups)];
			else
				this.EmptyText = ServiceRef.Localizer[nameof(AppResources.ChatsEmpty)];

			this.EmptyActionText = Search.Length == 0 && this.IsAllSelected ? ServiceRef.Localizer[nameof(AppResources.ChatsNew)].Value : null;

			this.OnPropertyChanged(nameof(this.ShowsRequests));
			this.OnPropertyChanged(nameof(this.ShowsInvites));
		}

		/// <summary>
		/// Shows the contact requests that wait for an answer.
		/// </summary>
		private void LoadRequests()
		{
			this.Requests.Clear();

			foreach (ContactRequest Request in ContactRequests.Pending)
				this.Requests.Add(new ContactRequestItem(Request));

			this.OnPropertyChanged(nameof(this.RequestCount));
			this.OnPropertyChanged(nameof(this.ShowsRequests));
		}

		partial void OnSearchTextChanged(string value)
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
		/// A filter chip's text, as screen readers say it: with "selected" after it when the chip is on.
		/// </summary>
		/// <param name="Text">The chip's text.</param>
		/// <param name="Selected">If the chip is on.</param>
		/// <returns>The spoken text.</returns>
		private static string DescribeChip(string Text, bool Selected)
		{
			return Selected ? ServiceRef.Localizer[nameof(AppResources.MainTabSelected), Text] : Text;
		}

		/// <summary>
		/// Shows all chats, only the ones with unread messages, or only groups' chats.
		/// </summary>
		/// <param name="Key">The filter: <see cref="AllFilter"/>, <see cref="UnreadFilter"/> or <see cref="GroupsFilter"/>.</param>
		[RelayCommand]
		private void SelectFilter(string? Key)
		{
			this.Filter = Key is UnreadFilter or GroupsFilter ? Key : AllFilter;
			this.ApplyFilter();
		}

		#endregion

		#region Opening

		/// <summary>
		/// Opens a chat.
		/// </summary>
		/// <param name="Item">The chat.</param>
		private async Task OpenChatAsync(ConversationItem Item)
		{
			try
			{
				string? LegalId = Item.IsNotes ? ServiceRef.TagProfile.LegalIdentity?.Id : Item.Contact?.LegalId.Value;
				ChatNavigationArgs Args = new(LegalId, Item.Address, Item.Title);

				await ServiceRef.NavigationService.GoToAsync(nameof(ChatPage), Args, BackMethod.Pop, Item.Address);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertChatOpenFailedTitle)]);
			}
		}

		/// <summary>
		/// Asks if the user wants to chat with one person or make a group, and starts it.
		/// </summary>
		[RelayCommand]
		private async Task NewAsync()
		{
			try
			{
				NewChatChoice? Choice = await NewChatPopup.ShowAsync();

				switch (Choice)
				{
					case NewChatChoice.Chat:
						await this.NewChatAsync();
						break;

					case NewChatChoice.Group:
						await ServiceRef.NavigationService.GoToAsync(nameof(NewGroupPage), new NewGroupNavigationArgs(), BackMethod.Pop);
						break;
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertChatNewFailedTitle)]);
			}
		}

		/// <summary>
		/// Joins a group the user is invited to, and opens its chat.
		/// </summary>
		/// <param name="Item">The invite.</param>
		[RelayCommand]
		private async Task JoinGroupAsync(GroupInviteItem? Item)
		{
			if (Item is null)
				return;

			try
			{
				await GroupService.JoinAsync(Item.Group);

				ChatNavigationArgs Args = new(null, Item.Group.Address.Value, Item.Group.Name);
				await ServiceRef.NavigationService.GoToAsync(nameof(ChatPage), Args, BackMethod.Pop, Item.Group.Address.Value);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertGroupJoinFailedTitle), Item.Group.Name]);
			}
		}

		/// <summary>
		/// Turns down an invite to a group.
		/// </summary>
		/// <param name="Item">The invite.</param>
		[RelayCommand]
		private async Task DeclineGroupAsync(GroupInviteItem? Item)
		{
			if (Item is null)
				return;

			try
			{
				await GroupService.DeclineAsync(Item.Group);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertGroupDeclineFailedTitle), Item.Group.Name]);
			}
		}

		/// <summary>
		/// Picks a contact, and opens the chat with them.
		/// </summary>
		private async Task NewChatAsync()
		{
			try
			{
				TaskCompletionSource<ContactInfoModel?> Selection = new();
				ContactListNavigationArgs Args = new(ServiceRef.Localizer[nameof(AppResources.ContactPickChatTitle)], Selection);

				await ServiceRef.NavigationService.GoToAsync(nameof(MyContactsPage), Args, BackMethod.Pop);

				ContactInfoModel? Picked = await Selection.Task;
				string? Address = Picked?.BareJid?.Value;
				if (Picked is null || string.IsNullOrEmpty(Address))
					return;

				ChatNavigationArgs ChatArgs = new(Picked.LegalId?.Value, Address, Picked.FriendlyName);
				await ServiceRef.NavigationService.GoToAsync(nameof(ChatPage), ChatArgs, BackMethod.Pop, Address);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertChatNewFailedTitle)]);
			}
		}

		/// <summary>
		/// Shows a contact request, where the user can accept it or not.
		/// </summary>
		/// <param name="Item">The request.</param>
		[RelayCommand]
		private Task ReviewRequestAsync(ContactRequestItem? Item)
		{
			return Item is null ? Task.CompletedTask : ContactRequestPopup.ShowAsync(Item.Request);
		}

		#endregion

		#region Chat actions

		/// <summary>
		/// Shows what can be done with a chat, and does what the user chooses.
		/// </summary>
		/// <param name="Item">The chat.</param>
		private async Task ShowActionsAsync(ConversationItem Item)
		{
			ChatAction? Action = null;

			try
			{
				Action = await ChatActionsPopup.ShowAsync(Item.Title, Item.IsPinned, Item.IsMuted, Item.HasUnread);

				switch (Action)
				{
					case ChatAction.Pin:
					case ChatAction.Unpin:
						await ConversationStore.SetPinnedAsync(Item.Address, Action == ChatAction.Pin);
						break;

					case ChatAction.Mute:
					case ChatAction.Unmute:
						await ConversationStore.SetMutedAsync(Item.Address, Action == ChatAction.Mute);
						break;

					case ChatAction.MarkRead:
						await ConversationStore.MarkReadAsync(Item.Address);
						break;

					case ChatAction.Delete:
						await this.DeleteChatAsync(Item);
						break;
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, Action == ChatAction.Delete ?
					ServiceRef.Localizer[nameof(AppResources.AlertChatDeleteFailedTitle)] :
					ServiceRef.Localizer[nameof(AppResources.AlertChatChangeFailedTitle)]);
			}
		}

		/// <summary>
		/// Deletes a chat from this phone, after asking.
		/// </summary>
		private async Task DeleteChatAsync(ConversationItem Item)
		{
			string Title = Item.IsNotes ?
				ServiceRef.Localizer[nameof(AppResources.AlertChatDeleteNotesTitle)] :
				ServiceRef.Localizer[nameof(AppResources.ChatsDeleteQuestion), Item.Title];
			string DeleteText = ServiceRef.Localizer[Item.IsNotes ? nameof(AppResources.AlertChatDeleteNotesAction) : nameof(AppResources.AlertChatDeleteAction)];

			bool Delete = await ServiceRef.AlertService.ConfirmAsync(Title,
				ServiceRef.Localizer[Item.IsNotes ? nameof(AppResources.ChatsDeleteNotesMessage) : nameof(AppResources.ChatsDeleteMessage), Item.Title],
				DeleteText, Mark: AlertMark.Delete);

			if (!Delete)
				return;

			await ConversationStore.DeleteChatAsync(Item.Address);
			await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ChatsDeleted)]);
		}

		#endregion

		#region Events

		private void Store_Changed(object? Sender, EventArgs e)
		{
			// Several changes often come together, such as when messages arrive after being offline, so they are shown at once.
			this.reloadDelay?.Cancel();
			CancellationTokenSource Delay = new();
			this.reloadDelay = Delay;

			_ = Task.Delay(300, Delay.Token).ContinueWith(T =>
			{
				if (!T.IsCanceled)
					_ = this.LoadAsync();
			}, TaskScheduler.Default);
		}

		private void ContactRequests_Changed(object? Sender, EventArgs e)
		{
			MainThread.BeginInvokeOnMainThread(this.LoadRequests);
		}

		/// <summary>
		/// Shows the photos of the people the chats are with, and the user's own on their notes. Groups have none.
		/// </summary>
		private static async Task LoadPhotosAsync(IEnumerable<ConversationItem> Items)
		{
			foreach (ConversationItem Item in Items)
			{
				if (Item.IsGroup)
					continue;

				ImageSource? Photo = await PhotoCache.GetAsync(Item.Address);
				if (Photo is not null)
					MainThread.BeginInvokeOnMainThread(() => Item.Photo = Photo);
			}
		}

		private void PhotoCache_Changed(object? Sender, string Address)
		{
			MainThread.BeginInvokeOnMainThread(() =>
			{
				List<ConversationItem> Items = [.. this.all.Where(Item => string.Equals(Item.Address, Address, StringComparison.OrdinalIgnoreCase))];
				_ = LoadPhotosAsync(Items);
			});
		}

		private Task Xmpp_OnPresence(object? Sender, PresenceEventArgs e)
		{
			MainThread.BeginInvokeOnMainThread(() =>
			{
				foreach (ConversationItem Item in this.all)
				{
					if (string.Equals(Item.Address, e.FromBareJID, StringComparison.OrdinalIgnoreCase))
						Item.UpdatePresence();
				}
			});

			return Task.CompletedTask;
		}

		#endregion
	}
}
