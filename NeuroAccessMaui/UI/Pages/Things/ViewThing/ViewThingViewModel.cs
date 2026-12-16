using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Xml;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Contacts.Chat;
using NeuroAccessMaui.UI.Pages.Things.ControlForm;
using NeuroAccessMaui.UI.Pages.Things.ReadSensor;
using NeuroAccessMaui.UI.Pages.Things.ThingAccess;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Concentrator;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Control;
using Waher.Networking.XMPP.DataForms;
using Waher.Networking.XMPP.Events;
using Waher.Networking.XMPP.Provisioning;
using Waher.Networking.XMPP.Sensor;
using Waher.Networking.XMPP.ServiceDiscovery;
using Waher.Networking.XMPP.StanzaErrors;
using Waher.Persistence;
using Waher.Runtime.Geo;
using Waher.Things;
using Waher.Things.SensorData;

namespace NeuroAccessMaui.UI.Pages.Things.ViewThing
{
	/// <summary>
	/// View model for a thing's page: what it is and where, whether it is online, its latest readings, and what the user can
	/// do with it. The page is built from the thing's own data. For the user's own things, it lists the answers given on this
	/// phone to those who asked to use it, and can reset its access.
	/// </summary>
	public partial class ViewThingViewModel : QrXmppViewModel
	{
		/// <summary>
		/// How many readings the page shows. All of them are on the readings page.
		/// </summary>
		private const int maxReadings = 6;

		private static readonly TimeSpan responseTimeout = TimeSpan.FromSeconds(30);

		/// <summary>
		/// How long the app waits for a release, which the server only answers after it has asked the thing. A release that
		/// is not answered in time is not confirmed, since the server may still release the thing.
		/// </summary>
		private static readonly TimeSpan releaseTimeout = TimeSpan.FromSeconds(60);

		/// <summary>
		/// How often the page reads the thing again while it is shown and the thing is online.
		/// </summary>
		private static readonly TimeSpan liveInterval = TimeSpan.FromSeconds(30);

		private readonly IAuthenticationService authenticationService = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
		private readonly Services.Notification.INotificationServiceV2 notificationService =
			ServiceRef.Provider.GetRequiredService<Services.Notification.INotificationServiceV2>();
		/// <summary>
		/// The latest presences, by address. It is used from the connection's thread and the main thread, so it is locked.
		/// </summary>
		private readonly Dictionary<string, PresenceEventArgs> presences = new(StringComparer.InvariantCultureIgnoreCase);
		private readonly ContactInfo? thing;
		private SensorDataClientRequest? readout;
		private bool readoutStarted;
		private bool isShown;
		private Window? window;
		private CancellationTokenSource? liveRefresh;
		private string? savedMainValue;

		/// <summary>
		/// Creates the view model for a thing's page.
		/// </summary>
		/// <param name="Args">Navigation arguments.</param>
		public ViewThingViewModel(ViewThingNavigationArgs? Args)
			: base()
		{
			this.thing = Args?.Thing;

			List<KeyValuePair<string, string>> TagValues = [];

			if (this.thing?.MetaData is not null)
			{
				foreach (Property Tag in this.thing.MetaData)
				{
					this.Tags.Add(new HumanReadableTag(Tag));
					TagValues.Add(new KeyValuePair<string, string>(Tag.Name, Tag.Value));
				}
			}

			ThingPlace Place = ThingPlace.From(TagValues);
			this.PlaceLine = Place.ShortLine;
			this.AddressLine = Place.AddressLine;
			this.AreaLine = Place.AreaLine;
			this.HasPlace = Place.HasPlace;
			this.MapPosition = Place.HasPosition && Place.Latitude is double Latitude && Place.Longitude is double Longitude
				? new GeoPosition(Latitude, Longitude)
				: null;

			foreach (HumanReadableTag Tag in this.Tags)
			{
				if (!ThingPlace.IsPlaceTag(Tag.Name))
					this.Details.Add(new ThingDetailItem(Tag, this.Details.Count > 0));
			}

			this.HasDetails = this.Details.Count > 0;
			this.InContacts = !string.IsNullOrEmpty(this.thing?.ObjectId);
			this.IsOwner = this.thing?.Owner ?? false;
			this.IsSensor = this.thing?.IsSensor ?? false;
			this.IsActuator = this.thing?.IsActuator ?? false;
			this.IsConcentrator = this.thing?.IsConcentrator ?? false;
			this.IsNodeInConcentrator = !string.IsNullOrEmpty(this.thing?.NodeId) || !string.IsNullOrEmpty(this.thing?.SourceId) ||
				!string.IsNullOrEmpty(this.thing?.Partition);
			this.SupportsSensorEvents = this.thing?.SupportsSensorEvents ?? false;
			this.OwnerText = ServiceRef.Localizer[this.IsOwner ? nameof(AppResources.ThingYours) : nameof(AppResources.ThingShared)];
			this.AccessIntro = ServiceRef.Localizer[nameof(AppResources.ThingAccessIntro), this.FriendlyName];
		}

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			ServiceRef.XmppService.OnPresence += this.Xmpp_OnPresence;
			Services.Chat.ConversationStore.Changed += this.ConversationStore_Changed;
			this.notificationService.OnNotificationAdded += this.NotificationService_OnNotificationAdded;
			_ = this.UpdateUnreadChatAsync();
			ServiceRef.XmppService.OnRosterItemAdded += this.Xmpp_OnRosterItemChanged;
			ServiceRef.XmppService.OnRosterItemUpdated += this.Xmpp_OnRosterItemChanged;
			ServiceRef.XmppService.OnRosterItemRemoved += this.Xmpp_OnRosterItemRemoved;
			ServiceRef.TagProfile.Changed += this.TagProfile_Changed;

			await this.CalcThingIsOnline();
			this.GenerateQrCode(this.Link);
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			this.isShown = true;
			this.window = Application.Current?.Windows.FirstOrDefault();
			if (this.window is not null)
			{
				this.window.Stopped += this.Window_Stopped;
				this.window.Resumed += this.Window_Resumed;
			}

			this.UpdateLiveRefresh();

			await this.LoadDecisionsAsync();
			await this.LoadRequestsAsync();
		}

		/// <inheritdoc/>
		public override async Task OnDisappearingAsync()
		{
			this.isShown = false;
			this.ForgetWindow();
			this.StopLiveRefresh();

			await base.OnDisappearingAsync();
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			ServiceRef.XmppService.OnPresence -= this.Xmpp_OnPresence;
			Services.Chat.ConversationStore.Changed -= this.ConversationStore_Changed;
			this.notificationService.OnNotificationAdded -= this.NotificationService_OnNotificationAdded;
			ServiceRef.XmppService.OnRosterItemAdded -= this.Xmpp_OnRosterItemChanged;
			ServiceRef.XmppService.OnRosterItemUpdated -= this.Xmpp_OnRosterItemChanged;
			ServiceRef.XmppService.OnRosterItemRemoved -= this.Xmpp_OnRosterItemRemoved;
			ServiceRef.TagProfile.Changed -= this.TagProfile_Changed;

			this.isShown = false;
			this.ForgetWindow();
			this.StopLiveRefresh();

			await this.CancelReadoutAsync();
			await base.OnDisposeAsync();
		}

		/// <inheritdoc/>
		protected override Task XmppService_ConnectionStateChanged(object? Sender, XmppState NewState)
		{
			MainThread.BeginInvokeOnMainThread(async () =>
			{
				this.SetConnectionStateAndText(NewState);
				await this.CalcThingIsOnline();
			});

			return Task.CompletedTask;
		}

		#region Properties

		/// <summary>
		/// The thing's tags, as it says them about itself.
		/// </summary>
		public ObservableCollection<HumanReadableTag> Tags { get; } = [];

		/// <summary>
		/// The tags that do not say where the thing is, for the details card.
		/// </summary>
		public ObservableCollection<ThingDetailItem> Details { get; } = [];

		/// <summary>
		/// The latest readings, at most a few.
		/// </summary>
		public ObservableCollection<ThingReadingItem> Readings { get; } = [];

		/// <summary>
		/// The answers given on this phone to those who asked to use the thing, newest first.
		/// </summary>
		public ObservableCollection<ThingDecisionItem> Decisions { get; } = [];

		/// <summary>
		/// The thing's name.
		/// </summary>
		public string FriendlyName
		{
			get
			{
				if (this.thing is null)
					return string.Empty;

				return string.IsNullOrWhiteSpace(this.thing.FriendlyName) ? this.thing.BareJid?.Value ?? string.Empty : this.thing.FriendlyName;
			}
		}

		/// <summary>
		/// Where the thing is, in short, for under its name, or empty.
		/// </summary>
		public string PlaceLine { get; }

		/// <summary>
		/// If the page says where the thing is under its name.
		/// </summary>
		public bool HasPlaceLine => !string.IsNullOrEmpty(this.PlaceLine);

		/// <summary>
		/// The street, building, apartment and room, or empty.
		/// </summary>
		public string AddressLine { get; }

		/// <summary>
		/// If the place card shows the address line.
		/// </summary>
		public bool HasAddressLine => !string.IsNullOrEmpty(this.AddressLine);

		/// <summary>
		/// The area, city, region and country, or empty.
		/// </summary>
		public string AreaLine { get; }

		/// <summary>
		/// If the place card shows the area line.
		/// </summary>
		public bool HasAreaLine => !string.IsNullOrEmpty(this.AreaLine);

		/// <summary>
		/// If the place card shows an address.
		/// </summary>
		public bool HasPlaceText => this.HasAddressLine || this.HasAreaLine;

		/// <summary>
		/// If the thing's tags tell where it is.
		/// </summary>
		public bool HasPlace { get; }

		/// <summary>
		/// Where the thing is on a map, or null when its tags give no position.
		/// </summary>
		public GeoPosition? MapPosition { get; }

		/// <summary>
		/// If the place card shows a map.
		/// </summary>
		public bool HasMap => this.MapPosition is not null;

		/// <summary>
		/// If the details card has rows.
		/// </summary>
		public bool HasDetails { get; }

		/// <summary>
		/// Whose thing it is, in words: the user's own, or shared with them.
		/// </summary>
		public string OwnerText { get; }

		/// <summary>
		/// The first line of the Access card.
		/// </summary>
		public string AccessIntro { get; }

		/// <summary>
		/// If the thing is among the app's contacts, so the app follows it.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(CanAdd))]
		[NotifyPropertyChangedFor(nameof(CanRemove))]
		private bool inContacts;

		/// <summary>
		/// If the thing is the user's own.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(CanRemove))]
		[NotifyCanExecuteChangedFor(nameof(ResetAccessCommand))]
		private bool isOwner;

		/// <summary>
		/// If the thing is online.
		/// </summary>
		[ObservableProperty]
		private bool isThingOnline;

		/// <summary>
		/// If the thing gives readings.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(ReadSensorCommand))]
		private bool isSensor;

		/// <summary>
		/// If the thing can be controlled.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(ControlActuatorCommand))]
		private bool isActuator;

		/// <summary>
		/// If the thing has other things behind it.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsChat))]
		private bool isConcentrator;

		/// <summary>
		/// If the thing is behind another thing.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsChat))]
		private bool isNodeInConcentrator;

		/// <summary>
		/// If the thing sends its readings by itself.
		/// </summary>
		[ObservableProperty]
		private bool supportsSensorEvents;

		/// <summary>
		/// The thing's state, in words.
		/// </summary>
		[ObservableProperty]
		private string statusText = string.Empty;

		/// <summary>
		/// The colour family of the state's chip.
		/// </summary>
		[ObservableProperty]
		private Tint statusTint = Tint.Grey;

		/// <summary>
		/// If the page shows readings.
		/// </summary>
		[ObservableProperty]
		private bool hasReadings;

		/// <summary>
		/// When the readings were read, in words.
		/// </summary>
		[ObservableProperty]
		private string updatedText = string.Empty;

		/// <summary>
		/// If the Access card lists answers.
		/// </summary>
		[ObservableProperty]
		private bool hasDecisions;

		/// <summary>
		/// The requests about the thing that wait for the user's answer, newest first.
		/// </summary>
		public ObservableCollection<MyThings.ThingRequestItem> Requests { get; } = [];

		/// <summary>
		/// If requests about the thing wait for the user's answer.
		/// </summary>
		[ObservableProperty]
		private bool hasRequests;

		/// <summary>
		/// How many chat messages from the thing are unread, as the chats count them. A muted chat counts none.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasUnreadChat))]
		[NotifyPropertyChangedFor(nameof(UnreadChatBadge))]
		[NotifyPropertyChangedFor(nameof(UnreadChatText))]
		private int unreadChatCount;

		/// <summary>
		/// If the Chat tile shows a badge with the unread messages.
		/// </summary>
		public bool HasUnreadChat => this.UnreadChatCount > 0;

		/// <summary>
		/// The badge's text: how many messages are unread.
		/// </summary>
		public string UnreadChatBadge => ThingRowRules.BadgeText(this.UnreadChatCount) ?? string.Empty;

		/// <summary>
		/// How many messages are unread, in words, as screen readers say it, or empty when none are.
		/// </summary>
		public string UnreadChatText => ThingRowRules.UnreadKey(this.UnreadChatCount) is string Key
			? ServiceRef.Localizer[Key, this.UnreadChatCount].Value
			: string.Empty;

		/// <summary>
		/// If the page reads the thing again now and then, while it is shown and the thing is online. The Readings card then
		/// says Live.
		/// </summary>
		[ObservableProperty]
		private bool isLive;

		/// <summary>
		/// If a request is running, so the tiles wait.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(ReadSensorCommand))]
		[NotifyCanExecuteChangedFor(nameof(ControlActuatorCommand))]
		[NotifyCanExecuteChangedFor(nameof(ChatCommand))]
		private bool isWorking;

		/// <summary>
		/// If the Chat tile shows: never for a thing with other things behind it, or a thing behind another thing.
		/// </summary>
		public bool ShowsChat => !this.IsConcentrator && !this.IsNodeInConcentrator;

		/// <summary>
		/// If the menu offers to add the thing to My things.
		/// </summary>
		public bool CanAdd => !this.InContacts;

		/// <summary>
		/// If the menu offers to remove the thing from My things. The user's own things are released instead.
		/// </summary>
		public bool CanRemove => this.InContacts && !this.IsOwner;

		#endregion

		/// <summary>
		/// Opens the thing's readings.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanReadSensor))]
		private async Task ReadSensorAsync()
		{
			if (this.thing is null)
				return;

			try
			{
				ViewThingNavigationArgs Args = new(this.thing, []);
				await ServiceRef.NavigationService.GoToAsync(nameof(ReadSensorPage), Args, BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertThingReadingsFailedTitle)]);
			}
		}

		private bool CanReadSensor => !this.IsWorking && this.IsConnected && this.IsSensor;

		/// <summary>
		/// Opens the thing's controls: asks the thing for its control form, and shows it on the form page, which sends only the
		/// values the user changes.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanControlActuator))]
		private async Task ControlActuatorAsync()
		{
			if (this.thing is null)
				return;

			string? FullJid = this.GetFullJid();
			if (string.IsNullOrEmpty(FullJid))
			{
				await ServiceRef.AlertService.ShowErrorAsync(ServiceRef.Localizer[nameof(AppResources.AlertThingControlsFailedTitle)],
					ServiceRef.Localizer[nameof(AppResources.ThingIsOffline), this.FriendlyName]);
				return;
			}

			this.IsWorking = true;
			try
			{
				ThingReference? Node = this.IsNodeInConcentrator
					? new ThingReference(this.thing.NodeId, this.thing.SourceId, this.thing.Partition)
					: null;
				ThingControlForm ThingControls = new(FullJid, Node, this.thing.FriendlyName, this.thing.BareJid);

				DataFormEventArgs? Response = await ThingControls.FetchAsync();
				if (Response is null)
				{
					await ServiceRef.AlertService.ShowExceptionAsync(new TimeoutException(),
						ServiceRef.Localizer[nameof(AppResources.AlertThingControlsFailedTitle)]);
					return;
				}

				if (Response.Ok && Response.Form is not null)
					await ThingControls.ShowAsync(Response.Form);
				else
				{
					await ServiceRef.AlertService.ShowExceptionAsync(
						Response.StanzaError ?? new Exception(ServiceRef.Localizer[nameof(AppResources.UnableToRespond)]),
						ServiceRef.Localizer[nameof(AppResources.AlertThingControlsFailedTitle)]);
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertThingControlsFailedTitle)]);
			}
			finally
			{
				this.IsWorking = false;
			}
		}

		private bool CanControlActuator => !this.IsWorking && this.IsConnected && this.IsActuator;

		/// <summary>
		/// Opens a chat with the thing.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanChat))]
		private async Task ChatAsync()
		{
			if (this.thing is null)
				return;

			try
			{
				ChatNavigationArgs Args = new(this.thing.LegalId, this.thing.BareJid, this.thing.FriendlyName);
				await ServiceRef.NavigationService.GoToAsync(nameof(ChatPage), Args, BackMethod.Inherited, this.thing.BareJid);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertThingChatFailedTitle)]);
			}
		}

		private bool CanChat => !this.IsWorking && this.IsConnected && this.ShowsChat;

		/// <summary>
		/// Shows the thing's code, which others can scan to find it.
		/// </summary>
		[RelayCommand]
		private async Task ShareAsync()
		{
			try
			{
				if (this.QrCodeBin is null)
					this.GenerateQrCode(this.Link);

				await this.OpenQrPopup(this.FriendlyName);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertThingShareFailedTitle)]);
			}
		}

		/// <summary>
		/// Opens the thing's menu, and does what the user chooses.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task MoreAsync()
		{
			bool Follows = this.FollowsPresence();
			ThingMenuChoice? Choice = await ThingMenuPopup.ShowAsync(this.FriendlyName, this.CanAdd, this.CanRemove, this.IsOwner,
				this.InContacts && !Follows, this.InContacts && Follows);

			switch (Choice)
			{
				case ThingMenuChoice.Add:
					await this.AddToListAsync();
					break;

				case ThingMenuChoice.Remove:
					await this.RemoveFromListAsync();
					break;

				case ThingMenuChoice.CopyLink:
					await this.CopyLinkAsync();
					break;

				case ThingMenuChoice.Release:
					await this.ReleaseAsync();
					break;

				case ThingMenuChoice.Follow:
					await this.FollowAsync();
					break;

				case ThingMenuChoice.Unfollow:
					await this.UnfollowAsync();
					break;
			}
		}

		/// <summary>
		/// Gets if the user sees when the thing is online: the thing lets the user see its presence.
		/// </summary>
		/// <returns>If the user sees its presence.</returns>
		private bool FollowsPresence()
		{
			if (this.thing is null)
				return false;

			try
			{
				RosterItem? Item = ServiceRef.XmppService.GetRosterItem(this.thing.BareJid);
				return Item is not null && (Item.State == SubscriptionState.To || Item.State == SubscriptionState.Both);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
			}
		}

		/// <summary>
		/// Asks the thing's owner again to let the user see when it is online.
		/// </summary>
		private async Task FollowAsync()
		{
			if (this.thing is null)
				return;

			try
			{
				await ServiceRef.XmppService.RequestPresenceSubscription(this.thing.BareJid);
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ARequestHasBeenSentToTheOwner)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertThingFollowFailedTitle)]);
			}
		}

		/// <summary>
		/// Stops seeing when the thing is online. The thing stays in My things, and the user can ask again.
		/// </summary>
		private async Task UnfollowAsync()
		{
			if (this.thing is null)
				return;

			try
			{
				ServiceRef.XmppService.RequestPresenceUnsubscription(this.thing.BareJid);

				lock (this.presences)
				{
					this.presences.Remove(this.thing.BareJid);
				}

				await this.CalcThingIsOnline();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertThingUnfollowFailedTitle)]);
			}
		}

		/// <summary>
		/// Opens a tag's link, or copies its value.
		/// </summary>
		/// <param name="Item">The tag's row.</param>
		[RelayCommand]
		private static Task OpenDetailAsync(ThingDetailItem? Item)
		{
			if (Item is null)
				return Task.CompletedTask;

			return ViewClaimThing.ViewClaimThingViewModel.LabelClicked(Item.Tag.Name, Item.Tag.Value, Item.Tag.LocalizedValue);
		}

		/// <summary>
		/// Resets the thing's access: the server forgets every answer given about it, so everyone must ask again. Asks the user
		/// to agree, and to confirm who they are.
		/// </summary>
		[RelayCommand(CanExecute = nameof(IsOwner))]
		private async Task ResetAccessAsync()
		{
			if (this.thing is null)
				return;

			if (!await this.CheckConnectedAsync())
				return;

			try
			{
				if (!await ServiceRef.AlertService.ConfirmAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertThingResetTitle), this.FriendlyName],
					ServiceRef.Localizer[nameof(AppResources.AlertThingResetBody)],
					ServiceRef.Localizer[nameof(AppResources.ThingAccessReset)]))
				{
					return;
				}

				string Details = ServiceRef.Localizer[nameof(AppResources.ThingAccessResetDetails), this.FriendlyName];
				if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.DeleteRules, true, Details))
					return;

				TaskCompletionSource<IqResultEventArgs> Done = new(TaskCreationOptions.RunContinuationsAsynchronously);

				Task Callback(object? Sender, IqResultEventArgs Args)
				{
					Done.TrySetResult(Args);
					return Task.CompletedTask;
				}

				ServiceRef.XmppService.DeleteDeviceRules(this.thing.RegistryJid, this.thing.BareJid, this.thing.NodeId, this.thing.SourceId,
					this.thing.Partition, Callback, null);

				Task Finished = await Task.WhenAny(Done.Task, Task.Delay(responseTimeout));
				if (Finished != Done.Task)
				{
					await ServiceRef.AlertService.ShowExceptionAsync(new TimeoutException(),
						ServiceRef.Localizer[nameof(AppResources.AlertThingResetFailedTitle)]);
					return;
				}

				IqResultEventArgs Response = await Done.Task;
				if (!Response.Ok)
				{
					await ServiceRef.AlertService.ShowExceptionAsync(
						Response.StanzaError ?? new Exception(ServiceRef.Localizer[nameof(AppResources.UnableToRespond)]),
						ServiceRef.Localizer[nameof(AppResources.AlertThingResetFailedTitle)]);
					return;
				}

				await ThingAccessDecision.DeleteClearedAsync(ThingAccessClearing.Reset, this.thing.BareJid, this.thing.NodeId, this.thing.SourceId,
					this.thing.Partition);
				await this.MarkRequestsAnsweredAsync(ThingAccessClearing.Reset);
				await this.LoadDecisionsAsync();
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ThingAccessResetDone)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertThingResetFailedTitle)]);
			}
		}

		/// <summary>
		/// Releases the user's own thing, so someone else can claim it. Asks the user to agree, and to confirm who they are.
		/// When the server refuses, the user is told why, and nothing changes on the phone, since the user still owns the thing.
		/// </summary>
		private async Task ReleaseAsync()
		{
			if (this.thing is null)
				return;

			if (!await this.CheckConnectedAsync())
				return;

			try
			{
				if (!await ServiceRef.AlertService.ConfirmAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertThingReleaseTitle), this.FriendlyName],
					ServiceRef.Localizer[nameof(AppResources.AlertThingReleaseBody)],
					ServiceRef.Localizer[nameof(AppResources.AlertThingReleaseAction)]))
				{
					return;
				}

				string Details = ServiceRef.Localizer[nameof(AppResources.ThingReleaseDetails), this.FriendlyName];
				if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.DisownThing, true, Details))
					return;

				// Not released, or not confirmed: the user may still own the thing, so nothing changes on the phone.
				string? FailureKey = await DisownAsync(this.thing);
				if (FailureKey is not null)
				{
					string TitleKey = FailureKey == nameof(AppResources.ThingReleaseNotConfirmed)
						? nameof(AppResources.AlertThingReleaseUnconfirmedTitle)
						: nameof(AppResources.AlertThingReleaseFailedTitle);

					await ServiceRef.AlertService.ShowErrorAsync(ServiceRef.Localizer[TitleKey, this.FriendlyName],
						ServiceRef.Localizer[FailureKey, this.FriendlyName]);
					return;
				}

				await ThingAccessDecision.DeleteClearedAsync(ThingAccessClearing.Release, this.thing.BareJid, this.thing.NodeId, this.thing.SourceId,
					this.thing.Partition);
				await this.MarkRequestsAnsweredAsync(ThingAccessClearing.Release);
				await this.ForgetMainValueAsync();

				if (!string.IsNullOrEmpty(this.thing.ObjectId))
				{
					await Database.Delete(this.thing);
					await Database.Provider.Flush();
					this.thing.ObjectId = null;
				}

				this.InContacts = false;

				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ThingReleased), this.FriendlyName]);
				await this.GoBack();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertThingReleaseFailedTitle), this.FriendlyName]);
			}
		}

		/// <summary>
		/// Asks the registry to release a thing. The server first asks the thing to accept, so the answer can take a while.
		/// </summary>
		/// <param name="Thing">The thing.</param>
		/// <returns>Null if the thing was released, or else the name of the text that says why not, with the thing as {0}.</returns>
		private static async Task<string?> DisownAsync(ContactInfo Thing)
		{
			string Registry = CaseInsensitiveString.IsNullOrEmpty(Thing.RegistryJid)
				? ServiceRef.TagProfile.RegistryJid ?? string.Empty
				: Thing.RegistryJid.Value;
			string Xml = ThingReleaseXml.Write(Thing.BareJid, Thing.NodeId, Thing.SourceId, Thing.Partition,
				ThingRegistryClient.NamespaceDiscoveryCurrent);

			try
			{
				Task<XmlElement> Sent = ServiceRef.XmppService.IqSetAsync(Registry, Xml);
				if (await Task.WhenAny(Sent, Task.Delay(releaseTimeout)) != Sent)
					return ThingReleaseXml.FailureKey(null);

				await Sent;
				return null;
			}
			catch (StanzaExceptionException Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return ThingReleaseXml.FailureKey(Ex.ErrorStanzaName);
			}
			catch (XmppException Ex)
			{
				// The request ended without the server's reason, so the release is not confirmed.
				ServiceRef.LogService.LogException(Ex);
				return ThingReleaseXml.FailureKey(null);
			}
		}

		/// <summary>
		/// Counts the unread chat messages from the thing, as the chats keep them, and shows the count on the Chat tile.
		/// </summary>
		/// <returns>A task that completes when the count is shown.</returns>
		private async Task UpdateUnreadChatAsync()
		{
			if (this.thing is null)
				return;

			try
			{
				Services.Chat.Conversation? Chat = await Services.Chat.ConversationStore.FindAsync(this.thing.BareJid);
				int Count = Chat is null || Chat.Muted ? 0 : Chat.UnreadCount;

				MainThread.BeginInvokeOnMainThread(() => this.UnreadChatCount = Count);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Counts the unread chat messages again when a chat changes.
		/// </summary>
		/// <param name="Sender">Unused.</param>
		/// <param name="Args">Unused.</param>
		private void ConversationStore_Changed(object? Sender, EventArgs Args)
		{
			_ = this.UpdateUnreadChatAsync();
		}

		/// <summary>
		/// Lists the waiting requests again when a record on the channel of the access requests comes, changes or goes.
		/// </summary>
		/// <param name="Sender">The notification service.</param>
		/// <param name="Args">The record.</param>
		/// <returns>A completed task; the list is loaded in the background.</returns>
		private Task NotificationService_OnNotificationAdded(object? Sender, Services.Notification.NotificationRecordEventArgs Args)
		{
			if (string.Equals(Args.Record.Channel, Constants.PushChannels.Provisioning, StringComparison.OrdinalIgnoreCase))
				_ = this.LoadRequestsAsync();

			return Task.CompletedTask;
		}

		/// <summary>
		/// Opens a request about the thing, as a tap on it in Needs you does.
		/// </summary>
		/// <param name="Item">The request.</param>
		[RelayCommand]
		private async Task OpenRequestAsync(MyThings.ThingRequestItem? Item)
		{
			if (Item is null)
				return;

			try
			{
				if (Item.LegacyEvent is not null)
					await Item.LegacyEvent.OpenAsync();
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
		/// Lists the requests about the thing that wait for the user's answer, when it is the user's own: about the thing or the
		/// node, and pushed requests about the thing, which do not say their node.
		/// </summary>
		private async Task LoadRequestsAsync()
		{
			if (this.thing is null || !this.IsOwner)
				return;

			try
			{
				string ThingJid = this.thing.BareJid;
				string NodeId = this.thing.NodeId ?? string.Empty;
				string SourceId = this.thing.SourceId ?? string.Empty;
				string Partition = this.thing.Partition ?? string.Empty;

				List<MyThings.ThingRequestItem> Found = await MyThings.MyThingsViewModel.LoadRequestsAsync(Request =>
					string.Equals(ThingAccessRequest.BareJidOf(Request.ThingJid), ThingJid, StringComparison.OrdinalIgnoreCase) &&
					(Request.IsPushCopy || (string.Equals(Request.NodeId, NodeId, StringComparison.Ordinal) &&
					string.Equals(Request.SourceId, SourceId, StringComparison.Ordinal) &&
					string.Equals(Request.Partition, Partition, StringComparison.Ordinal))));

				MainThread.BeginInvokeOnMainThread(() =>
				{
					this.Requests.Clear();

					foreach (MyThings.ThingRequestItem Item in Found)
						this.Requests.Add(Item);

					this.HasRequests = this.Requests.Count > 0;
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Tells the user that an action needs the app to be connected, when it is not.
		/// </summary>
		/// <returns>If the app is connected.</returns>
		private async Task<bool> CheckConnectedAsync()
		{
			if (this.IsConnected)
				return true;

			await ServiceRef.AlertService.ShowErrorAsync(ServiceRef.Localizer[nameof(AppResources.AlertThingNotConnectedTitle)],
				ServiceRef.Localizer[nameof(AppResources.ThingNeedsConnection)]);
			return false;
		}

		/// <summary>
		/// Marks the waiting requests the server forgot answered, after the thing's access was reset or it was released. The
		/// server no longer knows their keys, so they can't be answered, and those who asked must ask again.
		/// </summary>
		/// <param name="Clearing">What the user did.</param>
		private async Task MarkRequestsAnsweredAsync(ThingAccessClearing Clearing)
		{
			if (this.thing is null)
				return;

			try
			{
				await ThingAccessNotifications.MarkAnsweredForThingAsync(Clearing, this.thing.BareJid, this.thing.NodeId, this.thing.SourceId,
					this.thing.Partition);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Adds the thing to My things: keeps it, and asks its owner to let the user see when it is online.
		/// </summary>
		private async Task AddToListAsync()
		{
			if (this.thing is null)
				return;

			try
			{
				if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.AddToListOfThings))
					return;

				RosterItem? Item = ServiceRef.XmppService.GetRosterItem(this.thing.BareJid);
				if (Item is null || Item.State == SubscriptionState.None || Item.State == SubscriptionState.From)
				{
					await ServiceRef.XmppService.RequestPresenceSubscription(this.thing.BareJid);
					await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ARequestHasBeenSentToTheOwner)]);
				}

				if (string.IsNullOrEmpty(this.thing.ObjectId))
					await Database.Insert(this.thing);

				this.InContacts = true;
				await this.CalcThingIsOnline();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertThingAddFailedTitle)]);
			}
		}

		/// <summary>
		/// Removes the thing from My things, and stops following it.
		/// </summary>
		private async Task RemoveFromListAsync()
		{
			if (this.thing is null || !this.InContacts)
				return;

			try
			{
				if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.RemoveFromListOfThings))
					return;

				if (!string.IsNullOrEmpty(this.thing.ObjectId))
				{
					await Database.Delete(this.thing);
					this.thing.ObjectId = null;
				}

				ServiceRef.XmppService.RequestPresenceUnsubscription(this.thing.BareJid);

				if (ServiceRef.XmppService.GetRosterItem(this.thing.BareJid) is not null)
					ServiceRef.XmppService.RemoveRosterItem(this.thing.BareJid);

				await this.ForgetMainValueAsync();

				this.InContacts = false;
				await this.GoBack();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertThingRemoveFailedTitle)]);
			}
		}

		/// <summary>
		/// Copies the thing's link.
		/// </summary>
		private async Task CopyLinkAsync()
		{
			try
			{
				await Clipboard.SetTextAsync(this.Link);
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ContactCopied)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertThingCopyLinkFailedTitle)]);
			}
		}

		/// <summary>
		/// Lists the answers given on this phone about the thing, when it is the user's own.
		/// </summary>
		private async Task LoadDecisionsAsync()
		{
			if (this.thing is null || !this.IsOwner)
				return;

			try
			{
				IReadOnlyList<ThingAccessDecision> Found = await ThingAccessDecision.FindAsync(this.thing.BareJid, this.thing.NodeId,
					this.thing.SourceId, this.thing.Partition);

				MainThread.BeginInvokeOnMainThread(() =>
				{
					this.Decisions.Clear();

					foreach (ThingAccessDecision Decision in Found)
						this.Decisions.Add(new ThingDecisionItem(Decision, this.Decisions.Count > 0));

					this.HasDecisions = this.Decisions.Count > 0;
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Asks the thing for its latest values, once, when it is a sensor and online, and shows the first few. The live refresh
		/// reads it again later.
		/// </summary>
		private async Task ReadLatestAsync()
		{
			if (this.readoutStarted || this.thing is null || !this.IsSensor || !this.IsConnected)
				return;

			if (await this.StartReadoutAsync())
				this.readoutStarted = true;
		}

		/// <summary>
		/// Asks the thing for its current values, unless a readout is running.
		/// </summary>
		/// <returns>If a readout was started.</returns>
		private async Task<bool> StartReadoutAsync()
		{
			if (this.thing is null || !this.IsSensor || !this.IsConnected || this.readout is not null)
				return false;

			string? FullJid = this.GetFullJid();
			if (string.IsNullOrEmpty(FullJid))
				return false;

			try
			{
				SensorDataClientRequest Request = this.IsNodeInConcentrator
					? await ServiceRef.XmppService.RequestSensorReadout(FullJid,
						[new ThingReference(this.thing.NodeId, this.thing.SourceId, this.thing.Partition)], FieldType.Momentary)
					: await ServiceRef.XmppService.RequestSensorReadout(FullJid, FieldType.Momentary);

				this.readout = Request;
				Request.OnFieldsReceived += this.Readout_OnFieldsReceived;
				Request.OnStateChanged += this.Readout_OnStateChanged;
				return true;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
			}
		}

		private Task Readout_OnFieldsReceived(object? Sender, IEnumerable<Waher.Things.SensorData.Field> NewFields)
		{
			List<Waher.Things.SensorData.Field> Fields = [.. NewFields];

			MainThread.BeginInvokeOnMainThread(() =>
			{
				foreach (Waher.Things.SensorData.Field Field in Fields)
				{
					int i = IndexOfReading(this.Readings, Field.Name);

					if (i >= 0)
						this.Readings[i] = new ThingReadingItem(Field.Name, Field.ValueString, (int)Field.QoS, i > 0);
					else if (this.Readings.Count < maxReadings)
						this.Readings.Add(new ThingReadingItem(Field.Name, Field.ValueString, (int)Field.QoS, this.Readings.Count > 0));
				}

				this.HasReadings = this.Readings.Count > 0;
				this.UpdatedText = ServiceRef.Localizer[nameof(AppResources.ThingUpdatedAt),
					DateTime.Now.ToString("t", LocalizationManager.Current.CurrentCulture)];

				if (this.Readings.Count > 0)
					_ = this.SaveMainValueAsync(this.Readings[0].Value);
			});

			return Task.CompletedTask;
		}

		/// <summary>
		/// Finds a reading by its name.
		/// </summary>
		/// <param name="Readings">The readings shown.</param>
		/// <param name="Name">The reading's name.</param>
		/// <returns>Its place, or -1 if it is not shown.</returns>
		private static int IndexOfReading(ObservableCollection<ThingReadingItem> Readings, string Name)
		{
			for (int i = 0; i < Readings.Count; i++)
			{
				if (string.Equals(Readings[i].Name, Name, StringComparison.Ordinal))
					return i;
			}

			return -1;
		}

		/// <summary>
		/// Forgets the thing's main value, when it is released or removed from My things, so nothing about it is kept.
		/// </summary>
		/// <returns>A task that completes when the value is forgotten.</returns>
		private async Task ForgetMainValueAsync()
		{
			if (this.thing is null)
				return;

			this.savedMainValue = null;

			try
			{
				await ThingLastValue.DeleteAsync(this.thing.ThingNotificationCategoryKey);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Keeps the thing's main value, the first reading shown, so My things can show it without reading the thing. Only a
		/// thing in My things keeps one.
		/// </summary>
		/// <param name="Value">The value.</param>
		/// <returns>A task that completes when the value is kept.</returns>
		private async Task SaveMainValueAsync(string Value)
		{
			if (this.thing is null || !this.InContacts || string.IsNullOrWhiteSpace(Value) ||
				string.Equals(Value, this.savedMainValue, StringComparison.Ordinal))
			{
				return;
			}

			this.savedMainValue = Value;

			try
			{
				await ThingLastValue.SaveAsync(this.thing.ThingNotificationCategoryKey, Value);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		private Task Readout_OnStateChanged(object? Sender, SensorDataReadoutState NewState)
		{
			if (NewState is SensorDataReadoutState.Done or SensorDataReadoutState.Failure or SensorDataReadoutState.Cancelled)
			{
				if (Sender is SensorDataClientRequest Request)
				{
					Request.OnFieldsReceived -= this.Readout_OnFieldsReceived;
					Request.OnStateChanged -= this.Readout_OnStateChanged;

					if (ReferenceEquals(Request, this.readout))
						this.readout = null;
				}
				else
					this.readout = null;
			}

			return Task.CompletedTask;
		}

		/// <summary>
		/// Starts or stops reading the thing again now and then: only while the page is shown, the app is in front and
		/// connected, and the thing is an online sensor. Runs on the main thread.
		/// </summary>
		private void UpdateLiveRefresh()
		{
			if (this.isShown && this.window is not null && this.IsSensor && this.IsThingOnline && this.IsConnected)
				this.StartLiveRefresh();
			else
				this.StopLiveRefresh();
		}

		/// <summary>
		/// Starts reading the thing again now and then, unless it already does.
		/// </summary>
		private void StartLiveRefresh()
		{
			if (this.liveRefresh is not null)
				return;

			CancellationTokenSource Cancel = new();
			this.liveRefresh = Cancel;
			this.IsLive = true;

			_ = this.RefreshLiveAsync(Cancel.Token);
		}

		/// <summary>
		/// Stops reading the thing again.
		/// </summary>
		private void StopLiveRefresh()
		{
			CancellationTokenSource? Cancel = this.liveRefresh;
			this.liveRefresh = null;

			if (Cancel is not null)
			{
				Cancel.Cancel();
				Cancel.Dispose();
			}

			if (MainThread.IsMainThread)
				this.IsLive = false;
			else
				MainThread.BeginInvokeOnMainThread(() => this.IsLive = false);
		}

		/// <summary>
		/// Reads the thing again every <see cref="liveInterval"/>, until stopped.
		/// </summary>
		/// <param name="Cancel">Stops the refresh.</param>
		/// <returns>A task that completes when the refresh stops.</returns>
		private async Task RefreshLiveAsync(CancellationToken Cancel)
		{
			try
			{
				while (!Cancel.IsCancellationRequested)
				{
					await Task.Delay(liveInterval, Cancel);
					await this.StartReadoutAsync();
				}
			}
			catch (OperationCanceledException)
			{
				// The page left, the app went to the background, or the thing went offline.
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Stops listening to the window's state.
		/// </summary>
		private void ForgetWindow()
		{
			if (this.window is null)
				return;

			this.window.Stopped -= this.Window_Stopped;
			this.window.Resumed -= this.Window_Resumed;
			this.window = null;
		}

		/// <summary>
		/// Stops the live refresh when the app goes to the background.
		/// </summary>
		/// <param name="Sender">The window.</param>
		/// <param name="Args">Unused.</param>
		private void Window_Stopped(object? Sender, EventArgs Args)
		{
			this.StopLiveRefresh();
		}

		/// <summary>
		/// Starts the live refresh again when the app comes back, if the page is shown.
		/// </summary>
		/// <param name="Sender">The window.</param>
		/// <param name="Args">Unused.</param>
		private void Window_Resumed(object? Sender, EventArgs Args)
		{
			MainThread.BeginInvokeOnMainThread(this.UpdateLiveRefresh);
		}

		/// <summary>
		/// Stops asking the thing for its values, if it still answers.
		/// </summary>
		private async Task CancelReadoutAsync()
		{
			SensorDataClientRequest? Request = this.readout;
			this.readout = null;

			if (Request is null)
				return;

			try
			{
				Request.OnFieldsReceived -= this.Readout_OnFieldsReceived;
				Request.OnStateChanged -= this.Readout_OnStateChanged;

				if (Request.State is SensorDataReadoutState.Receiving or SensorDataReadoutState.Accepted or
					SensorDataReadoutState.Requested or SensorDataReadoutState.Started)
				{
					await Request.Cancel();
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Finds out what the thing can do, when the app does not know yet: give readings, be controlled, or have other things
		/// behind it.
		/// </summary>
		private async Task CheckCapabilities()
		{
			if (this.InContacts &&
				this.thing is not null &&
				(!this.thing.IsSensor.HasValue ||
				!this.thing.IsActuator.HasValue ||
				!this.thing.IsConcentrator.HasValue ||
				!this.thing.SupportsSensorEvents.HasValue))
			{
				string? FullJid = this.GetFullJid();

				if (!string.IsNullOrEmpty(FullJid))
				{
					try
					{
						ServiceDiscoveryEventArgs Discovery = await ServiceRef.XmppService.SendServiceDiscoveryRequest(FullJid);
						if (!this.InContacts)
							return;

						this.thing.IsSensor = Discovery.HasAnyFeature(SensorClient.NamespacesSensorData);
						this.thing.SupportsSensorEvents = Discovery.HasAnyFeature(SensorClient.NamespacesSensorEvents);
						this.thing.IsActuator = Discovery.HasAnyFeature(ControlClient.NamespacesControl);
						this.thing.IsConcentrator = Discovery.HasAnyFeature(ConcentratorServer.NamespacesConcentrator);

						if (this.InContacts && !string.IsNullOrEmpty(this.thing.ObjectId))
							await Database.Update(this.thing);

						MainThread.BeginInvokeOnMainThread(() =>
						{
							this.IsSensor = this.thing.IsSensor ?? false;
							this.IsActuator = this.thing.IsActuator ?? false;
							this.IsConcentrator = this.thing.IsConcentrator ?? false;
							this.SupportsSensorEvents = this.thing.SupportsSensorEvents ?? false;
						});
					}
					catch (Exception Ex)
					{
						ServiceRef.LogService.LogException(Ex);
					}
				}
			}
		}

		/// <summary>
		/// Works out whether the thing is online, shows its state, and when it is, finds out what it can do and reads it.
		/// </summary>
		private async Task CalcThingIsOnline()
		{
			if (this.thing is null)
			{
				MainThread.BeginInvokeOnMainThread(() => this.IsThingOnline = false);
				return;
			}

			try
			{
				ThingStatus Status = ThingPresence.StatusOf(this.thing.BareJid);
				bool Online = this.IsOnline(this.thing.BareJid);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.IsThingOnline = Online;
					this.StatusText = ServiceRef.Localizer[ThingStatusRules.TextKey(Online ? ThingStatus.Online : Status)];
					this.StatusTint = ThingStatusRules.TintOf(Online ? ThingStatus.Online : Status);
					this.UpdateLiveRefresh();
				});

				if (Online)
				{
					await this.CheckCapabilities();
					await this.ReadLatestAsync();
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Gets if the thing is online, from its latest presence or its entry in the app's contacts.
		/// </summary>
		/// <param name="BareJid">The thing's address.</param>
		/// <returns>If it is online.</returns>
		private bool IsOnline(string BareJid)
		{
			lock (this.presences)
			{
				if (this.presences.TryGetValue(BareJid, out PresenceEventArgs? Presence))
					return Presence.IsOnline;
			}

			try
			{
				RosterItem? Item = ServiceRef.XmppService?.GetRosterItem(BareJid);
				if (Item is not null && Item.HasLastPresence)
					return Item.LastPresence.IsOnline;
			}
			catch (Exception)
			{
				// The app can't tell, so the thing counts as offline.
			}

			return false;
		}

		/// <summary>
		/// Gets the full address the thing is online at.
		/// </summary>
		/// <returns>The full address, or null if the thing is not online.</returns>
		private string? GetFullJid()
		{
			if (this.thing is null)
				return null;

			lock (this.presences)
			{
				if (this.presences.TryGetValue(this.thing.BareJid, out PresenceEventArgs? Presence))
					return Presence.IsOnline ? Presence.From : null;
			}

			return ThingPresence.FullJidOf(this.thing.BareJid);
		}

		/// <inheritdoc/>
		protected override void OnPropertyChanged(PropertyChangedEventArgs e)
		{
			base.OnPropertyChanged(e);

			switch (e.PropertyName)
			{
				case nameof(this.IsConnected):
					this.ReadSensorCommand.NotifyCanExecuteChanged();
					this.ControlActuatorCommand.NotifyCanExecuteChanged();
					this.ChatCommand.NotifyCanExecuteChanged();
					this.UpdateLiveRefresh();
					break;

				case nameof(this.IsSensor):
					this.UpdateLiveRefresh();
					break;

				case nameof(this.ShowsChat):
					this.ChatCommand.NotifyCanExecuteChanged();
					break;
			}
		}

		private async Task Xmpp_OnPresence(object? Sender, PresenceEventArgs Args)
		{
			switch (Args.Type)
			{
				case PresenceType.Available:
					lock (this.presences)
					{
						this.presences[Args.FromBareJID] = Args;
					}

					if (this.thing is not null && !this.InContacts &&
						string.Equals(Args.FromBareJID, this.thing.BareJid, StringComparison.OrdinalIgnoreCase))
					{
						if (string.IsNullOrEmpty(this.thing.ObjectId))
							await Database.Insert(this.thing);

						MainThread.BeginInvokeOnMainThread(() => this.InContacts = true);
					}

					await this.CalcThingIsOnline();
					break;

				case PresenceType.Unavailable:
					lock (this.presences)
					{
						this.presences.Remove(Args.FromBareJID);
					}
					await this.CalcThingIsOnline();
					break;
			}
		}

		private void TagProfile_Changed(object? Sender, PropertyChangedEventArgs Args)
		{
			MainThread.BeginInvokeOnMainThread(async () => await this.CalcThingIsOnline());
		}

		private Task Xmpp_OnRosterItemRemoved(object? Sender, RosterItem Item)
		{
			lock (this.presences)
			{
				this.presences.Remove(Item.BareJid);
			}
			MainThread.BeginInvokeOnMainThread(async () => await this.CalcThingIsOnline());
			return Task.CompletedTask;
		}

		private Task Xmpp_OnRosterItemChanged(object? Sender, RosterItem Item)
		{
			MainThread.BeginInvokeOnMainThread(async () => await this.CalcThingIsOnline());
			return Task.CompletedTask;
		}

		#region ILinkableView

		/// <summary>
		/// If the current view is linkable.
		/// </summary>
		public override bool IsLinkable => true;

		/// <summary>
		/// If App links should be encoded with the link.
		/// </summary>
		public override bool EncodeAppLinks => true;

		/// <summary>
		/// Link to the current view
		/// </summary>
		public override string Link
		{
			get
			{
				StringBuilder sb = new();
				bool HasJid = false;
				bool HasSourceId = false;
				bool HasPartition = false;
				bool HasNodeId = false;
				bool HasRegistry = false;

				sb.Append("iotdisco:");

				if (this.thing is not null)
				{
					if (this.thing.MetaData is not null)
					{
						foreach (Property P in this.thing.MetaData)
						{
							switch (P.Name.ToUpper(CultureInfo.InvariantCulture))
							{
								case Constants.XmppProperties.Altitude:
								case Constants.XmppProperties.Latitude:
								case Constants.XmppProperties.Longitude:
								case Constants.XmppProperties.Version:
									sb.Append('#');
									break;

								case Constants.XmppProperties.Jid:
									HasJid = true;
									break;

								case Constants.XmppProperties.SourceId:
									HasSourceId = true;
									break;

								case Constants.XmppProperties.Partition:
									HasPartition = true;
									break;

								case Constants.XmppProperties.NodeId:
									HasNodeId = true;
									break;

								case Constants.XmppProperties.Registry:
									HasRegistry = true;
									break;
							}

							sb.Append(Uri.EscapeDataString(P.Name));
							sb.Append('=');
							sb.Append(Uri.EscapeDataString(P.Value));
							sb.Append(';');
						}
					}

					if (!HasJid)
					{
						sb.Append("JID=");
						sb.Append(Uri.EscapeDataString(this.thing.BareJid));
					}

					if (!HasSourceId && !string.IsNullOrEmpty(this.thing.SourceId))
					{
						sb.Append(";SID=");
						sb.Append(Uri.EscapeDataString(this.thing.SourceId));
					}

					if (!HasPartition && !string.IsNullOrEmpty(this.thing.Partition))
					{
						sb.Append(";PT=");
						sb.Append(Uri.EscapeDataString(this.thing.Partition));
					}

					if (!HasNodeId && !string.IsNullOrEmpty(this.thing.NodeId))
					{
						sb.Append(";NID=");
						sb.Append(Uri.EscapeDataString(this.thing.NodeId));
					}

					if (!HasRegistry && !string.IsNullOrEmpty(this.thing.RegistryJid))
					{
						sb.Append(";R=");
						sb.Append(Uri.EscapeDataString(this.thing.RegistryJid));
					}
				}

				return sb.ToString();
			}
		}

		/// <summary>
		/// Title of the current view
		/// </summary>
		public override Task<string> Title => Task.FromResult(this.thing?.FriendlyName ?? string.Empty);

		/// <summary>
		/// If linkable view has media associated with link.
		/// </summary>
		public override bool HasMedia => false;

		/// <summary>
		/// Encoded media, if available.
		/// </summary>
		public override byte[]? Media => null;

		/// <summary>
		/// Content-Type of associated media.
		/// </summary>
		public override string? MediaContentType => null;

		#endregion
	}
}
