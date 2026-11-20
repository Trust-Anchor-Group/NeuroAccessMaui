using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Xml;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.Notification.Things;
using Waher.Events;
using Waher.Networking.XMPP.Events;
using Waher.Networking.XMPP.Provisioning;
using Waher.Networking.XMPP.StanzaErrors;
using Waher.Things;
using Waher.Things.SensorData;
using Contact = NeuroAccessMaui.Services.Contacts.Contact;

namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// View model for the page where the owner of a thing answers someone who asks to connect to it, read it or control it.
	/// The user chooses what is allowed and who the answer applies to. Allowing asks for the PIN or fingerprint once; saying
	/// no does not, since nothing is shared. The answer marks the request's notifications answered, so it leaves Needs you, also
	/// when the server says the request no longer waits. A push copy of a request to read or control can't be answered, since
	/// it does not say the node or what is asked; the page waits for the message copy and then shows the whole question.
	/// </summary>
	public partial class ThingAccessViewModel : XmppViewModel
	{
		/// <summary>
		/// Why the user confirms who they are when allowing.
		/// </summary>
		private const AuthenticationPurpose allowPurpose = AuthenticationPurpose.AnswerThingAccess;

		private static readonly TimeSpan answerTimeout = TimeSpan.FromSeconds(30);

		private readonly IAuthenticationService authenticationService = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
		private readonly INotificationServiceV2 notificationService = ServiceRef.Provider.GetRequiredService<INotificationServiceV2>();
		private readonly DateTime? askedAt;
		private readonly ProvisioningNotificationEvent? legacyEvent;
		private readonly string[]? availableNames;
		private ThingAccessRequest? request;
		private IReadOnlyList<string> offeredNames = [];
		private bool watchesArrival;

		/// <summary>
		/// Creates the view model for an access request.
		/// </summary>
		/// <param name="Args">Navigation arguments.</param>
		public ThingAccessViewModel(ThingAccessNavigationArgs? Args)
		{
			this.request = Args?.Request;
			this.askedAt = Args?.AskedAt;
			this.legacyEvent = Args?.LegacyEvent;
			this.availableNames = Args?.AvailableNames;

			ThingAccessKind Kind = this.request?.Kind ?? ThingAccessKind.Connect;
			this.IsRead = this.request is not null && Kind == ThingAccessKind.Read;
			this.IsControl = this.request is not null && Kind == ThingAccessKind.Control;
			this.IsConnect = this.request is not null && Kind == ThingAccessKind.Connect;
			this.HasRequest = this.request is not null;
			this.IsArriving = this.request is not null && !this.request.CanBeAnswered;
			this.IsLoadingNames = (this.IsRead || this.IsControl) && !this.IsArriving;
			this.AllNamesText = ServiceRef.Localizer[this.IsControl ? nameof(AppResources.ThingAccessAllSettings) : nameof(AppResources.ThingAccessAllValues)];
			this.FutureNamesText = ServiceRef.Localizer[this.IsControl ? nameof(AppResources.ThingAccessAllSettingsLater) : nameof(AppResources.ThingAccessAllValuesLater)];

			if (this.request is not null && !this.IsArriving)
				this.FillTypes(this.request);
		}

		#region Properties

		/// <summary>
		/// The kinds of values the user can allow, when someone asks to read.
		/// </summary>
		public ObservableCollection<ThingTypeChoice> Types { get; } = [];

		/// <summary>
		/// The values or settings the user can allow, by name, when the request or the thing names them.
		/// </summary>
		public ObservableCollection<ThingNameChoice> Names { get; } = [];

		/// <summary>
		/// Who the answer can apply to.
		/// </summary>
		public ObservableCollection<ThingScopeChoice> Scopes { get; } = [];

		/// <summary>
		/// If there is a request to answer.
		/// </summary>
		[ObservableProperty]
		private bool hasRequest;

		/// <summary>
		/// If someone asks to connect.
		/// </summary>
		[ObservableProperty]
		private bool isConnect;

		/// <summary>
		/// If someone asks to read.
		/// </summary>
		[ObservableProperty]
		private bool isRead;

		/// <summary>
		/// If someone asks to control.
		/// </summary>
		[ObservableProperty]
		private bool isControl;

		/// <summary>
		/// The name of the one who asks.
		/// </summary>
		[ObservableProperty]
		private string remoteName = string.Empty;

		/// <summary>
		/// A stable key for the colour of the avatar of the one who asks: their address.
		/// </summary>
		[ObservableProperty]
		private string remoteColorKey = string.Empty;

		/// <summary>
		/// The name of the thing asked about.
		/// </summary>
		[ObservableProperty]
		private string thingName = string.Empty;

		/// <summary>
		/// The page's heading: who asks, what, and about which thing.
		/// </summary>
		[ObservableProperty]
		private string heading = string.Empty;

		/// <summary>
		/// What allowing a request to connect lets them do.
		/// </summary>
		[ObservableProperty]
		private string connectHint = string.Empty;

		/// <summary>
		/// If the one who asks is a contact with a verified ID.
		/// </summary>
		[ObservableProperty]
		private bool isVerified;

		/// <summary>
		/// When the request was made, in words, or empty when it is not known.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasAskedText))]
		private string askedText = string.Empty;

		/// <summary>
		/// If the page says when the request was made.
		/// </summary>
		public bool HasAskedText => !string.IsNullOrEmpty(this.AskedText);

		/// <summary>
		/// If the page holds only the push that told about a request to read or control, and waits for the rest of it: the node
		/// and what is asked. It can't be answered meanwhile.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsReadChoices))]
		[NotifyPropertyChangedFor(nameof(ShowsControlChoices))]
		[NotifyPropertyChangedFor(nameof(ShowsAllNames))]
		[NotifyPropertyChangedFor(nameof(ShowsFutureNames))]
		[NotifyCanExecuteChangedFor(nameof(AllowCommand))]
		[NotifyCanExecuteChangedFor(nameof(DenyCommand))]
		private bool isArriving;

		/// <summary>
		/// If the names of the one who asks and of the thing are known, so the page and the PIN sheet can say who gets what.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(AllowCommand))]
		[NotifyCanExecuteChangedFor(nameof(DenyCommand))]
		private bool isReady;

		/// <summary>
		/// If the page shows the kinds of values to choose among, for a request to read whose question has come.
		/// </summary>
		public bool ShowsReadChoices => this.IsRead && !this.IsArriving;

		/// <summary>
		/// If the page shows the settings to choose among, for a request to control whose question has come.
		/// </summary>
		public bool ShowsControlChoices => this.IsControl && !this.IsArriving;

		/// <summary>
		/// If there are kinds of values to choose among.
		/// </summary>
		[ObservableProperty]
		private bool hasTypes;

		/// <summary>
		/// If there are names to choose among.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsAllNames))]
		[NotifyPropertyChangedFor(nameof(ShowsFutureNames))]
		private bool hasNames;

		/// <summary>
		/// If the names of the thing's values or settings are being asked for. The user can't allow meanwhile, since the
		/// answer could then allow more than the user saw.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsAllNames))]
		[NotifyPropertyChangedFor(nameof(ShowsFutureNames))]
		[NotifyCanExecuteChangedFor(nameof(AllowCommand))]
		private bool isLoadingNames;

		/// <summary>
		/// What an answer covers when no names are known: all the thing's values, or all its settings.
		/// </summary>
		public string AllNamesText { get; }

		/// <summary>
		/// If the page says an answer covers all values or settings, because the thing's names are not known.
		/// </summary>
		public bool ShowsAllNames => (this.IsRead || this.IsControl) && !this.IsArriving && !this.IsLoadingNames && !this.HasNames;

		/// <summary>
		/// What allowing every name of a request for all of them covers: also the values or settings the thing adds later.
		/// </summary>
		public string FutureNamesText { get; }

		/// <summary>
		/// If the page says that the answer also covers values or settings the thing adds later: the request asked for all of
		/// them, and every name listed is on, so the answer allows all, not only those listed.
		/// </summary>
		public bool ShowsFutureNames => (this.IsRead || this.IsControl) && !this.IsArriving && !this.IsLoadingNames && this.HasNames &&
			this.request is not null && AskedNamesOf(this.request) is null && this.Names.All(Choice => Choice.IsChosen);

		/// <summary>
		/// If an answer is being sent. The page can't be left meanwhile.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(AllowCommand))]
		[NotifyCanExecuteChangedFor(nameof(DenyCommand))]
		[NotifyCanExecuteChangedFor(nameof(LaterCommand))]
		private bool isAnswering;

		/// <summary>
		/// If the user can answer: there is a request that holds what an answer needs, the page knows whom and what it is about,
		/// the app is connected, and no answer is being sent.
		/// </summary>
		public bool CanAnswer => this.request is not null && this.request.CanBeAnswered && this.IsReady && this.IsConnected && !this.IsAnswering;

		/// <summary>
		/// If the user can allow: they can answer, and they allow something.
		/// </summary>
		public bool CanAllow => this.CanAnswer && this.request is not null &&
			ThingAccessRules.CanAllow(this.request.Kind, this.ChosenTypes, this.IsLoadingNames, AskedNamesOf(this.request) is not null,
				this.offeredNames.Count, this.ChosenNames.Count());

		/// <summary>
		/// If the page can be left: not while an answer is being sent.
		/// </summary>
		public bool CanLeave => !this.IsAnswering;

		/// <summary>
		/// If the page says the user can answer once the app is connected.
		/// </summary>
		public bool ShowsOffline => this.request is not null && !this.IsConnected;

		/// <summary>
		/// The kinds of values chosen.
		/// </summary>
		private ThingReadingTypes ChosenTypes => ThingAccessRules.Combine(this.Types.Where(Choice => Choice.IsChosen).Select(Choice => Choice.Type));

		/// <summary>
		/// The names chosen.
		/// </summary>
		private IEnumerable<string> ChosenNames => this.Names.Where(Choice => Choice.IsChosen).Select(Choice => Choice.Name);

		/// <summary>
		/// Who the answer applies to.
		/// </summary>
		private ThingAccessScope ChosenScope => this.Scopes.FirstOrDefault(Choice => Choice.IsChosen)?.Scope ?? ThingAccessScope.Caller;

		#endregion

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			if (this.request is null)
				return;

			try
			{
				if (this.request.IsPushCopy)
				{
					this.notificationService.OnNotificationAdded += this.NotificationService_OnNotificationAdded;
					this.watchesArrival = true;

					ThingAccessRequest? MessageCopy = await ThingAccessNotifications.FindMessageCopyAsync(this.request);
					if (MessageCopy is not null)
						await MainThread.InvokeOnMainThreadAsync(() => this.UseMessageCopy(MessageCopy));
				}

				ThingAccessRequest Request = this.request;
				await this.ShowRequestAsync(Request);

				if (Request.Kind != ThingAccessKind.Connect && Request.CanBeAnswered && ReferenceEquals(Request, this.request))
					await this.LoadNamesAsync(Request);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				MainThread.BeginInvokeOnMainThread(() => this.IsLoadingNames = false);
			}
		}

		/// <summary>
		/// Shows whom and what a request is about: who asks, the thing, when, and who the answer can apply to. Then the user can
		/// answer. Nothing is shown when the page has switched to another copy of the request meanwhile, since that copy is shown
		/// in turn.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <returns>A task that completes when the request is shown.</returns>
		private async Task ShowRequestAsync(ThingAccessRequest Request)
		{
			string Remote = await ThingAccessNotifications.RemoteNameAsync(Request);
			string Thing = await ThingAccessNotifications.ThingNameAsync(Request);
			string RemoteBareJid = ThingAccessRequest.BareJidOf(Request.RemoteJid);
			Contact? Card = await ContactStore.FindByChatAddressAsync(RemoteBareJid);
			DateTime? AskedAt = this.askedAt ?? await ThingAccessNotifications.FindAskedAtAsync(Request);

			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				if (!ReferenceEquals(Request, this.request))
					return;

				ThingAccessScope Chosen = this.ChosenScope;

				this.RemoteName = Remote;
				this.RemoteColorKey = RemoteBareJid;
				this.ThingName = Thing;
				this.IsVerified = Card?.IsVerified ?? false;
				this.Heading = ServiceRef.Localizer[ThingAccessTexts.HeadingKey(Request.Kind), Remote, Thing];
				this.ConnectHint = ServiceRef.Localizer[nameof(AppResources.ThingAccessConnectHint), Thing];
				this.AskedText = AskedAt.HasValue ? DescribeAskedAt(AskedAt.Value) : string.Empty;
				this.HasTypes = this.Types.Count > 0;

				this.Scopes.Clear();
				foreach (ThingAccessScope Scope in ThingAccessRules.ScopesFor(Request.Kind, Request.RemoteJid))
					this.Scopes.Add(new ThingScopeChoice(Scope, DescribeScope(Scope, Remote, Request.RemoteJid), Scope == Chosen));

				if (!this.Scopes.Any(Choice => Choice.IsChosen) && this.Scopes.Count > 0)
					this.Scopes[0].IsChosen = true;

				this.IsReady = true;
			});
		}

		/// <inheritdoc/>
		/// <remarks>
		/// Going back is ignored while an answer is being sent, which goes back itself when it is done.
		/// </remarks>
		public override async Task GoBack()
		{
			if (this.IsAnswering)
				return;

			await base.GoBack();
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			if (this.watchesArrival)
			{
				this.notificationService.OnNotificationAdded -= this.NotificationService_OnNotificationAdded;
				this.watchesArrival = false;
			}

			foreach (ThingNameChoice Choice in this.Names)
				Choice.PropertyChanged -= this.Choice_PropertyChanged;

			await base.OnDisposeAsync();
		}

		/// <inheritdoc/>
		protected override void OnPropertyChanged(PropertyChangedEventArgs e)
		{
			base.OnPropertyChanged(e);

			if (e.PropertyName == nameof(this.IsConnected))
			{
				this.AllowCommand.NotifyCanExecuteChanged();
				this.DenyCommand.NotifyCanExecuteChanged();
				this.OnPropertyChanged(nameof(this.ShowsOffline));
			}
		}

		/// <summary>
		/// Turns a kind of value on or off.
		/// </summary>
		/// <param name="Choice">The kind of value.</param>
		[RelayCommand]
		private void ToggleType(ThingTypeChoice? Choice)
		{
			if (Choice is null)
				return;

			Choice.IsChosen = !Choice.IsChosen;
			this.AllowCommand.NotifyCanExecuteChanged();
		}

		/// <summary>
		/// Chooses who the answer applies to.
		/// </summary>
		/// <param name="Choice">The choice.</param>
		[RelayCommand]
		private void SelectScope(ThingScopeChoice? Choice)
		{
			if (Choice is null)
				return;

			foreach (ThingScopeChoice Scope in this.Scopes)
				Scope.IsChosen = ReferenceEquals(Scope, Choice);
		}

		/// <summary>
		/// Allows what the user chose, once they have confirmed who they are.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanAllow))]
		private async Task AllowAsync()
		{
			if (this.request is null)
				return;

			if (!await this.authenticationService.AuthenticateUserAsync(allowPurpose, true, this.DescribeAllow(this.request)))
				return;

			await this.AnswerAsync(this.request, true);
		}

		/// <summary>
		/// Says no. Nothing is shared and the user's keys are not used, so no PIN is asked for.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanAnswer))]
		private async Task DenyAsync()
		{
			if (this.request is null)
				return;

			await this.AnswerAsync(this.request, false);
		}

		/// <summary>
		/// Leaves the request for later. It stays under Needs you.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanLeave))]
		private Task LaterAsync()
		{
			return ServiceRef.NavigationService.GoBackAsync();
		}

		/// <summary>
		/// Sends the answer, marks the request and those it also answers as answered, keeps the answer for the thing's page,
		/// and goes back. When the server says the request no longer waits, because the thing's access was reset or the thing
		/// released, the request is marked answered and the user is told.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <param name="Allow">If the user allows.</param>
		private async Task AnswerAsync(ThingAccessRequest Request, bool Allow)
		{
			ThingAccessScope Scope = this.ChosenScope;
			string[]? NamesToSend = Allow ? ThingAccessRules.NamesToSend(AskedNamesOf(Request), this.offeredNames, this.ChosenNames) : null;

			// An empty list of names allows all of them, so it is never sent. CanAllow keeps the user from getting here with one.
			if (NamesToSend is { Length: 0 })
				return;

			this.IsAnswering = true;
			try
			{
				Exception? Error = await this.SendAsync(Request, Allow, Scope, NamesToSend);

				if (Error is not null)
				{
					if (Error is StanzaExceptionException Stanza && ThingAccessRules.IsNoLongerWaiting(Stanza.ErrorStanzaName))
					{
						await this.MarkAnsweredAsync(Request, ThingAccessScope.Caller);
						await ServiceRef.UiService.DisplayAlert(ServiceRef.Localizer[nameof(AppResources.ThingAccessHeading)],
							ServiceRef.Localizer[nameof(AppResources.ThingAccessNoLongerWaiting)]);
						await ServiceRef.NavigationService.GoBackAsync();
					}
					else
						await ServiceRef.UiService.DisplayException(Error);

					return;
				}

				await this.MarkAnsweredAsync(Request, Scope);

				try
				{
					await ThingAccessDecision.AddAsync(Request, this.RemoteName, Scope, Allow, NamesToSend?.Length ?? 0);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}

				await ServiceRef.NavigationService.GoBackAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
			finally
			{
				this.IsAnswering = false;
			}
		}

		/// <summary>
		/// Sends the answer to the server that asked, and waits for it to confirm. A no to read or control a node behind
		/// another thing is written here, with the node, since the library leaves the node out of a no and the server would
		/// refuse it. An answer for anyone is sent only where <see cref="ThingAccessRules.AllowsScope"/> allows it.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <param name="Allow">If the user allows.</param>
		/// <param name="Scope">Who the answer applies to.</param>
		/// <param name="NamesToSend">The values or settings allowed, or null for all.</param>
		/// <returns>Null if the server confirmed, else why not.</returns>
		private async Task<Exception?> SendAsync(ThingAccessRequest Request, bool Allow, ThingAccessScope Scope, string[]? NamesToSend)
		{
			if (!ThingAccessRules.AllowsScope(Request.Kind, Scope))
				return new NotSupportedException(ServiceRef.Localizer[nameof(AppResources.UnableToRespond)]);

			string Service = ServiceOf(Request);

			if (!Allow && Request.IsNode && Request.Kind != ThingAccessKind.Connect)
				return await SendNodeDenialAsync(Service, ThingDenialXml.Write(Request, Scope, ProvisioningClient.NamespaceProvisioningOwnerCurrent));

			TaskCompletionSource<IqResultEventArgs> Done = new(TaskCreationOptions.RunContinuationsAsynchronously);
			EventHandlerAsync<IqResultEventArgs> Callback = (Sender, Args) =>
			{
				Done.TrySetResult(Args);
				return Task.CompletedTask;
			};

			ThingReference Node = new(Request.NodeId, Request.SourceId, Request.Partition);

			switch (Request.Kind)
			{
				case ThingAccessKind.Read:
					FieldType FieldTypes = (FieldType)(int)this.ChosenTypes;

					switch (Scope)
					{
						case ThingAccessScope.Domain:
							ServiceRef.XmppService.CanReadResponseDomain(Service, Request.ThingJid, Request.RemoteJid, Request.Key, Allow, FieldTypes,
								NamesToSend, Node, Callback, null);
							break;

						case ThingAccessScope.Anyone:
							ServiceRef.XmppService.CanReadResponseAll(Service, Request.ThingJid, Request.RemoteJid, Request.Key, Allow, FieldTypes,
								NamesToSend, Node, Callback, null);
							break;

						default:
							ServiceRef.XmppService.CanReadResponseCaller(Service, Request.ThingJid, Request.RemoteJid, Request.Key, Allow, FieldTypes,
								NamesToSend, Node, Callback, null);
							break;
					}
					break;

				case ThingAccessKind.Control:
					switch (Scope)
					{
						case ThingAccessScope.Domain:
							ServiceRef.XmppService.CanControlResponseDomain(Service, Request.ThingJid, Request.RemoteJid, Request.Key, Allow,
								NamesToSend, Node, Callback, null);
							break;

						case ThingAccessScope.Anyone:
							ServiceRef.XmppService.CanControlResponseAll(Service, Request.ThingJid, Request.RemoteJid, Request.Key, Allow,
								NamesToSend, Node, Callback, null);
							break;

						default:
							ServiceRef.XmppService.CanControlResponseCaller(Service, Request.ThingJid, Request.RemoteJid, Request.Key, Allow,
								NamesToSend, Node, Callback, null);
							break;
					}
					break;

				default:
					RuleRange Range = Scope switch
					{
						ThingAccessScope.Domain => RuleRange.Domain,
						ThingAccessScope.Anyone => RuleRange.All,
						_ => RuleRange.Caller
					};

					ServiceRef.XmppService.IsFriendResponse(Service, Request.ThingJid, Request.RemoteJid, Request.Key, Allow, Range, Callback, null);
					break;
			}

			Task Finished = await Task.WhenAny(Done.Task, Task.Delay(answerTimeout));
			if (Finished != Done.Task)
				return new TimeoutException();

			IqResultEventArgs Response = await Done.Task;
			if (Response.Ok)
				return null;

			return Response.StanzaError ?? new Exception(ServiceRef.Localizer[nameof(AppResources.UnableToRespond)]);
		}

		/// <summary>
		/// Sends a no to read or control a node, written with the node, and waits for the server to confirm.
		/// </summary>
		/// <param name="Service">The address of the server that asked.</param>
		/// <param name="Xml">The answer.</param>
		/// <returns>Null if the server confirmed, else why not.</returns>
		private static async Task<Exception?> SendNodeDenialAsync(string Service, string Xml)
		{
			try
			{
				Task<XmlElement> Sent = ServiceRef.XmppService.IqSetAsync(Service, Xml);
				Task Ended = await Task.WhenAny(Sent, Task.Delay(answerTimeout));

				if (Ended != Sent)
					return new TimeoutException();

				await Sent;
				return null;
			}
			catch (Exception Ex)
			{
				return Ex;
			}
		}

		/// <summary>
		/// Marks the request, and those the answer also answers, as answered: the notification records, and the events the app
		/// kept before them.
		/// </summary>
		/// <param name="Request">The request answered.</param>
		/// <param name="Scope">Who the answer applies to.</param>
		private async Task MarkAnsweredAsync(ThingAccessRequest Request, ThingAccessScope Scope)
		{
			try
			{
				await ThingAccessNotifications.MarkAnsweredAsync(Request, Scope);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			try
			{
				if (this.legacyEvent is not null)
					await ServiceRef.NotificationService.DeleteEvents(this.legacyEvent);

				await ServiceRef.NotificationService.DeleteResolvedEvents(new LegacyThingRequestResolver(Request, Scope));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Fills in the names to choose among: those the request names, and those the thing has. When the request names none
		/// and the app does not know the thing's names, they are asked for from the thing, which can take a while.
		/// </summary>
		/// <param name="Request">The request.</param>
		private async Task LoadNamesAsync(ThingAccessRequest Request)
		{
			string[]? Asked = AskedNamesOf(Request);
			string[]? Available = this.availableNames;

			if (Asked is null && Available is null)
			{
				MainThread.BeginInvokeOnMainThread(() => this.IsLoadingNames = true);

				try
				{
					ThingReference Node = new(Request.NodeId, Request.SourceId, Request.Partition);

					Available = Request.Kind == ThingAccessKind.Read
						? await CanReadNotificationEvent.GetAvailableFieldNames(Request.ThingJid, Node)
						: await CanControlNotificationEvent.GetAvailableParameterNames(Request.ThingJid, Node);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			}

			IReadOnlyList<string> Offered = ThingAccessRules.NamesToOffer(Asked, Available);
			List<ThingNameChoice> Choices = [];

			foreach (string Name in Offered)
			{
				ThingNameChoice Choice = new(Name, ThingAccessRules.IsChosenAtFirst(Name, Asked));
				Choice.PropertyChanged += this.Choice_PropertyChanged;
				Choices.Add(Choice);
			}

			MainThread.BeginInvokeOnMainThread(() =>
			{
				this.offeredNames = Offered;
				this.Names.Clear();

				foreach (ThingNameChoice Choice in Choices)
					this.Names.Add(Choice);

				this.HasNames = this.Names.Count > 0;
				this.IsLoadingNames = false;
				this.AllowCommand.NotifyCanExecuteChanged();
			});
		}

		private void Choice_PropertyChanged(object? Sender, PropertyChangedEventArgs Args)
		{
			if (Args.PropertyName == nameof(ThingNameChoice.IsChosen))
			{
				this.AllowCommand.NotifyCanExecuteChanged();
				this.OnPropertyChanged(nameof(this.ShowsFutureNames));
			}
		}

		/// <summary>
		/// Switches to the message copy of the request when it comes while the page shows its push copy.
		/// </summary>
		/// <param name="Sender">The notification service.</param>
		/// <param name="Args">The record that came or changed.</param>
		/// <returns>A completed task; the switch goes on in the background.</returns>
		private Task NotificationService_OnNotificationAdded(object? Sender, NotificationRecordEventArgs Args)
		{
			ThingAccessRequest? Current = this.request;
			if (Current is null || !Current.IsPushCopy)
				return Task.CompletedTask;

			ThingAccessRequest? Other = ThingAccessNotifications.RequestOf(Args.Record);
			if (Other is not null && !Other.IsPushCopy && Other.IsSameAs(Current))
				_ = this.SwitchToMessageCopyAsync(Other);

			return Task.CompletedTask;
		}

		/// <summary>
		/// Shows the whole question once its message copy has come, with the node's name, and asks for the thing's names when
		/// it needs them.
		/// </summary>
		/// <param name="MessageCopy">The message copy.</param>
		/// <returns>A task that completes when the page shows the whole question.</returns>
		private async Task SwitchToMessageCopyAsync(ThingAccessRequest MessageCopy)
		{
			try
			{
				bool Switched = await MainThread.InvokeOnMainThreadAsync(() => this.UseMessageCopy(MessageCopy));
				if (!Switched)
					return;

				await this.ShowRequestAsync(MessageCopy);

				if (MessageCopy.Kind != ThingAccessKind.Connect && ReferenceEquals(MessageCopy, this.request))
					await this.LoadNamesAsync(MessageCopy);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				MainThread.BeginInvokeOnMainThread(() => this.IsLoadingNames = false);
			}
		}

		/// <summary>
		/// Makes the message copy the request the page answers, in place of its push copy. Not while an answer is being sent.
		/// Runs on the main thread.
		/// </summary>
		/// <param name="MessageCopy">The message copy.</param>
		/// <returns>If the page now answers the message copy.</returns>
		private bool UseMessageCopy(ThingAccessRequest MessageCopy)
		{
			if (this.request is null || !this.request.IsPushCopy || this.IsAnswering)
				return false;

			this.request = MessageCopy;

			if (this.IsRead && this.Types.Count == 0)
			{
				this.FillTypes(MessageCopy);
				this.HasTypes = this.Types.Count > 0;
			}

			this.IsLoadingNames = this.IsRead || this.IsControl;
			this.IsArriving = false;
			this.AllowCommand.NotifyCanExecuteChanged();
			this.DenyCommand.NotifyCanExecuteChanged();

			return true;
		}

		/// <summary>
		/// Adds the kinds of values a request to read asks for, as choices.
		/// </summary>
		/// <param name="Request">The request.</param>
		private void FillTypes(ThingAccessRequest Request)
		{
			if (Request.Kind != ThingAccessKind.Read)
				return;

			foreach (ThingReadingTypes Type in ThingAccessRules.TypesToOffer(Request.ReadingTypes))
				this.Types.Add(new ThingTypeChoice(Type, ServiceRef.Localizer[ThingAccessTexts.ReadingTypeKey(Type)]));
		}

		/// <summary>
		/// Gets the names of the values or settings a request asked for.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <returns>The names, or null when it asked for all of them or asks to connect.</returns>
		private static string[]? AskedNamesOf(ThingAccessRequest Request)
		{
			return Request.Kind switch
			{
				ThingAccessKind.Read => Request.Fields,
				ThingAccessKind.Control => Request.Parameters,
				_ => null
			};
		}

		/// <summary>
		/// Gets the address of the server to answer: the one that asked, as the message copy says; else, for a push copy of a
		/// request to connect, the account's provisioning service the push came from.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <returns>The server's address.</returns>
		private static string ServiceOf(ThingAccessRequest Request)
		{
			if (!string.IsNullOrEmpty(Request.ProvisioningService))
				return Request.ProvisioningService;

			if (!string.IsNullOrEmpty(Request.Sender))
				return Request.Sender;

			return ServiceRef.XmppService.ProvisioningServiceJid;
		}

		/// <summary>
		/// Writes the line the PIN sheet shows when the user allows: whom it lets do what with which thing.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <returns>The line.</returns>
		private string DescribeAllow(ThingAccessRequest Request)
		{
			ThingAccessScope Scope = this.ChosenScope;
			string? SubjectKey = ThingAccessTexts.SubjectKey(Scope);
			string Subject = SubjectKey is null
				? this.RemoteName
				: ServiceRef.Localizer[SubjectKey, ThingAccessRequest.DomainOf(Request.RemoteJid)];

			return ServiceRef.Localizer[ThingAccessTexts.AllowDetailsKey(Request.Kind), Subject, this.ThingName];
		}

		/// <summary>
		/// Writes a choice of who the answer applies to.
		/// </summary>
		/// <param name="Scope">Who the answer applies to.</param>
		/// <param name="RemoteName">The name of the one who asks.</param>
		/// <param name="RemoteJid">The address of the one who asks.</param>
		/// <returns>The choice, in words.</returns>
		private static string DescribeScope(ThingAccessScope Scope, string RemoteName, string RemoteJid)
		{
			string Argument = Scope == ThingAccessScope.Domain ? ThingAccessRequest.DomainOf(RemoteJid) : RemoteName;
			return ServiceRef.Localizer[ThingAccessTexts.ScopeKey(Scope), Argument];
		}

		/// <summary>
		/// Says when the request was made: the time today, yesterday, the weekday in the last week, or else the date.
		/// </summary>
		/// <param name="Utc">When it was made, in UTC.</param>
		/// <returns>The text.</returns>
		private static string DescribeAskedAt(DateTime Utc)
		{
			CultureInfo Culture = LocalizationManager.Current.CurrentCulture;
			DateTime Local = DateTime.SpecifyKind(Utc, DateTimeKind.Utc).ToLocalTime();
			ThingAskedDay Day = ThingAccessRules.AskedDayOf(Local, DateTime.Today);

			string When = Day switch
			{
				ThingAskedDay.Today => Local.ToString("t", Culture),
				ThingAskedDay.ThisWeek => Local.ToString("dddd", Culture),
				_ => Local.ToString("d", Culture)
			};

			return ServiceRef.Localizer[ThingAccessTexts.AskedKey(Day), When];
		}
	}
}
