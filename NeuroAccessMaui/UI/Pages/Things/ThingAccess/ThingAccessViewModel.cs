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
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Pages.Things.ViewThing;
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
	/// <remarks>
	/// A request that no longer waits opens read-only, with the answer this phone gave if it knows it: the server keeps every
	/// answer to a rule in order and the first that matches decides, so a second answer would change nothing.
	/// </remarks>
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
		private CancellationTokenSource? lostCheck;
		private ThingAccessAnswer? unconfirmedAnswer;
		private List<ThingScopeChoice> unlistedTokens = [];
		private bool showsAllTokens;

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
		/// What the app knows about the one who asks, from their own tags, when they are a thing the app knows.
		/// </summary>
		public ObservableCollection<ThingDetailItem> CallerDetails { get; } = [];

		/// <summary>
		/// What the thing asked about says about itself, from its own tags, when the app knows it.
		/// </summary>
		public ObservableCollection<ThingDetailItem> ThingDetails { get; } = [];

		/// <summary>
		/// If there is a request to answer.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsScopes))]
		[NotifyPropertyChangedFor(nameof(ShowsAnswerBar))]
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
		[NotifyPropertyChangedFor(nameof(AddContactText))]
		[NotifyPropertyChangedFor(nameof(CallerDetailsTitle))]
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
		[NotifyPropertyChangedFor(nameof(ThingDetailsTitle))]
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
		/// If the page offers to add the one who asks to the contacts: they are a person with an address the contacts do not
		/// have yet.
		/// </summary>
		[ObservableProperty]
		private bool showsAddContact;

		/// <summary>
		/// If the page lists what the app knows about the one who asks.
		/// </summary>
		[ObservableProperty]
		private bool hasCallerDetails;

		/// <summary>
		/// If the page lists what the thing says about itself.
		/// </summary>
		[ObservableProperty]
		private bool hasThingDetails;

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
		[NotifyPropertyChangedFor(nameof(ShowsArriving))]
		[NotifyPropertyChangedFor(nameof(ShowsNames))]
		[NotifyCanExecuteChangedFor(nameof(AllowCommand))]
		[NotifyCanExecuteChangedFor(nameof(DenyCommand))]
		private bool isArriving;

		/// <summary>
		/// If the rest of a pushed request never came, a while after the app connected: another device may have taken the
		/// message, or it expired. The request can then only be removed.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsArriving))]
		[NotifyPropertyChangedFor(nameof(ShowsScopes))]
		[NotifyPropertyChangedFor(nameof(ShowsAnswerBar))]
		private bool isLost;

		/// <summary>
		/// If the request no longer waits for the user's answer, so the page only shows what was answered.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsReadChoices))]
		[NotifyPropertyChangedFor(nameof(ShowsControlChoices))]
		[NotifyPropertyChangedFor(nameof(ShowsAllNames))]
		[NotifyPropertyChangedFor(nameof(ShowsFutureNames))]
		[NotifyPropertyChangedFor(nameof(ShowsArriving))]
		[NotifyPropertyChangedFor(nameof(ShowsScopes))]
		[NotifyPropertyChangedFor(nameof(ShowsAnswerBar))]
		[NotifyPropertyChangedFor(nameof(ShowsRemove))]
		[NotifyPropertyChangedFor(nameof(ShowsNames))]
		[NotifyPropertyChangedFor(nameof(ShowsOffline))]
		[NotifyCanExecuteChangedFor(nameof(AllowCommand))]
		[NotifyCanExecuteChangedFor(nameof(DenyCommand))]
		private bool isAnswered;

		/// <summary>
		/// What was answered, in words, when the request no longer waits.
		/// </summary>
		[ObservableProperty]
		private string answeredText = string.Empty;

		/// <summary>
		/// If the names of the one who asks and of the thing are known, so the page and the PIN sheet can say who gets what.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(AllowCommand))]
		[NotifyCanExecuteChangedFor(nameof(DenyCommand))]
		private bool isReady;

		/// <summary>
		/// If the page says the rest of a pushed request is on its way.
		/// </summary>
		public bool ShowsArriving => this.IsArriving && !this.IsLost && !this.IsAnswered;

		/// <summary>
		/// If the page shows the kinds of values to choose among, for a request to read whose question has come.
		/// </summary>
		public bool ShowsReadChoices => this.IsRead && !this.IsArriving && !this.IsAnswered && !this.IsAwaitingConfirmation;

		/// <summary>
		/// If the page shows the settings to choose among, for a request to control whose question has come.
		/// </summary>
		public bool ShowsControlChoices => this.IsControl && !this.IsArriving && !this.IsAnswered && !this.IsAwaitingConfirmation;

		/// <summary>
		/// If the page shows who the answer can apply to.
		/// </summary>
		public bool ShowsScopes => this.HasRequest && !this.IsAnswered && !this.IsLost && !this.IsAwaitingConfirmation;

		/// <summary>
		/// If an answer was sent and the server did not confirm it in time. It may still have been received, so the page sends
		/// only the same answer again, and hides the choices.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsReadChoices))]
		[NotifyPropertyChangedFor(nameof(ShowsControlChoices))]
		[NotifyPropertyChangedFor(nameof(ShowsScopes))]
		[NotifyPropertyChangedFor(nameof(ShowsNames))]
		[NotifyPropertyChangedFor(nameof(ShowsAllNames))]
		[NotifyPropertyChangedFor(nameof(ShowsFutureNames))]
		[NotifyPropertyChangedFor(nameof(ShowsTokenDenyOnly))]
		[NotifyCanExecuteChangedFor(nameof(AllowCommand))]
		[NotifyCanExecuteChangedFor(nameof(DenyCommand))]
		private bool isAwaitingConfirmation;

		/// <summary>
		/// The text of the row that lists the tokens not listed at first, with how many there are, or empty when all are listed.
		/// It is also what screen readers say for the row.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsMoreTokens))]
		private string moreTokensText = string.Empty;

		/// <summary>
		/// If the page offers to list the tokens not listed at first, so every token can be told no.
		/// </summary>
		public bool ShowsMoreTokens => !string.IsNullOrEmpty(this.MoreTokensText);

		/// <summary>
		/// If the page says that an answer for the chosen token can only say no, since the server does not check tokens.
		/// </summary>
		public bool ShowsTokenDenyOnly => !this.IsAwaitingConfirmation && this.request is not null && this.ChosenChoice is ThingScopeChoice Choice &&
			ThingAccessRules.IsTokenScope(Choice.Scope) && !ThingAccessRules.CanAllowFor(this.request.Kind, Choice.Scope);

		/// <summary>
		/// If the page shows the bar with Deny, Allow and Decide later.
		/// </summary>
		public bool ShowsAnswerBar => this.HasRequest && !this.IsAnswered && !this.IsLost;

		/// <summary>
		/// If the page offers to remove the request without answering it.
		/// </summary>
		public bool ShowsRemove => this.HasRequest && !this.IsAnswered;

		/// <summary>
		/// The text of the offer to add the one who asks to the contacts.
		/// </summary>
		public string AddContactText => ServiceRef.Localizer[nameof(AppResources.ThingAccessAddContact), this.RemoteName];

		/// <summary>
		/// The heading of what the app knows about the one who asks.
		/// </summary>
		public string CallerDetailsTitle => ServiceRef.Localizer[nameof(AppResources.ThingAccessAboutCaller), this.RemoteName];

		/// <summary>
		/// The heading of what the thing says about itself.
		/// </summary>
		public string ThingDetailsTitle => ServiceRef.Localizer[nameof(AppResources.ThingAccessAboutCaller), this.ThingName];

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
		[NotifyPropertyChangedFor(nameof(ShowsNames))]
		private bool hasNames;

		/// <summary>
		/// If the page lists the names to choose among: there are some, and the request can be answered.
		/// </summary>
		public bool ShowsNames => this.HasNames && !this.IsArriving && !this.IsAnswered && !this.IsAwaitingConfirmation;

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
		public bool ShowsAllNames => (this.IsRead || this.IsControl) && !this.IsArriving && !this.IsAnswered && !this.IsAwaitingConfirmation &&
			!this.IsLoadingNames && !this.HasNames;

		/// <summary>
		/// What allowing every name of a request for all of them covers: also the values or settings the thing adds later.
		/// </summary>
		public string FutureNamesText { get; }

		/// <summary>
		/// If the page says that the answer also covers values or settings the thing adds later: the request asked for all of
		/// them, and every name listed is on, so the answer allows all, not only those listed.
		/// </summary>
		public bool ShowsFutureNames => (this.IsRead || this.IsControl) && !this.IsArriving && !this.IsAnswered && !this.IsAwaitingConfirmation &&
			!this.IsLoadingNames && this.HasNames && this.request is not null && AskedNamesOf(this.request) is null &&
			this.Names.All(Choice => Choice.IsChosen);

		/// <summary>
		/// The text of the action that turns every kind of value and every name on, or off when they all are, or empty when
		/// there is too little to choose among.
		/// </summary>
		public string ToggleAllText
		{
			get
			{
				if (this.Types.Count + this.Names.Count < 2)
					return string.Empty;

				return ServiceRef.Localizer[this.AllChosen ? nameof(AppResources.ThingAccessClearAll) : nameof(AppResources.ThingAccessChooseAll)];
			}
		}

		/// <summary>
		/// If an answer is being sent. The page can't be left meanwhile.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(AllowCommand))]
		[NotifyCanExecuteChangedFor(nameof(DenyCommand))]
		[NotifyCanExecuteChangedFor(nameof(LaterCommand))]
		[NotifyCanExecuteChangedFor(nameof(RemoveCommand))]
		private bool isAnswering;

		/// <summary>
		/// If the user can answer: there is a request that waits and holds what an answer needs, the page knows whom and what it
		/// is about, the app is connected, and no answer is being sent.
		/// </summary>
		public bool CanAnswer => this.request is not null && this.request.CanBeAnswered && !this.IsAnswered && this.IsReady &&
			this.IsConnected && !this.IsAnswering;

		/// <summary>
		/// If the user can allow: they can answer, they allow something, and an answer that allows can apply to whom they chose,
		/// which a token can't (see <see cref="ThingAccessRules.CanAllowFor"/>). After an answer the server did not confirm, only
		/// that same answer can be sent again.
		/// </summary>
		public bool CanAllow
		{
			get
			{
				if (!this.CanAnswer || this.request is null)
					return false;

				if (this.unconfirmedAnswer is not null)
					return ThingAccessRules.CanSendAfterUnconfirmed(this.unconfirmedAnswer.Allow, true);

				return ThingAccessRules.CanAllowFor(this.request.Kind, this.ChosenChoice?.Scope ?? ThingAccessScope.Caller) &&
					ThingAccessRules.CanAllow(this.request.Kind, this.ChosenTypes, this.IsLoadingNames, AskedNamesOf(this.request) is not null,
						this.offeredNames.Count, this.ChosenNames.Count());
			}
		}

		/// <summary>
		/// If the user can say no: they can answer, unless an answer that allowed was not confirmed, which only that same answer
		/// can follow.
		/// </summary>
		public bool CanDeny => this.CanAnswer && ThingAccessRules.CanSendAfterUnconfirmed(this.unconfirmedAnswer?.Allow, false);

		/// <summary>
		/// If the page can be left: not while an answer is being sent.
		/// </summary>
		public bool CanLeave => !this.IsAnswering;

		/// <summary>
		/// If the request can be removed without an answer: not while an answer is being sent.
		/// </summary>
		public bool CanRemove => this.request is not null && !this.IsAnswering;

		/// <summary>
		/// If the page says the user can answer once the app is connected.
		/// </summary>
		public bool ShowsOffline => this.request is not null && !this.IsConnected && !this.IsAnswered;

		/// <summary>
		/// The kinds of values chosen.
		/// </summary>
		private ThingReadingTypes ChosenTypes => ThingAccessRules.Combine(this.Types.Where(Choice => Choice.IsChosen).Select(Choice => Choice.Type));

		/// <summary>
		/// The names chosen.
		/// </summary>
		private IEnumerable<string> ChosenNames => this.Names.Where(Choice => Choice.IsChosen).Select(Choice => Choice.Name);

		/// <summary>
		/// If every kind of value and every name is chosen.
		/// </summary>
		private bool AllChosen => this.Types.All(Choice => Choice.IsChosen) && this.Names.All(Choice => Choice.IsChosen);

		/// <summary>
		/// The choice of who the answer applies to.
		/// </summary>
		private ThingScopeChoice? ChosenChoice => this.Scopes.FirstOrDefault(Choice => Choice.IsChosen);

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
				bool Waits = this.legacyEvent is not null || await ThingAccessNotifications.IsWaitingAsync(Request);

				if (!Waits)
				{
					ThingAccessNotifications.ForgetUnconfirmed(Request);
					await this.ShowAnsweredAsync(Request);
				}
				else
				{
					ThingAccessAnswer? Unconfirmed = ThingAccessNotifications.UnconfirmedAnswerOf(Request);
					await MainThread.InvokeOnMainThreadAsync(() => this.ApplyUnconfirmed(Unconfirmed));
				}

				await this.ShowRequestAsync(Request);
				MainThread.BeginInvokeOnMainThread(this.UpdateLost);

				if (Waits && Request.Kind != ThingAccessKind.Connect && Request.CanBeAnswered && ReferenceEquals(Request, this.request))
					await this.LoadNamesAsync(Request);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				MainThread.BeginInvokeOnMainThread(() => this.IsLoadingNames = false);
			}
		}

		/// <summary>
		/// Shows whom and what a request is about: who asks, the thing, when, what the app knows about the one who asks, and who
		/// the answer can apply to. Then the user can answer. Nothing is shown when the page has switched to another copy of the
		/// request meanwhile, since that copy is shown in turn.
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
			List<ThingDetailItem> Details = await LoadDetailsAsync(RemoteBareJid, string.Empty, string.Empty, string.Empty, false);
			List<ThingDetailItem> OwnDetails = await LoadDetailsAsync(ThingAccessRequest.BareJidOf(Request.ThingJid), Request.SourceId,
				Request.Partition, Request.NodeId, true);

			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				if (!ReferenceEquals(Request, this.request))
					return;

				this.RemoteName = Remote;
				this.RemoteColorKey = RemoteBareJid;
				this.ThingName = Thing;
				this.IsVerified = Card?.IsVerified ?? false;
				this.ShowsAddContact = Card is null && RemoteBareJid.IndexOf('@') > 0;
				this.Heading = ServiceRef.Localizer[ThingAccessTexts.HeadingKey(Request.Kind), Remote, Thing];
				this.ConnectHint = ServiceRef.Localizer[nameof(AppResources.ThingAccessConnectHint), Thing];
				this.AskedText = AskedAt.HasValue ? DescribeAskedAt(AskedAt.Value) : string.Empty;
				this.HasTypes = this.Types.Count > 0;

				this.CallerDetails.Clear();
				foreach (ThingDetailItem Detail in Details)
					this.CallerDetails.Add(Detail);

				this.HasCallerDetails = this.CallerDetails.Count > 0;

				this.ThingDetails.Clear();
				foreach (ThingDetailItem Detail in OwnDetails)
					this.ThingDetails.Add(Detail);

				this.HasThingDetails = this.ThingDetails.Count > 0;

				this.FillScopes(Request, Remote);
				this.IsReady = true;
				this.OnPropertyChanged(nameof(this.ToggleAllText));
			});
		}

		/// <summary>
		/// Lists who the answer can apply to: the one who asks, everyone who shows one of the tokens they showed, their domain,
		/// and anyone where that is allowed. The choice made so far is kept. A token is shown by its kind and a short form of
		/// it, as not verified, and never by a name from its certificate: the app checks no certificate, and asks for none,
		/// since the address in a token is the asker's to choose. At most <see cref="ThingAccessRules.MaxTokenChoicesPerKind"/>
		/// tokens of each kind are listed at first, then a row that lists the rest (see <see cref="ShowAllTokens"/>), so no
		/// token is out of reach of a no. When the choice made so far is among the rest, all are listed. Runs on the main thread.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <param name="Remote">The name of the one who asks.</param>
		private void FillScopes(ThingAccessRequest Request, string Remote)
		{
			ThingScopeChoice? Chosen = this.ChosenChoice;
			ThingAccessScope ChosenScope = Chosen?.Scope ?? ThingAccessScope.Caller;
			string? ChosenToken = Chosen?.Token;
			List<ThingScopeChoice> Rest = [];

			this.Scopes.Clear();

			foreach (ThingAccessScope Scope in ThingAccessRules.ScopesFor(Request.Kind, Request.RemoteJid))
			{
				this.Scopes.Add(new ThingScopeChoice(Scope, DescribeScope(Scope, Remote, Request.RemoteJid, null),
					Scope == ChosenScope && ChosenToken is null));

				if (Scope != ThingAccessScope.Caller)
					continue;

				int i = 0;
				IReadOnlyList<KeyValuePair<ThingAccessScope, string>> Listed = ThingAccessRules.SplitTokenScopes(Request,
					ThingAccessRules.MaxTokenChoicesPerKind, out IReadOnlyList<KeyValuePair<ThingAccessScope, string>> Unlisted);

				foreach (KeyValuePair<ThingAccessScope, string> Token in Listed)
					this.Scopes.Add(this.CreateTokenChoice(Token, Remote, Request.RemoteJid, ChosenScope, ChosenToken, i++));

				foreach (KeyValuePair<ThingAccessScope, string> Token in Unlisted)
					Rest.Add(this.CreateTokenChoice(Token, Remote, Request.RemoteJid, ChosenScope, ChosenToken, i++));
			}

			this.unlistedTokens = Rest;

			if (this.showsAllTokens || Rest.Any(Choice => Choice.IsChosen))
				this.ShowAllTokens();
			else
				this.MoreTokensText = MoreTokensTextOf(Rest.Count);

			if (!this.Scopes.Any(Choice => Choice.IsChosen) && this.Scopes.Count > 0)
				this.Scopes[0].IsChosen = true;

			this.OnPropertyChanged(nameof(this.ShowsTokenDenyOnly));
		}

		/// <summary>
		/// Creates a token choice, shown by the kind of token and its short form, as not verified.
		/// </summary>
		/// <param name="Token">The token scope and its token.</param>
		/// <param name="Remote">The name of the one who asks.</param>
		/// <param name="RemoteJid">The address of the one who asks.</param>
		/// <param name="ChosenScope">Who the answer applied to so far.</param>
		/// <param name="ChosenToken">The token chosen so far, or null.</param>
		/// <param name="Index">The token's place among the token choices, for its automation id.</param>
		/// <returns>The choice.</returns>
		private ThingScopeChoice CreateTokenChoice(KeyValuePair<ThingAccessScope, string> Token, string Remote, string RemoteJid,
			ThingAccessScope ChosenScope, string? ChosenToken, int Index)
		{
			string ShortName = ThingAccessTexts.ShortTokenName(Token.Value);

			return new ThingScopeChoice(Token.Key, DescribeScope(Token.Key, Remote, RemoteJid, ShortName),
				Token.Key == ChosenScope && string.Equals(Token.Value, ChosenToken, StringComparison.Ordinal), Token.Value,
				ThingAccessTexts.TokenScopeId(Token.Key, Index))
			{
				TokenName = ShortName
			};
		}

		/// <summary>
		/// Lists the tokens not listed at first, after the others, so each of them can be told no.
		/// </summary>
		[RelayCommand]
		private void ShowAllTokens()
		{
			if (this.unlistedTokens.Count == 0)
			{
				this.MoreTokensText = string.Empty;
				return;
			}

			int Index = 0;

			for (int i = 0; i < this.Scopes.Count; i++)
			{
				if (this.Scopes[i].Scope == ThingAccessScope.Caller || ThingAccessRules.IsTokenScope(this.Scopes[i].Scope))
					Index = i + 1;
			}

			foreach (ThingScopeChoice Choice in this.unlistedTokens)
				this.Scopes.Insert(Index++, Choice);

			this.showsAllTokens = true;

			this.unlistedTokens = [];
			this.MoreTokensText = string.Empty;
		}

		/// <summary>
		/// Says how many tokens are not listed at first, as the row that lists them.
		/// </summary>
		/// <param name="Count">How many are not listed.</param>
		/// <returns>The text, or empty when all are listed.</returns>
		private static string MoreTokensTextOf(int Count)
		{
			string? Key = ThingAccessTexts.MoreTokensKey(Count);
			return Key is null ? string.Empty : ServiceRef.Localizer[Key, Count].Value;
		}

		/// <summary>
		/// Shows that an answer was not confirmed, so only the same answer can be sent again, or that there is none. Runs on the
		/// main thread.
		/// </summary>
		/// <param name="Answer">The answer the server did not confirm, or null.</param>
		private void ApplyUnconfirmed(ThingAccessAnswer? Answer)
		{
			this.unconfirmedAnswer = Answer;
			this.IsAwaitingConfirmation = Answer is not null;
			this.AllowCommand.NotifyCanExecuteChanged();
			this.DenyCommand.NotifyCanExecuteChanged();
		}

		/// <summary>
		/// Reads what a thing the app knows says about itself, from its own tags: the one who asks, when they are such a thing,
		/// or the thing asked about.
		/// </summary>
		/// <param name="BareJid">The thing's address.</param>
		/// <param name="SourceId">The node's source, or empty.</param>
		/// <param name="Partition">The node's partition, or empty.</param>
		/// <param name="NodeId">The node, or empty.</param>
		/// <param name="ExactNode">If the node must match, as for the thing asked about; else any entry with the address will do.</param>
		/// <returns>Its tags, as rows, or none if the app does not know it.</returns>
		private static async Task<List<ThingDetailItem>> LoadDetailsAsync(string BareJid, string SourceId, string Partition, string NodeId,
			bool ExactNode)
		{
			List<ThingDetailItem> Result = [];

			try
			{
				ContactInfo? Info = ExactNode
					? await ContactInfo.FindByBareJid(BareJid, SourceId, Partition, NodeId)
					: await ContactInfo.FindByBareJid(BareJid);

				if (Info?.MetaData is not null)
				{
					foreach (Waher.Networking.XMPP.Contracts.Property Tag in Info.MetaData)
						Result.Add(new ThingDetailItem(new HumanReadableTag(Tag), Result.Count > 0));
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			return Result;
		}

		/// <summary>
		/// Shows that a request no longer waits, with the answer this phone gave if it knows it.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <returns>A task that completes when the page shows it.</returns>
		private async Task ShowAnsweredAsync(ThingAccessRequest Request)
		{
			ThingAccessDecision? Decision = null;

			try
			{
				Decision = await ThingAccessDecision.FindForAsync(Request);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			string Text;

			if (Decision is null)
				Text = ServiceRef.Localizer[nameof(AppResources.ThingAccessAnsweredUnknown)];
			else
			{
				CultureInfo Culture = LocalizationManager.Current.CurrentCulture;
				string When = DateTime.SpecifyKind(Decision.Decided, DateTimeKind.Utc).ToLocalTime().ToString("d", Culture);

				Text = ServiceRef.Localizer[Decision.Allowed ? nameof(AppResources.ThingAccessAnsweredAllowed) :
					nameof(AppResources.ThingAccessAnsweredDenied), When, ThingDecisionItem.WhoOf(Decision)];
			}

			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				this.AnsweredText = Text;
				this.IsAnswered = true;
				this.IsLoadingNames = false;
				this.CancelLostCheck();
				this.IsLost = false;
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

			this.CancelLostCheck();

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
				this.UpdateLost();
			}
		}

		/// <summary>
		/// Turns a kind of value on or off.
		/// </summary>
		/// <param name="Choice">The kind of value.</param>
		[RelayCommand]
		private void ToggleType(ThingTypeChoice? Choice)
		{
			if (Choice is null || this.IsAwaitingConfirmation)
				return;

			Choice.IsChosen = !Choice.IsChosen;
			this.AllowCommand.NotifyCanExecuteChanged();
			this.OnPropertyChanged(nameof(this.ToggleAllText));
		}

		/// <summary>
		/// Turns every kind of value and every name on, or off when they all are on.
		/// </summary>
		[RelayCommand]
		private void ToggleAll()
		{
			if (this.IsAwaitingConfirmation)
				return;

			bool Choose = !this.AllChosen;

			foreach (ThingTypeChoice Type in this.Types)
				Type.IsChosen = Choose;

			foreach (ThingNameChoice Name in this.Names)
				Name.IsChosen = Choose;

			this.AllowCommand.NotifyCanExecuteChanged();
			this.OnPropertyChanged(nameof(this.ToggleAllText));
			this.OnPropertyChanged(nameof(this.ShowsFutureNames));
		}

		/// <summary>
		/// Chooses who the answer applies to.
		/// </summary>
		/// <param name="Choice">The choice.</param>
		[RelayCommand]
		private void SelectScope(ThingScopeChoice? Choice)
		{
			if (Choice is null || this.IsAwaitingConfirmation)
				return;

			foreach (ThingScopeChoice Scope in this.Scopes)
				Scope.IsChosen = ReferenceEquals(Scope, Choice);

			this.AllowCommand.NotifyCanExecuteChanged();
			this.OnPropertyChanged(nameof(this.ShowsTokenDenyOnly));
		}

		/// <summary>
		/// Opens a link in a tag of the one who asks or of the thing, or copies its value.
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
		/// Adds the one who asks to the contacts, under the name the app knows them by.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task AddContactAsync()
		{
			if (this.request is null)
				return;

			try
			{
				string Address = ThingAccessRequest.BareJidOf(this.request.RemoteJid);
				string? Name = string.Equals(this.RemoteName, Address, StringComparison.OrdinalIgnoreCase) ? null : this.RemoteName;

				await ContactStore.AddOrUpdateAsync(Address, null, Name);

				this.ShowsAddContact = false;
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ThingAccessContactAdded), this.RemoteName]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertThingAddContactFailedTitle)]);
			}
		}

		/// <summary>
		/// Allows what the user chose, once they have confirmed who they are.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanAllow))]
		private async Task AllowAsync()
		{
			if (this.request is null)
				return;

			ThingAccessAnswer? Answer = this.AnswerFor(this.request, true);
			if (Answer is null)
				return;

			if (!await this.authenticationService.AuthenticateUserAsync(allowPurpose, true, this.DescribeAllow(this.request, Answer)))
				return;

			await this.AnswerAsync(this.request, Answer);
		}

		/// <summary>
		/// Says no. Nothing is shared and the user's keys are not used, so no PIN is asked for.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanDeny))]
		private async Task DenyAsync()
		{
			if (this.request is null)
				return;

			ThingAccessAnswer? Answer = this.AnswerFor(this.request, false);
			if (Answer is null)
				return;

			await this.AnswerAsync(this.request, Answer);
		}

		/// <summary>
		/// Gets the answer to send: the one the server did not confirm, when there is one, or else what the user chose.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <param name="Allow">If the user allows.</param>
		/// <returns>The answer, or null if it can't be sent, since an unconfirmed answer said the opposite.</returns>
		private ThingAccessAnswer? AnswerFor(ThingAccessRequest Request, bool Allow)
		{
			if (this.unconfirmedAnswer is not null)
				return this.unconfirmedAnswer.Allow == Allow ? this.unconfirmedAnswer : null;

			ThingScopeChoice? Choice = this.ChosenChoice;
			string[]? Names = Allow ? ThingAccessRules.NamesToSend(AskedNamesOf(Request), this.offeredNames, this.ChosenNames) : null;

			return new ThingAccessAnswer(Allow, Choice?.Scope ?? ThingAccessScope.Caller, Choice?.Token, Names, this.ChosenTypes);
		}

		/// <summary>
		/// Leaves the request for later, from the Close button. It stays under Needs you.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanLeave))]
		private Task LaterAsync()
		{
			return ServiceRef.NavigationService.GoBackAsync();
		}

		/// <summary>
		/// Removes the request without answering it, after asking, unless its question never came. The server is told nothing,
		/// so the one who asks gets no answer and can ask again.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanRemove))]
		private async Task RemoveAsync()
		{
			if (this.request is null)
				return;

			try
			{
				if (!this.IsLost && !await ServiceRef.AlertService.ConfirmAsync(
					ServiceRef.Localizer[nameof(AppResources.NotificationsRemoveRequestTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertThingRemoveRequestBody), this.RemoteName],
					ServiceRef.Localizer[nameof(AppResources.ThingAccessRemove)], Mark: AlertMark.Delete))
				{
					return;
				}

				await ThingAccessNotifications.RemoveAsync(this.request);

				if (this.legacyEvent is not null)
					await ServiceRef.NotificationService.DeleteEvents(this.legacyEvent);

				await ServiceRef.NavigationService.GoBackAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertThingRemoveRequestFailedTitle)]);
			}
		}

		/// <summary>
		/// Sends the answer, marks the request and those it also answers as answered, keeps the answer for the thing's page,
		/// and goes back. Nothing is sent for a request that no longer waits; the page then shows what was answered. When the
		/// server says the request no longer waits, because the thing's access was reset or the thing released, the request is
		/// marked answered and the user is told. When no answer comes in time, the answer is kept as not confirmed, and only
		/// the same answer can be sent again: the server may have taken it, and keeps the first answer that matches.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <param name="Answer">The answer.</param>
		private async Task AnswerAsync(ThingAccessRequest Request, ThingAccessAnswer Answer)
		{
			// An empty list of names allows all of them, so it is never sent. CanAllow keeps the user from getting here with one.
			if (Answer.Names is { Length: 0 })
				return;

			if (!ThingAccessRules.CanSendAfterUnconfirmed(this.unconfirmedAnswer?.Allow, Answer.Allow))
				return;

			this.IsAnswering = true;
			try
			{
				if (this.legacyEvent is null && !await ThingAccessNotifications.IsWaitingAsync(Request))
				{
					ThingAccessNotifications.ForgetUnconfirmed(Request);
					this.ApplyUnconfirmed(null);
					await this.ShowAnsweredAsync(Request);
					return;
				}

				Exception? Error = await SendAsync(Request, Answer);

				if (Error is not null)
				{
					if (Error is StanzaExceptionException Stanza && ThingAccessRules.IsNoLongerWaiting(Stanza.ErrorStanzaName))
					{
						ThingAccessNotifications.ForgetUnconfirmed(Request);
						await this.MarkAnsweredAsync(Request, ThingAccessScope.Caller, null);
						await ServiceRef.AlertService.ShowNoticeAsync(ServiceRef.Localizer[nameof(AppResources.AlertThingNoLongerWaitingTitle)],
							ServiceRef.Localizer[nameof(AppResources.AlertThingNoLongerWaitingBody)]);
						await ServiceRef.NavigationService.GoBackAsync();
					}
					else if (Error is TimeoutException ||
						(Error is StanzaExceptionException Late && ThingAccessRules.IsUnconfirmed(Late.ErrorStanzaName)))
					{
						ThingAccessNotifications.RememberUnconfirmed(Request, Answer);
						this.ApplyUnconfirmed(Answer);
					}
					else
						await ServiceRef.AlertService.ShowExceptionAsync(Error, ServiceRef.Localizer[nameof(AppResources.AlertThingAnswerNotSentTitle)]);

					return;
				}

				ThingAccessNotifications.ForgetUnconfirmed(Request);
				await this.MarkAnsweredAsync(Request, Answer.Scope, Answer.Token);

				try
				{
					await ThingAccessDecision.AddAsync(Request, this.RemoteName, Answer.Scope, Answer.Allow, Answer.Names?.Length ?? 0, Answer.Token);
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
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertThingAnswerFailedTitle)]);
			}
			finally
			{
				this.IsAnswering = false;
			}
		}

		/// <summary>
		/// Sends the answer to the server that asked, and waits for it to confirm. A no to read or control a node behind
		/// another thing is written here, with the node, since the library leaves the node out of a no and the server would
		/// refuse it. An answer for anyone, or for a token, is sent only where <see cref="ThingAccessRules.AllowsScope"/>
		/// allows it, and an answer that allows only where <see cref="ThingAccessRules.CanAllowFor"/> does, so a token can
		/// only be told no. A token is sent exactly as it came.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <param name="Answer">The answer.</param>
		/// <returns>Null if the server confirmed, else why not.</returns>
		private static async Task<Exception?> SendAsync(ThingAccessRequest Request, ThingAccessAnswer Answer)
		{
			bool Allow = Answer.Allow;
			ThingAccessScope Scope = Answer.Scope;
			string? Token = Answer.Token;
			string[]? NamesToSend = Answer.Names;

			if (!ThingAccessRules.AllowsScope(Request.Kind, Scope) || (Allow && !ThingAccessRules.CanAllowFor(Request.Kind, Scope)) ||
				(ThingAccessRules.IsTokenScope(Scope) && !ThingAccessRules.IsUsableToken(Token)))
			{
				return new NotSupportedException(ServiceRef.Localizer[nameof(AppResources.UnableToRespond)]);
			}

			string Service = ServiceOf(Request);
			string TokenValue = Token ?? string.Empty;

			if (!Allow && Request.IsNode && Request.Kind != ThingAccessKind.Connect)
			{
				return await SendNodeDenialAsync(Service, ThingDenialXml.Write(Request, Scope, ProvisioningClient.NamespaceProvisioningOwnerCurrent,
					Token));
			}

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
					FieldType FieldTypes = (FieldType)(int)Answer.Types;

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

						case ThingAccessScope.User:
							ServiceRef.XmppService.CanReadResponseUser(Service, Request.ThingJid, Request.RemoteJid, Request.Key, Allow, FieldTypes,
								NamesToSend, TokenValue, Node, Callback, null);
							break;

						case ThingAccessScope.Service:
							ServiceRef.XmppService.CanReadResponseService(Service, Request.ThingJid, Request.RemoteJid, Request.Key, Allow, FieldTypes,
								NamesToSend, TokenValue, Node, Callback, null);
							break;

						case ThingAccessScope.Device:
							ServiceRef.XmppService.CanReadResponseDevice(Service, Request.ThingJid, Request.RemoteJid, Request.Key, Allow, FieldTypes,
								NamesToSend, TokenValue, Node, Callback, null);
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

						case ThingAccessScope.User:
							ServiceRef.XmppService.CanControlResponseUser(Service, Request.ThingJid, Request.RemoteJid, Request.Key, Allow,
								NamesToSend, TokenValue, Node, Callback, null);
							break;

						case ThingAccessScope.Service:
							ServiceRef.XmppService.CanControlResponseService(Service, Request.ThingJid, Request.RemoteJid, Request.Key, Allow,
								NamesToSend, TokenValue, Node, Callback, null);
							break;

						case ThingAccessScope.Device:
							ServiceRef.XmppService.CanControlResponseDevice(Service, Request.ThingJid, Request.RemoteJid, Request.Key, Allow,
								NamesToSend, TokenValue, Node, Callback, null);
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
		/// <param name="Token">The token the answer names, for a token scope, or null.</param>
		private async Task MarkAnsweredAsync(ThingAccessRequest Request, ThingAccessScope Scope, string? Token)
		{
			try
			{
				await ThingAccessNotifications.MarkAnsweredAsync(Request, Scope, Token);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			try
			{
				if (this.legacyEvent is not null)
					await ServiceRef.NotificationService.DeleteEvents(this.legacyEvent);

				await ServiceRef.NotificationService.DeleteResolvedEvents(new LegacyThingRequestResolver(Request, Scope, Token));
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
						? await CanReadNotificationEvent.GetAvailableFieldNamesAsync(Request.ThingJid, Node)
						: await CanControlNotificationEvent.GetAvailableParameterNamesAsync(Request.ThingJid, Node);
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

				foreach (ThingNameChoice Old in this.Names)
					Old.PropertyChanged -= this.Choice_PropertyChanged;

				this.Names.Clear();

				foreach (ThingNameChoice Choice in Choices)
					this.Names.Add(Choice);

				this.HasNames = this.Names.Count > 0;
				this.IsLoadingNames = false;
				this.AllowCommand.NotifyCanExecuteChanged();
				this.OnPropertyChanged(nameof(this.ToggleAllText));
			});
		}

		private void Choice_PropertyChanged(object? Sender, PropertyChangedEventArgs Args)
		{
			if (Args.PropertyName == nameof(ThingNameChoice.IsChosen))
			{
				this.AllowCommand.NotifyCanExecuteChanged();
				this.OnPropertyChanged(nameof(this.ShowsFutureNames));
				this.OnPropertyChanged(nameof(this.ToggleAllText));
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
		/// it needs them. A message copy that no longer waits shows what was answered.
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

				bool Waits = await ThingAccessNotifications.IsWaitingAsync(MessageCopy);
				if (!Waits)
					await this.ShowAnsweredAsync(MessageCopy);

				await this.ShowRequestAsync(MessageCopy);

				if (Waits && MessageCopy.Kind != ThingAccessKind.Connect && ReferenceEquals(MessageCopy, this.request))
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
		/// The user can't answer until the message copy is shown, with the node's name. Runs on the main thread.
		/// </summary>
		/// <param name="MessageCopy">The message copy.</param>
		/// <returns>If the page now answers the message copy.</returns>
		private bool UseMessageCopy(ThingAccessRequest MessageCopy)
		{
			if (this.request is null || !this.request.IsPushCopy || this.IsAnswering)
				return false;

			this.IsReady = false;
			this.request = MessageCopy;

			if (this.IsRead && this.Types.Count == 0)
			{
				this.FillTypes(MessageCopy);
				this.HasTypes = this.Types.Count > 0;
			}

			this.IsLoadingNames = this.IsRead || this.IsControl;
			this.IsArriving = false;
			this.UpdateLost();
			this.AllowCommand.NotifyCanExecuteChanged();
			this.DenyCommand.NotifyCanExecuteChanged();

			return true;
		}

		/// <summary>
		/// Works out if the rest of a pushed request counts as lost, and checks once more when it would. Runs on the main
		/// thread.
		/// </summary>
		private void UpdateLost()
		{
			ThingAccessRequest? Request = this.request;

			if (Request is null || Request.CanBeAnswered || this.IsAnswered)
			{
				this.CancelLostCheck();
				this.IsLost = false;
				return;
			}

			DateTime Now = DateTime.UtcNow;
			DateTime? LostAt = ThingAccessNotifications.LostAtUtc(Request);

			if (LostAt is DateTime At && At <= Now)
			{
				this.CancelLostCheck();
				this.IsLost = true;
				return;
			}

			this.IsLost = false;

			DateTime? CheckAt = LostAt ?? (this.IsConnected ? Now + ThingAccessNotifications.LostWait : (DateTime?)null);
			if (CheckAt is DateTime When)
				this.ScheduleLostCheck(When - Now);
		}

		/// <summary>
		/// Checks once, after a while, if the rest of a pushed request counts as lost.
		/// </summary>
		/// <param name="Delay">How long to wait.</param>
		private void ScheduleLostCheck(TimeSpan Delay)
		{
			this.CancelLostCheck();

			CancellationTokenSource Cancel = new();
			this.lostCheck = Cancel;
			_ = this.CheckLostLaterAsync(Delay + TimeSpan.FromSeconds(1), Cancel.Token);
		}

		/// <summary>
		/// Waits, and then works out again if the rest of a pushed request counts as lost.
		/// </summary>
		/// <param name="Delay">How long to wait.</param>
		/// <param name="Cancel">Stops the wait when the page closes or the question comes.</param>
		/// <returns>A task that completes when the check is done or stopped.</returns>
		private async Task CheckLostLaterAsync(TimeSpan Delay, CancellationToken Cancel)
		{
			try
			{
				await Task.Delay(Delay, Cancel);
				MainThread.BeginInvokeOnMainThread(this.UpdateLost);
			}
			catch (OperationCanceledException)
			{
				// The page closed, or the question came.
			}
		}

		/// <summary>
		/// Stops a check that waits.
		/// </summary>
		private void CancelLostCheck()
		{
			CancellationTokenSource? Cancel = this.lostCheck;
			this.lostCheck = null;

			if (Cancel is not null)
			{
				Cancel.Cancel();
				Cancel.Dispose();
			}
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
		/// <param name="Answer">The answer.</param>
		/// <returns>The line.</returns>
		private string DescribeAllow(ThingAccessRequest Request, ThingAccessAnswer Answer)
		{
			ThingAccessScope Scope = Answer.Scope;
			string? SubjectKey = ThingAccessTexts.SubjectKey(Scope);
			string Argument = ThingAccessRules.IsTokenScope(Scope)
				? ThingAccessTexts.ShortTokenName(Answer.Token ?? string.Empty)
				: ThingAccessRequest.DomainOf(Request.RemoteJid);
			string Subject = SubjectKey is null ? this.RemoteName : ServiceRef.Localizer[SubjectKey, Argument];

			return ServiceRef.Localizer[ThingAccessTexts.AllowDetailsKey(Request.Kind), Subject, this.ThingName];
		}

		/// <summary>
		/// Writes a choice of who the answer applies to.
		/// </summary>
		/// <param name="Scope">Who the answer applies to.</param>
		/// <param name="RemoteName">The name of the one who asks.</param>
		/// <param name="RemoteJid">The address of the one who asks.</param>
		/// <param name="TokenName">The token's name, for a token scope, or null.</param>
		/// <returns>The choice, in words.</returns>
		private static string DescribeScope(ThingAccessScope Scope, string RemoteName, string RemoteJid, string? TokenName)
		{
			string Argument = Scope switch
			{
				ThingAccessScope.Domain => ThingAccessRequest.DomainOf(RemoteJid),
				ThingAccessScope.User or ThingAccessScope.Service or ThingAccessScope.Device => TokenName ?? string.Empty,
				_ => RemoteName
			};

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
