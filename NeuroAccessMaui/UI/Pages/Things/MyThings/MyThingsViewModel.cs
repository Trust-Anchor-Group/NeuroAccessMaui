using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.Notification.Things;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.QR;
using NeuroAccessMaui.UI.Pages.Contacts.MyContacts;
using NeuroAccessMaui.UI.Pages.Things.ThingAccess;
using NeuroAccessMaui.UI.Pages.Things.ViewClaimThing;
using NeuroAccessMaui.UI.Pages.Things.ViewThing;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Events;
using Waher.Networking.XMPP.Provisioning;
using Waher.Persistence;
using Waher.Persistence.Filters;

namespace NeuroAccessMaui.UI.Pages.Things.MyThings
{
	/// <summary>
	/// View model for My things: the requests that wait for the user's answer, the user's own things, and the things others
	/// share with them. Chat also opens it to pick a thing to share.
	/// </summary>
	public partial class MyThingsViewModel : BaseViewModel
	{
		private readonly INotificationServiceV2 notificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
		private readonly Dictionary<CaseInsensitiveString, List<ThingItem>> byBareJid = [];
		private readonly TaskCompletionSource<ContactInfoModel?>? result;
		private int loadVersion;

		/// <summary>
		/// Creates the view model for My things.
		/// </summary>
		/// <param name="Args">Navigation arguments. With a place for the result, the user picks a thing to share.</param>
		public MyThingsViewModel(MyThingsNavigationArgs? Args)
		{
			this.result = Args?.ThingToShare;
			this.IsPicking = this.result is not null;
			this.Title = ServiceRef.Localizer[this.IsPicking ? nameof(AppResources.ThingsChooseThing) : nameof(AppResources.ThingsMyThings)];
			this.EmptyBody = ServiceRef.Localizer[this.IsPicking ? nameof(AppResources.ThingsEmptyPickBody) : nameof(AppResources.ThingsEmptyBody)];
			this.EmptyActionText = this.IsPicking ? null : ServiceRef.Localizer[nameof(AppResources.ThingsAddThing)].Value;
		}

		#region Properties

		/// <summary>
		/// The requests that wait for the user's answer, newest first.
		/// </summary>
		public ObservableCollection<ThingRequestItem> Requests { get; } = [];

		/// <summary>
		/// The user's own things.
		/// </summary>
		public ObservableCollection<ThingItem> OwnThings { get; } = [];

		/// <summary>
		/// The things others share with the user.
		/// </summary>
		public ObservableCollection<ThingItem> SharedThings { get; } = [];

		/// <summary>
		/// The page's title.
		/// </summary>
		[ObservableProperty]
		private string title = string.Empty;

		/// <summary>
		/// If the user picks a thing to share, rather than browsing their things.
		/// </summary>
		[ObservableProperty]
		private bool isPicking;

		/// <summary>
		/// If the things are being loaded the first time.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsEmpty))]
		private bool isLoading = true;

		/// <summary>
		/// If requests wait for the user's answer.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsEmpty))]
		private bool hasRequests;

		/// <summary>
		/// How many requests wait, for the section heading.
		/// </summary>
		[ObservableProperty]
		private string? requestCount;

		/// <summary>
		/// If the user has things of their own.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsEmpty))]
		private bool hasOwnThings;

		/// <summary>
		/// If others share things with the user.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsEmpty))]
		private bool hasSharedThings;

		/// <summary>
		/// What the empty page says.
		/// </summary>
		public string EmptyBody { get; }

		/// <summary>
		/// The empty page's action, adding a thing, or null when the user picks a thing to share, so it offers none.
		/// </summary>
		public string? EmptyActionText { get; }

		/// <summary>
		/// If the page has nothing to show, once it has loaded.
		/// </summary>
		public bool IsEmpty => !this.IsLoading && !this.HasRequests && !this.HasOwnThings && !this.HasSharedThings;

		#endregion

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			ServiceRef.XmppService.OnPresence += this.Xmpp_OnPresence;
			ServiceRef.XmppService.OnRosterItemAdded += this.Xmpp_OnRosterItemChanged;
			ServiceRef.XmppService.OnRosterItemUpdated += this.Xmpp_OnRosterItemChanged;
			ServiceRef.XmppService.OnRosterItemRemoved += this.Xmpp_OnRosterItemChanged;
			this.notificationService.OnNotificationAdded += this.NotificationService_OnNotificationAdded;
			ServiceRef.NotificationService.OnNewNotification += this.NotificationService_OnNewNotification;
			ServiceRef.NotificationService.OnNotificationsDeleted += this.NotificationService_OnNotificationsDeleted;
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			if (this.result is not null && this.result.Task.IsCompleted)
			{
				await this.GoBack();
				return;
			}

			await this.LoadAsync();
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			ServiceRef.XmppService.OnPresence -= this.Xmpp_OnPresence;
			ServiceRef.XmppService.OnRosterItemAdded -= this.Xmpp_OnRosterItemChanged;
			ServiceRef.XmppService.OnRosterItemUpdated -= this.Xmpp_OnRosterItemChanged;
			ServiceRef.XmppService.OnRosterItemRemoved -= this.Xmpp_OnRosterItemChanged;
			this.notificationService.OnNotificationAdded -= this.NotificationService_OnNotificationAdded;
			ServiceRef.NotificationService.OnNewNotification -= this.NotificationService_OnNewNotification;
			ServiceRef.NotificationService.OnNotificationsDeleted -= this.NotificationService_OnNotificationsDeleted;

			this.result?.TrySetResult(null);

			await base.OnDisposeAsync();
		}

		/// <summary>
		/// Gets the notification events the app kept the way it did before the notification records, about a thing.
		/// </summary>
		/// <param name="Thing">The thing.</param>
		/// <returns>The events, or null if there are none.</returns>
		public static NotificationEvent[]? GetNotificationEvents(ContactInfo Thing)
		{
			if (!string.IsNullOrEmpty(Thing.SourceId) ||
				!string.IsNullOrEmpty(Thing.Partition) ||
				!string.IsNullOrEmpty(Thing.NodeId) ||
				!ServiceRef.NotificationService.TryGetNotificationEvents(NotificationEventType.Contacts, Thing.BareJid, out NotificationEvent[]? ContactEvents))
			{
				ContactEvents = null;
			}

			if (!ServiceRef.NotificationService.TryGetNotificationEvents(NotificationEventType.Things, Thing.ThingNotificationCategoryKey, out NotificationEvent[]? ThingEvents))
				ThingEvents = null;

			return ThingEvents is null ? ContactEvents : (ContactEvents?.Join(ThingEvents) ?? ThingEvents);
		}

		/// <summary>
		/// Checks two sets of meta-data about a thing, to see if they match.
		/// </summary>
		/// <param name="MetaData1">First set of meta-data.</param>
		/// <param name="MetaData2">Second set of meta-data.</param>
		/// <returns>If they are the same.</returns>
		public static bool AreSame(Property[]? MetaData1, Property[]? MetaData2)
		{
			if ((MetaData1 is null) ^ (MetaData2 is null))
				return false;

			if (MetaData1 is null || MetaData2 is null)
				return true;

			int c = MetaData1.Length;
			if (MetaData2.Length != c)
				return false;

			for (int i = 0; i < c; i++)
			{
				if ((MetaData1[i].Name != MetaData2[i].Name) || (MetaData1[i].Value != MetaData2[i].Value))
					return false;
			}

			return true;
		}

		/// <summary>
		/// Opens a thing, or picks it when the user picks a thing to share.
		/// </summary>
		/// <param name="Item">The thing.</param>
		[RelayCommand]
		private async Task OpenThingAsync(ThingItem? Item)
		{
			if (Item is null)
				return;

			try
			{
				if (this.result is not null)
				{
					this.result.TrySetResult(new ContactInfoModel(Item.Thing));
					await this.GoBack();
					return;
				}

				ViewThingNavigationArgs Args = new(Item.Thing, GetNotificationEvents(Item.Thing) ?? []);
				await ServiceRef.NavigationService.GoToAsync(nameof(ViewThingPage), Args, BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertThingOpenFailedTitle)]);
			}
		}

		/// <summary>
		/// Opens a request, as a tap on it in Needs you on Home or in the notification list does.
		/// </summary>
		/// <param name="Item">The request.</param>
		[RelayCommand]
		private async Task OpenRequestAsync(ThingRequestItem? Item)
		{
			if (Item is null)
				return;

			try
			{
				if (Item.LegacyEvent is not null)
					await Item.LegacyEvent.Open();
				else
					await this.notificationService.OpenAsync(Item.Id, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertThingRequestFailedTitle)]);
			}
		}

		/// <summary>
		/// Adds a thing: scans the code on it, which opens the page to claim it or the thing itself.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task AddThingAsync()
		{
			try
			{
				await QrCode.ScanQrCodeAndHandleResult(nameof(AppResources.ThingsAddThing), [Constants.UriSchemes.IotDisco]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertThingScanFailedTitle)]);
			}
		}

		/// <summary>
		/// Says what smart things are.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ExplainAsync()
		{
			try
			{
				await ThingsExplainerPopup.ShowAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Loads the requests and the things, and shows them. A later load wins over one still running.
		/// </summary>
		private async Task LoadAsync()
		{
			int Version = Interlocked.Increment(ref this.loadVersion);

			try
			{
				List<ContactInfo> Things = await LoadThingsAsync();
				List<ThingRequestItem> Requests = this.IsPicking ? [] : await LoadRequestsAsync();
				Dictionary<string, string> LastValues = await LoadLastValuesAsync();
				List<KeyValuePair<string, bool>> Addresses = [.. Things.Select(Thing =>
					new KeyValuePair<string, bool>(Thing.BareJid.Value ?? string.Empty, IsNode(Thing)))];
				List<ThingItem> Own = [];
				List<ThingItem> Shared = [];

				foreach (ContactInfo Thing in Things)
				{
					int Behind = ThingRowRules.CountBehind(Thing.BareJid.Value ?? string.Empty, IsNode(Thing), Addresses);
					string? CountKey = ThingRowRules.CountKey(Behind);
					string? CountText = CountKey is null ? null : ServiceRef.Localizer[CountKey, Behind].Value;
					string? LastValue = LastValues.TryGetValue(Thing.ThingNotificationCategoryKey, out string? Kept) ? Kept : null;
					ThingItem Item = new(Thing, ThingRowRules.ValueOf(CountText, LastValue));

					if (Item.IsOwn)
						Own.Add(Item);
					else
						Shared.Add(Item);
				}

				MainThread.BeginInvokeOnMainThread(() =>
				{
					if (Version != this.loadVersion)
						return;

					this.ShowRequests(Requests);

					this.byBareJid.Clear();
					Fill(this.OwnThings, Own, this.byBareJid);
					Fill(this.SharedThings, Shared, this.byBareJid);

					this.HasOwnThings = this.OwnThings.Count > 0;
					this.HasSharedThings = this.SharedThings.Count > 0;
					this.UpdateRequestCounts();
					this.IsLoading = false;
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				MainThread.BeginInvokeOnMainThread(() => this.IsLoading = false);
			}
		}

		/// <summary>
		/// Loads the requests again, when one comes or is answered.
		/// </summary>
		private async Task ReloadRequestsAsync()
		{
			if (this.IsPicking)
				return;

			try
			{
				List<ThingRequestItem> Requests = await LoadRequestsAsync();
				MainThread.BeginInvokeOnMainThread(() => this.ShowRequests(Requests));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Shows the requests that wait.
		/// </summary>
		/// <param name="Requests">The requests, newest first.</param>
		private void ShowRequests(List<ThingRequestItem> Requests)
		{
			this.Requests.Clear();

			foreach (ThingRequestItem Request in Requests)
				this.Requests.Add(Request);

			this.HasRequests = this.Requests.Count > 0;
			this.UpdateRequestCounts();
			this.RequestCount = this.HasRequests ? this.Requests.Count.ToString(CultureInfo.CurrentCulture) : null;
		}

		/// <summary>
		/// Counts, on each thing's row, the requests about it that wait, from the requests Needs you lists. Runs on the main
		/// thread, whenever the requests or the things are loaded again.
		/// </summary>
		private void UpdateRequestCounts()
		{
			foreach (ThingItem Item in this.OwnThings.Concat(this.SharedThings))
			{
				ContactInfo Thing = Item.Thing;
				string RowJid = Thing.BareJid.Value ?? string.Empty;
				int Count = 0;

				foreach (ThingRequestItem Waiting in this.Requests)
				{
					ThingAccessRequest? Request = Waiting.Request;

					if (Request is not null && ThingRowRules.IsAboutRow(ThingAccessRequest.BareJidOf(Request.ThingJid), Request.NodeId,
						Request.SourceId, Request.Partition, RowJid, Thing.NodeId, Thing.SourceId, Thing.Partition))
					{
						Count++;
					}
				}

				Item.RequestCount = Count;
			}
		}

		/// <summary>
		/// Fills a list of things, and notes each row by the thing's address, so its state can follow the thing.
		/// </summary>
		/// <param name="Target">The list shown.</param>
		/// <param name="Items">The rows to show.</param>
		/// <param name="ByBareJid">The rows by the thing's address.</param>
		private static void Fill(ObservableCollection<ThingItem> Target, List<ThingItem> Items, Dictionary<CaseInsensitiveString, List<ThingItem>> ByBareJid)
		{
			Target.Clear();

			foreach (ThingItem Item in Items)
			{
				Target.Add(Item);

				if (!ByBareJid.TryGetValue(Item.Thing.BareJid, out List<ThingItem>? Rows))
				{
					Rows = [];
					ByBareJid[Item.Thing.BareJid] = Rows;
				}

				Rows.Add(Item);
			}
		}

		/// <summary>
		/// Loads the things: those kept on the phone, completed with the things the user owns, as the registry lists them
		/// when the app is connected. New things are kept, and kept things the registry has changed are updated.
		/// </summary>
		/// <returns>The things, sorted by name.</returns>
		private static async Task<List<ContactInfo>> LoadThingsAsync()
		{
			List<ContactInfo> Things = [];
			Dictionary<string, ContactInfo> ByAddress = new(StringComparer.Ordinal);

			foreach (ContactInfo Info in await Database.Find<ContactInfo>(new FilterFieldEqualTo("IsThing", true)))
			{
				Things.Add(Info);
				ByAddress[AddressOf(Info.BareJid, Info.SourceId, Info.Partition, Info.NodeId)] = Info;
			}

			SearchResultThing[] Owned = [];

			if (ServiceRef.XmppService.IsOnline)
			{
				try
				{
					Owned = await ServiceRef.XmppService.GetAllMyDevices();
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			}

			foreach (SearchResultThing Thing in Owned)
			{
				Property[] MetaData = ViewClaimThingViewModel.ToProperties(Thing.Tags);
				string Address = AddressOf(Thing.Jid, Thing.Node.SourceId, Thing.Node.Partition, Thing.Node.NodeId);

				if (ByAddress.TryGetValue(Address, out ContactInfo? Info))
				{
					if (!Info.Owner.HasValue || !Info.Owner.Value || !AreSame(Info.MetaData, MetaData))
					{
						Info.Owner = true;
						Info.MetaData = MetaData;
						Info.FriendlyName = ViewClaimThingViewModel.GetFriendlyName(MetaData) ?? string.Empty;

						await Database.Update(Info);
					}

					continue;
				}

				Info = new ContactInfo()
				{
					BareJid = Thing.Jid,
					LegalId = string.Empty,
					LegalIdentity = null,
					FriendlyName = ViewClaimThingViewModel.GetFriendlyName(Thing.Tags) ?? string.Empty,
					IsThing = true,
					SourceId = Thing.Node.SourceId,
					Partition = Thing.Node.Partition,
					NodeId = Thing.Node.NodeId,
					Owner = true,
					MetaData = MetaData,
					RegistryJid = ServiceRef.XmppService.RegistryServiceJid
				};

				foreach (MetaDataTag Tag in Thing.Tags)
				{
					if (Tag.Name.Equals("R", StringComparison.OrdinalIgnoreCase))
						Info.RegistryJid = Tag.StringValue;
				}

				await Database.Insert(Info);

				Things.Add(Info);
				ByAddress[Address] = Info;
			}

			await Database.Provider.Flush();

			Things.Sort((First, Second) => string.Compare(NameOf(First), NameOf(Second), StringComparison.CurrentCultureIgnoreCase));
			return Things;
		}

		/// <summary>
		/// Loads the requests that wait for the user's answer: the notification records, and the events the app kept the way
		/// it did before them.
		/// </summary>
		/// <returns>The requests, newest first.</returns>
		private static Task<List<ThingRequestItem>> LoadRequestsAsync()
		{
			return LoadRequestsAsync(null);
		}

		/// <summary>
		/// Loads the requests that wait for the user's answer, as Needs you lists them, or only those a test picks, such as the
		/// requests about one thing. A record whose request can't be read is left out when a test is given.
		/// </summary>
		/// <param name="Picks">The test, or null for all requests.</param>
		/// <returns>The requests, newest first.</returns>
		internal static async Task<List<ThingRequestItem>> LoadRequestsAsync(Func<ThingAccessRequest, bool>? Picks)
		{
			List<(DateTime When, ThingRequestItem Item)> Found = [];

			foreach (NotificationRecord Record in await ThingAccessNotifications.GetWaitingAsync())
			{
				ThingAccessRequest? Request = ThingAccessNotifications.RequestOf(Record);
				ThingRequestItem Item;

				if (Picks is not null && (Request is null || !Picks(Request)))
					continue;

				if (Request is null)
				{
					string? Body = string.IsNullOrWhiteSpace(Record.Body) ? null : Record.Body.Trim();
					Item = new ThingRequestItem(Record.Id, Record.Title, Body, ThingAccessNotifications.TimeTextOf(Record.TimestampCreated),
						null, Record.EntityId ?? Record.Id, null);
				}
				else
					Item = await CreateItemAsync(Record.Id, Request, Record.TimestampCreated, null);

				Found.Add((Record.TimestampCreated, Item));
			}

			foreach (NotificationEvent Event in ServiceRef.NotificationService.GetEvents(NotificationEventType.Things))
			{
				if (Event is not ProvisioningNotificationEvent Question)
					continue;

				ThingAccessRequest? Request = ThingAccessLegacy.RequestOf(Question);
				if (Request is null || (Picks is not null && !Picks(Request)))
					continue;

				string Id = Event.ObjectId ?? Request.CorrelationId;
				Found.Add((Event.Received, await CreateItemAsync(Id, Request, Event.Received, Event)));
			}

			return [.. Found.OrderByDescending(Entry => Entry.When).Select(Entry => Entry.Item)];
		}

		/// <summary>
		/// Creates the row of a request: who asks, what, about which thing, and when.
		/// </summary>
		/// <param name="Id">The notification record ID, or the older event's object ID.</param>
		/// <param name="Request">The request.</param>
		/// <param name="Received">When the request came, in UTC.</param>
		/// <param name="LegacyEvent">The older event, when the request is one.</param>
		/// <returns>The row.</returns>
		private static async Task<ThingRequestItem> CreateItemAsync(string Id, ThingAccessRequest Request, DateTime Received, NotificationEvent? LegacyEvent)
		{
			string RemoteName = await ThingAccessNotifications.RemoteNameAsync(Request);
			string ThingName = await ThingAccessNotifications.ThingNameAsync(Request);
			string Title = ServiceRef.Localizer[ThingAccessTexts.TitleKey(Request.Kind), RemoteName, ThingName];
			string Subtitle = ServiceRef.Localizer[ThingAccessTexts.BodyKey(Request.Kind)];

			return new ThingRequestItem(Id, Title, Subtitle, ThingAccessNotifications.TimeTextOf(Received), RemoteName,
				ThingAccessRequest.BareJidOf(Request.RemoteJid), LegacyEvent)
			{
				Request = Request
			};
		}

		/// <summary>
		/// Gets the main values the things' pages last read, by thing, or none if they can't be read.
		/// </summary>
		/// <returns>The values.</returns>
		private static async Task<Dictionary<string, string>> LoadLastValuesAsync()
		{
			try
			{
				return await ThingLastValue.LoadAllAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return new Dictionary<string, string>(StringComparer.Ordinal);
			}
		}

		/// <summary>
		/// Gets if a thing is a node behind another thing.
		/// </summary>
		/// <param name="Thing">The thing.</param>
		/// <returns>If it names a node.</returns>
		private static bool IsNode(ContactInfo Thing)
		{
			return !string.IsNullOrEmpty(Thing.NodeId) || !string.IsNullOrEmpty(Thing.SourceId) || !string.IsNullOrEmpty(Thing.Partition);
		}

		/// <summary>
		/// The name a thing is sorted by.
		/// </summary>
		/// <param name="Thing">The thing.</param>
		/// <returns>Its name, or its address when it has none.</returns>
		private static string NameOf(ContactInfo Thing)
		{
			return string.IsNullOrWhiteSpace(Thing.FriendlyName) ? Thing.BareJid.Value : Thing.FriendlyName;
		}

		/// <summary>
		/// A key that tells a thing apart: its address and, for a thing behind another thing, its node.
		/// </summary>
		/// <param name="BareJid">The thing's address.</param>
		/// <param name="SourceId">The node's source, if any.</param>
		/// <param name="Partition">The node's partition, if any.</param>
		/// <param name="NodeId">The node, if any.</param>
		/// <returns>The key.</returns>
		private static string AddressOf(string BareJid, string? SourceId, string? Partition, string? NodeId)
		{
			return BareJid.ToLowerInvariant() + ", " + SourceId + ", " + Partition + ", " + NodeId;
		}

		private Task Xmpp_OnPresence(object? Sender, PresenceEventArgs Args)
		{
			this.UpdateStatus(Args.FromBareJID);
			return Task.CompletedTask;
		}

		private Task Xmpp_OnRosterItemChanged(object? Sender, RosterItem Item)
		{
			this.UpdateStatus(Item.BareJid);
			return Task.CompletedTask;
		}

		/// <summary>
		/// Shows the state of the rows of a thing again, when its connection changes.
		/// </summary>
		/// <param name="BareJid">The thing's address.</param>
		private void UpdateStatus(string BareJid)
		{
			MainThread.BeginInvokeOnMainThread(() =>
			{
				if (this.byBareJid.TryGetValue(BareJid, out List<ThingItem>? Rows))
				{
					foreach (ThingItem Row in Rows)
						Row.UpdateStatus();
				}
			});
		}

		private Task NotificationService_OnNotificationAdded(object? Sender, NotificationRecordEventArgs Args)
		{
			if (string.Equals(Args.Record.Channel, Constants.PushChannels.Provisioning, StringComparison.OrdinalIgnoreCase))
				_ = this.ReloadRequestsAsync();

			return Task.CompletedTask;
		}

		private Task NotificationService_OnNewNotification(object? Sender, NotificationEventArgs Args)
		{
			if (Args.Event.Type == NotificationEventType.Things)
				_ = this.ReloadRequestsAsync();

			return Task.CompletedTask;
		}

		private Task NotificationService_OnNotificationsDeleted(object? Sender, NotificationEventsArgs Args)
		{
			if (Args.Events.Any(Event => Event.Type == NotificationEventType.Things))
				_ = this.ReloadRequestsAsync();

			return Task.CompletedTask;
		}
	}
}
