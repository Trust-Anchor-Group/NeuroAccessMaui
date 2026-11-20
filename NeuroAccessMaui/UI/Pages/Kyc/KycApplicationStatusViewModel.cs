using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.CustomPermissions;
using NeuroAccessMaui.Models;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.Kyc.Models;
using NeuroAccessMaui.Services.Kyc.ViewModels;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.Tag;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.QR;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Applications.Applications;
using NeuroAccessMaui.UI.Pages.Contacts.MyContacts;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using NeuroAccessMaui.UI.Pages.Wallet.ServiceProviders;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Contracts.EventArguments;
using Waher.Persistence;
using Waher.Security;
using IServiceProvider = Waher.Networking.XMPP.Contracts.IServiceProvider;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// View model for the status page of an application for a Personal ID.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The page says where the application is, in the same states as the ID card on Home (<see cref="KycStatusRules"/>).
	/// While it is checked, it shows a timeline, the people who confirm the user when the provider has peer review on, and
	/// lets the user withdraw it. When the reviewer asks for changes, it lists one item per detail or photo, or shows the
	/// reviewer's message on its own (<see cref="KycNeedsChanges"/>), and counts what is left to change.
	/// </para>
	/// <para>
	/// The latest load wins (<see cref="KycLoadSequence"/>): a load reads everything into locals, and only the latest one
	/// shows what it read. Withdraw, asking someone to confirm the user, and fixing a detail act on the application the page
	/// showed when it was drawn, never on what a later load may read.
	/// </para>
	/// <para>
	/// The provider's peer review setting comes from the broker's application attributes: <c>peerReview</c> and
	/// <c>nrReviewers</c>, which <see cref="IXmppService.GetIdApplicationAttributes"/> reads.
	/// </para>
	/// </remarks>
	public partial class KycApplicationStatusViewModel : BaseViewModel
	{
		private readonly KycProcessNavigationArgs? navigationArguments;
		private readonly IAuthenticationService authenticationService;
		private readonly KycLoadSequence loads = new KycLoadSequence();
		private KycReference? shownReference;
		private KycApplicationStatus? shownStatus;
		private KycStatusState shownState = KycStatusState.NotSent;
		private string? shownApplicationId;
		private string? shownSentApplicationId;
		private int? fixesLeft;
		private ServiceProviderWithLegalId[]? suggestedReviewers;
		private bool hasAppeared;
		private bool isSubscribed;

		/// <summary>
		/// Initializes a new instance of the <see cref="KycApplicationStatusViewModel"/> class.
		/// </summary>
		public KycApplicationStatusViewModel()
		{
			this.navigationArguments = ServiceRef.NavigationService.PopLatestArgs<KycProcessNavigationArgs>();
			this.authenticationService = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
		}

		/// <summary>
		/// Gets the steps of the timeline: sent, being checked, and the ID is ready.
		/// </summary>
		public ObservableCollection<KycApplicationStatusRow> StatusRows { get; } = new ObservableCollection<KycApplicationStatusRow>();

		/// <summary>
		/// Gets the details and photos the reviewer asked the user to change.
		/// </summary>
		public ObservableCollection<KycReviewIssueItem> Issues { get; } = new ObservableCollection<KycReviewIssueItem>();

		/// <summary>
		/// Gets or sets a value indicating whether the status is being read for the first time.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowContent))]
		[NotifyPropertyChangedFor(nameof(ShowFooter))]
		private bool isLoading = true;

		/// <summary>
		/// Gets a value indicating whether the status is shown.
		/// </summary>
		public bool ShowContent => !this.IsLoading;

		/// <summary>
		/// Gets or sets a value indicating whether the status could not be read, so the page offers to try again.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowChip))]
		[NotifyPropertyChangedFor(nameof(ShowFooter))]
		private bool isError;

		/// <summary>
		/// Gets a value indicating whether the status chip is shown, which it is unless the status could not be read.
		/// </summary>
		public bool ShowChip => !this.IsError;

		/// <summary>
		/// Gets a value indicating whether the footer with the main action is shown.
		/// </summary>
		public bool ShowFooter => !this.IsLoading && !this.IsError;

		/// <summary>
		/// Gets or sets the stable key of the state, which tells the states apart for automation. It is empty until the
		/// status has been read.
		/// </summary>
		[ObservableProperty]
		private string stateKey = string.Empty;

		/// <summary>
		/// Gets or sets the text of the status chip.
		/// </summary>
		[ObservableProperty]
		private string chipText = string.Empty;

		/// <summary>
		/// Gets or sets the tint of the status chip.
		/// </summary>
		[ObservableProperty]
		private Tint chipTint = Tint.Blue;

		/// <summary>
		/// Gets or sets the heading of the page, which says what happens with the application.
		/// </summary>
		[ObservableProperty]
		private string titleText = string.Empty;

		/// <summary>
		/// Gets or sets the line under the heading.
		/// </summary>
		[ObservableProperty]
		private string descriptionText = string.Empty;

		/// <summary>
		/// Gets or sets the reviewer's message, in quotes, when the page shows it on its own.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasMessage))]
		private string? messageText;

		/// <summary>
		/// Gets a value indicating whether the reviewer's message is shown.
		/// </summary>
		public bool HasMessage => !string.IsNullOrWhiteSpace(this.MessageText);

		/// <summary>
		/// Gets or sets a value indicating whether the page lists details to change.
		/// </summary>
		[ObservableProperty]
		private bool hasIssues;

		/// <summary>
		/// Gets or sets a value indicating whether the timeline is shown.
		/// </summary>
		[ObservableProperty]
		private bool showTimeline;

		/// <summary>
		/// Gets or sets a value indicating whether the people who confirm the user are shown.
		/// </summary>
		[ObservableProperty]
		private bool showPeers;

		/// <summary>
		/// Gets or sets how many people have confirmed the user, of how many the provider asks for, such as "1 of 2".
		/// </summary>
		[ObservableProperty]
		private string peersCountText = string.Empty;

		/// <summary>
		/// Gets or sets what the provider asks for, with the number of people.
		/// </summary>
		[ObservableProperty]
		private string peersDescription = string.Empty;

		/// <summary>
		/// Gets or sets a value indicating whether the provider suggests people or services that can confirm the user.
		/// </summary>
		[ObservableProperty]
		private bool hasSuggestedReviewers;

		/// <summary>
		/// Gets or sets a value indicating whether the page offers to turn on notifications, so the user hears when the
		/// application is decided.
		/// </summary>
		[ObservableProperty]
		private bool showNotifications;

		/// <summary>
		/// Gets or sets a value indicating whether the user can withdraw the application.
		/// </summary>
		[ObservableProperty]
		private bool canWithdraw;

		/// <summary>
		/// Gets or sets the text of the main action.
		/// </summary>
		[ObservableProperty]
		private string primaryActionText = string.Empty;

		/// <summary>
		/// Gets or sets the main action, which follows the state.
		/// </summary>
		[ObservableProperty]
		private KycStatusAction primaryAction = KycStatusAction.SeeWhatYouSent;

		/// <summary>
		/// Gets or sets how many details are left to change before the application can be sent again, such as "2 things
		/// left to fix".
		/// </summary>
		[ObservableProperty]
		private string fixesLeftText = string.Empty;

		/// <summary>
		/// Gets or sets a value indicating whether the footer says how many details are left to change.
		/// </summary>
		[ObservableProperty]
		private bool hasFixesLeft;

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			ServiceRef.XmppService.IdentityApplicationChanged += this.XmppService_IdentityApplicationChanged;
			ServiceRef.KycService.ApplicationReviewUpdated += this.KycService_ApplicationReviewUpdated;
			ServiceRef.TagProfile.Changed += this.TagProfile_Changed;
			this.isSubscribed = true;

			await this.LoadAsync(false);

			// A peer review the user chose to add later is offered here too.
			_ = ServiceRef.ContractOrchestratorService.OfferPendingPeerReviewsAsync();
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			// Coming back from the form, the application may have been changed or sent again, and coming back from the
			// phone's settings, notifications may have been turned on.
			if (this.hasAppeared)
				await this.LoadAsync(true);

			this.hasAppeared = true;
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			if (this.isSubscribed)
			{
				ServiceRef.XmppService.IdentityApplicationChanged -= this.XmppService_IdentityApplicationChanged;
				ServiceRef.KycService.ApplicationReviewUpdated -= this.KycService_ApplicationReviewUpdated;
				ServiceRef.TagProfile.Changed -= this.TagProfile_Changed;
				this.isSubscribed = false;
			}

			await base.OnDisposeAsync();
		}

		/// <summary>
		/// Runs the main action of the state.
		/// </summary>
		[RelayCommand]
		private async Task PrimaryActionAsync()
		{
			try
			{
				switch (this.PrimaryAction)
				{
					case KycStatusAction.ShowId:
						await this.OpenApprovedIdentityAsync();
						break;

					case KycStatusAction.ApplyAgain:
						await this.ReturnToApplicationsAsync();
						break;

					case KycStatusAction.TryAgain:
						await this.LoadAsync(true);
						break;

					case KycStatusAction.SeeWhatYouSent when this.IsAdoptedApplicationShown:
						await this.OpenSentIdentityAsync();
						break;

					default:
						await this.OpenFormAsync(null);
						break;
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Reads the status again, after it could not be read.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task TryAgainAsync()
		{
			await this.LoadAsync(true);
		}

		/// <summary>
		/// Opens the form at a detail the reviewer asked the user to change.
		/// </summary>
		/// <param name="Item">The detail.</param>
		[RelayCommand]
		private async Task FixIssueAsync(KycReviewIssueItem? Item)
		{
			if (Item is null || !Item.CanOpen)
				return;

			try
			{
				await this.OpenFormAsync(Item.Mapping);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Asks to turn on notifications. When the user has said no before, the phone's settings are offered.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task TurnOnNotificationsAsync()
		{
			try
			{
				bool Allowed = await ServiceRef.PermissionService.CheckNotificationPermissionAsync();
				await ServiceRef.SettingsService.SaveState(Constants.Settings.PushNotificationAsked, true);
				this.ShowNotifications = KycStatusRules.ShowsNotificationsOffer(this.shownState, Allowed, CanAskForNotifications);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Asks someone in the user's contacts, who has a digital ID, to confirm the user's details.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task AskContactAsync()
		{
			try
			{
				IEnumerable<ContactInfo> All = await Database.Find<ContactInfo>();
				List<ContactInfo> WithId = All.Where(Contact => !string.IsNullOrEmpty(Contact.LegalId?.Value)).ToList();

				TaskCompletionSource<ContactInfoModel?> Selected = new();
				ContactListNavigationArgs Args = new(ServiceRef.Localizer[nameof(AppResources.KycPickPeer)], Selected)
				{
					CanScanQrCode = true,
					Contacts = WithId
				};

				await ServiceRef.NavigationService.GoToAsync(nameof(MyContactsPage), Args, BackMethod.Pop);

				ContactInfoModel? Contact = await Selected.Task;
				string? LegalId = Contact?.LegalId?.Value;
				if (string.IsNullOrEmpty(LegalId))
					return;

				await this.SendPeerReviewRequestAsync(LegalId, Contact?.FriendlyName, null);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Asks someone to confirm the user's details by scanning the code of their ID.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ScanPeerAsync()
		{
			try
			{
				IdentityReference? Scan = await QrCode.GetQrService().ScanIdentityAsync(nameof(AppResources.KycScanPeerCode));
				if (Scan is null)
					return;

				await this.SendPeerReviewRequestAsync(Scan.Identifier, await NameOfAsync(Scan), null);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Shows the people and services the provider suggests to confirm the user, and asks the one the user picks.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task SuggestedReviewersAsync()
		{
			try
			{
				if (this.suggestedReviewers is null)
					await this.LoadSuggestedReviewersAsync();

				ServiceProviderWithLegalId[] Suggested = this.suggestedReviewers ?? Array.Empty<ServiceProviderWithLegalId>();
				if (Suggested.Length == 0)
					return;

				ServiceProvidersNavigationArgs NavigationArgs = new(Suggested,
					ServiceRef.Localizer[nameof(AppResources.KycSuggestedReviewersTitle)],
					ServiceRef.Localizer[nameof(AppResources.SelectServiceProviderPeerReview)]);
				await ServiceRef.NavigationService.GoToAsync(nameof(ServiceProvidersPage), NavigationArgs, BackMethod.Pop);

				if (NavigationArgs.ServiceProvider is null)
					return;

				IServiceProvider? Provider = await NavigationArgs.ServiceProvider.Task;
				if (Provider is not ServiceProviderWithLegalId Reviewer || string.IsNullOrEmpty(Reviewer.LegalId))
					return;

				Func<Task<bool>>? SelectService = Reviewer.External
					? null
					: () => ServiceRef.NetworkService.TryRequest(async () => await ServiceRef.XmppService.SelectPeerReviewService(Reviewer.Id, Reviewer.Type));

				await this.SendPeerReviewRequestAsync(Reviewer.LegalId, Reviewer.Name, SelectService);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Withdraws the application the page shows, after the user confirms and enters the PIN. If the application changed
		/// while the user confirmed, nothing is withdrawn and the page shows it as it is now.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task WithdrawAsync()
		{
			KycReference? Reference = this.shownReference;
			string? ApplicationId = this.shownSentApplicationId;
			if (!this.CanWithdraw || Reference is null || string.IsNullOrWhiteSpace(ApplicationId))
				return;

			KycWithdrawOutcome Outcome = await KycApplicationWithdrawal.WithdrawAsync(Reference, ApplicationId);
			if (Outcome is KycWithdrawOutcome.Withdrawn or KycWithdrawOutcome.Changed)
				await this.LoadAsync(true);
		}

		/// <summary>
		/// Sends a request to confirm the user's details to someone with a digital ID, for the application the page shows.
		/// The request is signed with the user's keys, so the user confirms it once with the PIN first.
		/// </summary>
		/// <param name="ReviewerId">The legal ID of the person or service asked.</param>
		/// <param name="ReviewerName">Their name, if known, for the PIN line and the confirmation.</param>
		/// <param name="BeforeSending">Runs after the PIN and before the request is sent, such as choosing the reviewing
		/// service. The request is not sent when it returns false.</param>
		private async Task SendPeerReviewRequestAsync(string? ReviewerId, string? ReviewerName, Func<Task<bool>>? BeforeSending)
		{
			string? ShownApplicationId = this.shownSentApplicationId;
			LegalIdentity? ToReview = KycApplicationWithdrawal.SentApplicationOf(this.shownReference);
			if (ToReview is null || string.IsNullOrEmpty(ReviewerId) || !KycWithdrawRules.SameApplication(ToReview.Id, ShownApplicationId))
				return;

			bool Named = !string.IsNullOrWhiteSpace(ReviewerName);
			string Details = Named
				? ServiceRef.Localizer[nameof(AppResources.KycAskPeerPinDetails), ReviewerName!]
				: ServiceRef.Localizer[nameof(AppResources.KycAskPeerPinDetailsUnnamed)];

			if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.RequestPeerReview, true, Details))
				return;

			// The application may have been decided, or replaced, while the user entered the PIN.
			if (!KycWithdrawRules.SameApplication(ServiceRef.TagProfile.IdentityApplication?.Id, ToReview.Id))
			{
				await ServiceRef.ToastService.ShowTextAsync(L(nameof(AppResources.KycApplicationChangedWhileConfirming)));
				await this.LoadAsync(true);
				return;
			}

			try
			{
				if (BeforeSending is not null && !await BeforeSending())
					return;

				await ServiceRef.XmppService.PetitionPeerReviewId(ReviewerId, ToReview, Guid.NewGuid().ToString(),
					ServiceRef.Localizer[nameof(AppResources.CouldYouPleaseReviewMyIdentityInformation)]);

				string Sent = Named
					? ServiceRef.Localizer[nameof(AppResources.KycAskPeerSent), ReviewerName!]
					: ServiceRef.Localizer[nameof(AppResources.KycAskPeerSentUnnamed)];
				await ServiceRef.ToastService.ShowTextAsync(Sent);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Gets the name of a person whose ID code was scanned: from their identity, or else from the contacts.
		/// </summary>
		/// <param name="Scan">The scanned ID code.</param>
		/// <returns>The name, or null when it is not known.</returns>
		private static async Task<string?> NameOfAsync(IdentityReference Scan)
		{
			string Name = Scan.Identity is null ? string.Empty : ContactInfo.GetFullName(Scan.Identity);
			if (!string.IsNullOrWhiteSpace(Name))
				return Name.Trim();

			try
			{
				ContactInfo? Contact = await ContactInfo.FindByLegalId(Scan.Identifier);
				return Contact is not null && !string.IsNullOrWhiteSpace(Contact.FriendlyName) ? Contact.FriendlyName : null;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		/// <summary>
		/// Opens the form of the application the page shows, at a detail when one is given.
		/// </summary>
		/// <param name="Mapping">The mapping of the detail to open, or null to open the form where it resumes.</param>
		private async Task OpenFormAsync(string? Mapping)
		{
			KycReference? Reference = this.shownReference;
			if (Reference is null)
			{
				await this.ReturnToApplicationsAsync();
				return;
			}

			KycProcessNavigationArgs Args = new KycProcessNavigationArgs(Reference)
			{
				OpenMapping = Mapping
			};

			await ServiceRef.NavigationService.GoToAsync(nameof(KycProcessPage), Args);
		}

		/// <summary>
		/// Gets a value indicating whether the application shown was taken over from the server rather than sent from this
		/// application's form, so the form's values are not what was sent.
		/// </summary>
		private bool IsAdoptedApplicationShown =>
			KycWithdrawRules.SameApplication(this.shownReference?.AdoptedIdentityId, this.shownApplicationId);

		/// <summary>
		/// Shows what was sent as the server holds it, for an application taken over from the server.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task OpenSentIdentityAsync()
		{
			string? ApplicationId = this.shownApplicationId;
			if (string.IsNullOrWhiteSpace(ApplicationId))
				return;

			LegalIdentity Identity = await ServiceRef.XmppService.GetLegalIdentity(ApplicationId);
			await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage), new ViewIdentityNavigationArgs(Identity));
		}

		private async Task OpenApprovedIdentityAsync()
		{
			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			if (Identity?.State == IdentityState.Approved)
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage), new ViewIdentityNavigationArgs(Identity));
				return;
			}

			string? ActiveIdentityId = this.shownStatus?.ActiveIdentityId ?? this.shownReference?.GetActiveApplicationIdentityId();

			if (!string.IsNullOrWhiteSpace(ActiveIdentityId) &&
				(Identity is null || !string.Equals(Identity.Id, ActiveIdentityId, StringComparison.OrdinalIgnoreCase)))
			{
				try
				{
					Identity = await ServiceRef.XmppService.GetLegalIdentity(ActiveIdentityId);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			}

			if (Identity is not null)
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage), new ViewIdentityNavigationArgs(Identity));
				return;
			}

			await this.ReturnToApplicationsAsync();
		}

		private async Task ReturnToApplicationsAsync()
		{
			await ServiceRef.NavigationService.PopToRootAsync();

			if (ServiceRef.NavigationService.CurrentPage is not ApplicationsPage)
			{
				if (ServiceRef.NavigationService.CurrentPage is KycProcessPage or KycTravelDocumentPage or KycApplicationStatusPage)
				{
					await ServiceRef.NavigationService.SetRootAsync(nameof(ApplicationsPage));
					return;
				}

				await ServiceRef.NavigationService.GoToAsync(nameof(ApplicationsPage));
			}
		}

		/// <summary>
		/// Reads the status again when the server says the application changed. An application that was approved, or whose
		/// final ID was made, returns the user to ID applications, as the form did before.
		/// </summary>
		private async Task XmppService_IdentityApplicationChanged(object? Sender, LegalIdentityEventArgs E)
		{
			// The server ends an application the user withdrew here as rejected or obsoleted, before the withdrawal has
			// finished. That is not a decision by the provider, and the withdrawal reads the status again when it is done.
			if (ServiceRef.KycService.UserWithdrawals.IsUserWithdrawal(E.Identity.Id,
				E.Identity.State is IdentityState.Rejected or IdentityState.Obsoleted, DateTime.UtcNow))
			{
				return;
			}

			await MainThread.InvokeOnMainThreadAsync(async () =>
			{
				KycReference? Shown = this.shownReference;
				if (Shown is not null && Shown.MatchesIdentityId(E.Identity.Id))
				{
					if (E.Identity.State == IdentityState.Approved)
					{
						await this.ReturnToApplicationsAsync();
						return;
					}

					KycReference? Latest = await ServiceRef.KycService.FindReferenceByIdentityIdAsync(E.Identity.Id);
					if (E.Identity.State == IdentityState.Created &&
						Latest is not null &&
						Latest.IsFinalIdentity(E.Identity.Id) &&
						!string.IsNullOrWhiteSpace(Latest.PreviewIdentityId))
					{
						await this.ReturnToApplicationsAsync();
						return;
					}
				}

				await this.LoadAsync(true);
			});
		}

		/// <summary>
		/// Reads the status again when the number of people who have confirmed the user changes, so the state and the count
		/// stay current.
		/// </summary>
		private void TagProfile_Changed(object? Sender, PropertyChangedEventArgs Args)
		{
			if (Args.PropertyName != nameof(ITagProfile.NrReviews))
				return;

			MainThread.BeginInvokeOnMainThread(async () =>
			{
				try
				{
					await this.LoadAsync(true);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			});
		}

		private void KycService_ApplicationReviewUpdated(object? Sender, ApplicationReviewEventArgs E)
		{
			MainThread.BeginInvokeOnMainThread(async () =>
			{
				try
				{
					await this.LoadAsync(true);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			});
		}

		/// <summary>
		/// Loads the application status from the KYC reference and the profile identities. Everything is read into locals
		/// first, and only shown when no newer load has started meanwhile.
		/// </summary>
		/// <param name="ReloadReference">Whether to read the latest saved copy of the reference, so updates received while the
		/// page was open are shown.</param>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task LoadAsync(bool ReloadReference)
		{
			int Load = this.loads.Begin();
			this.SetIsBusy(true);
			try
			{
				IdentityApplicationGateDecision? Decision = null;
				KycReference? Reference = this.shownReference ?? this.navigationArguments?.Reference;

				if (ReloadReference && Reference is not null)
					Reference = await ReloadReferenceAsync(Reference);

				if (Reference is null)
				{
					Decision = await ServiceRef.IdentityApplicationGateService.EvaluateAsync();
					Reference = Decision.Reference;
				}

				LegalIdentity? ProfileApplication = ServiceRef.TagProfile.IdentityApplication;
				KycApplicationStatus Status = KycApplicationStatusResolver.Resolve(Reference, ServiceRef.TagProfile.LegalIdentity, ProfileApplication);
				IdCardApplicationStatus ResolvedStatus = IdCardStateMapper.StatusFromName(Status.Kind.ToString());
				bool IsDirect = KycApplicationWithdrawal.IsDirectApplication(Reference);
				IdCardApplicationStatus ApplicationStatus = KycStatusRules.StatusOf(ResolvedStatus, IsDirect);
				int Confirmed = KycStatusRules.ConfirmedCountFor(Status.ActiveIdentityId, ProfileApplication?.Id, ServiceRef.TagProfile.NrReviews);
				KycStatusState State = Decision?.Route == IdentityApplicationRoute.ShowApprovedIdentity
					? KycStatusState.Approved
					: KycStatusRules.StateOf(ApplicationStatus, Reference?.ApplicationReview, Confirmed);

				(KycNeedsChangesList NeedsChanges, int? Left) = State is KycStatusState.NeedsChanges or KycStatusState.NotApproved
					? await BuildNeedsChangesAsync(Reference)
					: (KycNeedsChangesList.Empty, (int?)null);

				string? SentApplicationId = KycApplicationWithdrawal.SentApplicationOf(Reference)?.Id;
				bool MayWithdraw = KycApplicationWithdrawal.MayWithdraw(Reference);
				bool OffersNotifications = KycStatusRules.ShowsNotificationsOffer(State, await NotificationsAllowedAsync(), CanAskForNotifications);

				if (!this.loads.IsLatest(Load))
					return;

				this.shownReference = Reference;
				this.shownStatus = Status;
				this.shownState = State;
				this.shownApplicationId = Status.ActiveIdentityId;
				this.shownSentApplicationId = SentApplicationId;
				this.fixesLeft = State == KycStatusState.NeedsChanges ? Left : null;

				this.IsError = false;
				this.ApplyState(State, NeedsChanges, Confirmed, MayWithdraw, OffersNotifications);

				if (KycStatusRules.ShowsPeerReview(State, true, 1) && SentApplicationId is not null)
					_ = this.LoadPeerReviewAsync(State, Load);
				else
					this.ShowPeers = false;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);

				if (this.loads.IsLatest(Load))
					this.ApplyError();
			}
			finally
			{
				// An older load leaves the page to the newer one, which shows the page when it is done.
				if (this.loads.IsLatest(Load))
				{
					this.IsLoading = false;
					this.SetIsBusy(false);
				}
			}
		}

		/// <summary>
		/// Reads the saved copy of the application on the phone, which follows the server while the page shows an older copy.
		/// </summary>
		/// <param name="Current">The copy the page has.</param>
		/// <returns>The saved copy, or the page's copy when no saved copy is found.</returns>
		private static async Task<KycReference> ReloadReferenceAsync(KycReference Current)
		{
			if (!string.IsNullOrEmpty(Current.ObjectId))
			{
				KycReference? Saved = await Database.TryLoadObject<KycReference>(Current.ObjectId);
				if (Saved is not null)
					return Saved;
			}

			string? IdentityId = Current.GetActiveApplicationIdentityId();
			if (string.IsNullOrWhiteSpace(IdentityId))
				return Current;

			KycReference? Latest = await ServiceRef.KycService.FindReferenceByIdentityIdAsync(IdentityId);
			if (Latest is null || !string.Equals(Latest.ObjectId, Current.ObjectId, StringComparison.Ordinal))
				return Current;

			return Latest;
		}

		/// <summary>
		/// Lists what the reviewer asked the user to change, with the names the form uses for the details, and counts what
		/// is left to change.
		/// </summary>
		/// <param name="Reference">The application on the phone.</param>
		/// <returns>The details to change, or the reviewer's message, and how many details are left to change, or null when
		/// that is not known.</returns>
		private static async Task<(KycNeedsChangesList List, int? Left)> BuildNeedsChangesAsync(KycReference? Reference)
		{
			ApplicationReview? Review = Reference?.ApplicationReview;
			if (Review is null || Reference is null)
				return (KycNeedsChangesList.Empty, (int?)null);

			KycProcess? Process = null;
			try
			{
				Process = await Reference.GetProcess(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			KycNeedsChangesList List = KycNeedsChanges.Build(
				Review,
				Mapping => Process is null ? null : FindFieldLabel(Process, Mapping),
				Mapping => Process?.IsMappingEditable(Mapping) == true,
				Quote);

			int? Left = Process is null ? (int?)null : FixesLeftOf(List, Process, Reference);
			return (List, Left);
		}

		/// <summary>
		/// Counts the details the reviewer named, that the form can open, and that the user has not changed since the review.
		/// </summary>
		/// <param name="List">What the reviewer asked the user to change.</param>
		/// <param name="Process">The form.</param>
		/// <param name="Reference">The application on the phone, with its saved values and the fingerprints of the values
		/// that were reviewed.</param>
		/// <returns>The number left, or null when the app kept no fingerprints for this application's review.</returns>
		private static int? FixesLeftOf(KycNeedsChangesList List, KycProcess Process, KycReference Reference)
		{
			if (!List.HasItems ||
				Reference.ReviewedFieldFingerprints is null ||
				!KycWithdrawRules.SameApplication(Reference.ReviewedIdentityId, Reference.GetActiveApplicationIdentityId()))
			{
				return null;
			}

			IEnumerable<KeyValuePair<string, string?>> Values = (Reference.Fields ?? Array.Empty<KycFieldValue>())
				.Where(Field => Field is not null && !string.IsNullOrWhiteSpace(Field.FieldId))
				.Select(Field => new KeyValuePair<string, string?>(Field.FieldId, Field.Value));
			HashSet<string> Changed = KycReviewFingerprints.ChangedFields(Reference.ReviewedFieldFingerprints, Values);

			return KycFixProgress.Left(List.Items, FieldMappingsOf(Process), Changed);
		}

		/// <summary>
		/// Lists the mappings of each field of the form, by field identifier.
		/// </summary>
		/// <param name="Process">The form.</param>
		/// <returns>The mappings of each field.</returns>
		private static IEnumerable<KeyValuePair<string, IReadOnlyCollection<string>>> FieldMappingsOf(KycProcess Process)
		{
			foreach (KycPage Page in Process.Pages)
			{
				IEnumerable<ObservableKycField> Fields = Page.AllFields.Concat(Page.AllSections.SelectMany(Section => Section.AllFields));
				foreach (ObservableKycField Field in Fields)
				{
					IReadOnlyCollection<string> Mappings = Field.Mappings.Select(Map => Map.Key).ToList();
					yield return new KeyValuePair<string, IReadOnlyCollection<string>>(Field.Id, Mappings);
				}
			}
		}

		/// <summary>
		/// Finds the label the form uses for a detail.
		/// </summary>
		/// <param name="Process">The form.</param>
		/// <param name="Mapping">The mapping of the detail. A birth date stands for its three parts.</param>
		/// <returns>The label, or null when the form has no such detail.</returns>
		private static string? FindFieldLabel(KycProcess Process, string Mapping)
		{
			List<ObservableKycField> Fields = Process.Pages
				.SelectMany(Page => Page.AllFields.Concat(Page.AllSections.SelectMany(Section => Section.AllFields)))
				.Where(Field => !string.IsNullOrWhiteSpace(Field.Label?.Text))
				.ToList();

			// The field with the very mapping names the detail best; otherwise the field the form opens for it.
			ObservableKycField? Field = Fields.FirstOrDefault(Candidate =>
					Candidate.Mappings.Any(Map => string.Equals(Map.Key, Mapping, StringComparison.OrdinalIgnoreCase))) ??
				Fields.FirstOrDefault(Candidate => Candidate.Mappings.Any(Map => KycMappingMatcher.Matches(Mapping, Map.Key)));

			return Field?.Label?.Text;
		}

		/// <summary>
		/// Puts the reviewer's words in quotes, so the user sees they come from the provider.
		/// </summary>
		/// <param name="Text">The reviewer's words.</param>
		/// <returns>The words in quotes.</returns>
		private static string Quote(string Text)
		{
			return ServiceRef.Localizer[nameof(AppResources.KycQuotedReason), false, Text];
		}

		/// <summary>
		/// Gets if the phone can ask the user to allow notifications.
		/// </summary>
		private static bool CanAskForNotifications =>
			DeviceInfo.Platform == DevicePlatform.Android || DeviceInfo.Platform == DevicePlatform.iOS;

		/// <summary>
		/// Gets if the app may show notifications. When that can't be read, it counts as allowed, so the page doesn't offer
		/// something it can't check.
		/// </summary>
		/// <returns>If notifications are allowed.</returns>
		private static async Task<bool> NotificationsAllowedAsync()
		{
			if (!CanAskForNotifications)
				return true;

			try
			{
				return await Microsoft.Maui.ApplicationModel.Permissions.CheckStatusAsync<NotificationPermission>() ==
					Microsoft.Maui.ApplicationModel.PermissionStatus.Granted;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return true;
			}
		}

		/// <summary>
		/// Shows a state: the chip, the heading, the timeline, what to change, and the actions.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <param name="NeedsChanges">What the reviewer asked the user to change, if anything.</param>
		/// <param name="Confirmed">How many people have confirmed the application shown.</param>
		/// <param name="MayWithdraw">If the application can be withdrawn now.</param>
		/// <param name="OffersNotifications">If the page offers to turn on notifications.</param>
		private void ApplyState(KycStatusState State, KycNeedsChangesList NeedsChanges, int Confirmed, bool MayWithdraw, bool OffersNotifications)
		{
			this.StateKey = KycStatusRules.KeyOf(State);
			this.ChipTint = KycStatusRules.TintOf(State);
			this.PrimaryAction = KycStatusRules.ActionOf(State);
			this.CanWithdraw = MayWithdraw;
			this.ShowNotifications = OffersNotifications;

			(string Chip, string Title, string Description) = this.TextsOf(State, NeedsChanges, Confirmed);
			this.ChipText = Chip;
			this.TitleText = Title;
			this.DescriptionText = Description;
			this.PrimaryActionText = this.ActionTextOf(State);

			this.Issues.Clear();
			foreach (KycReviewIssueItem Item in NeedsChanges.Items)
				this.Issues.Add(WithAction(Item));
			this.HasIssues = this.Issues.Count > 0;
			this.MessageText = NeedsChanges.ShowsMessageOnly && NeedsChanges.Message is not null ? Quote(NeedsChanges.Message) : null;

			this.ApplyFixesLeft();
			this.BuildTimeline(State);
		}

		/// <summary>
		/// Says how many details are left to change. The main action only opens the form, so it stays on; the form's Send
		/// waits until none is left.
		/// </summary>
		private void ApplyFixesLeft()
		{
			int Left = this.PrimaryAction == KycStatusAction.FixAndSend ? this.fixesLeft ?? 0 : 0;

			this.HasFixesLeft = Left > 0;
			this.FixesLeftText = Left switch
			{
				0 => string.Empty,
				1 => L(nameof(AppResources.KycFixesLeftOne)),
				_ => ServiceRef.Localizer[nameof(AppResources.KycFixesLeft), Left]
			};
		}

		/// <summary>
		/// Shows that the status could not be read, with a way to try again, and nothing that depends on the status.
		/// </summary>
		private void ApplyError()
		{
			this.IsError = true;
			this.fixesLeft = null;
			this.StateKey = KycStatusRules.KeyOf(KycStatusState.LoadFailed);
			this.ChipTint = KycStatusRules.TintOf(KycStatusState.LoadFailed);
			this.PrimaryAction = KycStatusRules.ActionOf(KycStatusState.LoadFailed);
			this.ChipText = string.Empty;
			this.TitleText = L(nameof(AppResources.KycStatusErrorTitle));
			this.DescriptionText = L(nameof(AppResources.KycStatusErrorBody));
			this.PrimaryActionText = L(nameof(AppResources.TryAgain));
			this.CanWithdraw = false;
			this.ShowPeers = false;
			this.ShowNotifications = false;
			this.ShowTimeline = false;
			this.HasIssues = false;
			this.MessageText = null;
			this.Issues.Clear();
			this.StatusRows.Clear();
			this.ApplyFixesLeft();
		}

		/// <summary>
		/// Gets the chip, the heading and the line under it for a state. They follow the ID card on Home.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <param name="NeedsChanges">What the reviewer asked the user to change, if anything.</param>
		/// <param name="Confirmed">How many people have confirmed the application shown.</param>
		/// <returns>The texts.</returns>
		private (string Chip, string Title, string Description) TextsOf(KycStatusState State, KycNeedsChangesList NeedsChanges, int Confirmed)
		{
			switch (State)
			{
				case KycStatusState.NotSent:
					return (L(nameof(AppResources.IdCardChipNotSent)), L(nameof(AppResources.IdCardNotSentTitle)), L(nameof(AppResources.IdCardNotSentBody)));

				case KycStatusState.WaitingForPeople:
					return (L(nameof(AppResources.IdCardChipChecking)), L(nameof(AppResources.IdCardWaitingTitle)),
						Confirmed == 1 ? L(nameof(AppResources.IdCardWaitingBodyOne)) : ServiceRef.Localizer[nameof(AppResources.IdCardWaitingBodyMany), Confirmed]);

				case KycStatusState.NeedsChanges:
					string NeedsChangesTitle = NeedsChanges.Items.Count switch
					{
						0 => L(nameof(AppResources.IdCardNeedsChangesTitle)),
						1 => L(nameof(AppResources.KycFixOneThingTitle)),
						_ => ServiceRef.Localizer[nameof(AppResources.KycFixThingsTitle), NeedsChanges.Items.Count]
					};
					string NeedsChangesBody = NeedsChanges.HasItems
						? L(nameof(AppResources.KycNeedsChangesBody))
						: L(nameof(AppResources.IdCardNeedsChangesBody));
					return (L(nameof(AppResources.IdCardChipNeedsChanges)), NeedsChangesTitle, NeedsChangesBody);

				case KycStatusState.Finishing:
					return (L(nameof(AppResources.IdCardChipFinishing)), L(nameof(AppResources.IdCardFinishingTitle)), L(nameof(AppResources.IdCardFinishingBody)));

				case KycStatusState.NotApproved:
					return (L(nameof(AppResources.IdCardChipNotApproved)), L(nameof(AppResources.IdCardNotApprovedTitle)), L(nameof(AppResources.IdCardNotApprovedBody)));

				case KycStatusState.Approved:
					return (L(nameof(AppResources.IdCardChipVerified)), L(nameof(AppResources.KycStatusApprovedTitle)), L(nameof(AppResources.KycStatusApprovedBody)));

				case KycStatusState.Expired:
					return (L(nameof(AppResources.Expired)), L(nameof(AppResources.IdCardExpiredTitle)), L(nameof(AppResources.IdCardExpiredBody)));

				case KycStatusState.Replaced:
					return (L(nameof(AppResources.IdCardChipReplaced)), L(nameof(AppResources.KycStatusReplacedTitle)), L(nameof(AppResources.KycStatusReplacedBody)));

				case KycStatusState.Blocked:
					return (L(nameof(AppResources.IdCardChipBlocked)), L(nameof(AppResources.IdCardBlockedTitle)), L(nameof(AppResources.IdCardBlockedBody)));

				default:
					return (L(nameof(AppResources.IdCardChipChecking)), L(nameof(AppResources.IdCardCheckingTitle)), L(nameof(AppResources.KycStatusCheckingBody)));
			}
		}

		/// <summary>
		/// Gives a detail to change the text of its button, and a spoken name that names the detail, such as "Change address".
		/// </summary>
		/// <param name="Item">The detail.</param>
		/// <returns>The detail with its button.</returns>
		private static KycReviewIssueItem WithAction(KycReviewIssueItem Item)
		{
			return Item.IsPhoto
				? Item.WithAction(L(nameof(AppResources.KycTakeNewPhoto)), ServiceRef.Localizer[nameof(AppResources.KycTakeNewPhotoOf), Item.Title])
				: Item.WithAction(L(nameof(AppResources.KycChangeDetail)), ServiceRef.Localizer[nameof(AppResources.KycChangeDetailOf), Item.Title]);
		}

		/// <summary>
		/// Gets the text of the main action for a state.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <returns>The text.</returns>
		private string ActionTextOf(KycStatusState State)
		{
			return State switch
			{
				KycStatusState.NotSent => L(nameof(AppResources.Continue)),
				KycStatusState.NeedsChanges => L(nameof(AppResources.KycFixAndSend)),
				KycStatusState.Approved => L(nameof(AppResources.IdCardShowMyId)),
				KycStatusState.NotApproved or KycStatusState.Replaced => L(nameof(AppResources.IdCardApplyAgain)),
				KycStatusState.Expired => L(nameof(AppResources.IdCardRenew)),
				KycStatusState.Blocked => L(nameof(AppResources.IdCardGetNewId)),
				KycStatusState.LoadFailed => L(nameof(AppResources.TryAgain)),
				_ => L(nameof(AppResources.KycSeeWhatYouSent))
			};
		}

		/// <summary>
		/// Builds the timeline of sent, being checked and ready, with the time the application was sent when it is known.
		/// </summary>
		/// <param name="State">The state.</param>
		private void BuildTimeline(KycStatusState State)
		{
			this.StatusRows.Clear();

			IReadOnlyList<KycTimelineStepState> Steps = KycStatusRules.TimelineOf(State);
			if (Steps.Count != KycStatusRules.TimelineSteps)
			{
				this.ShowTimeline = false;
				return;
			}

			string ReadyDescription = Steps[2] switch
			{
				KycTimelineStepState.Current => L(nameof(AppResources.KycTimelineFinishingBody)),
				KycTimelineStepState.Upcoming => L(nameof(AppResources.KycTimelineReadyBody)),
				_ => string.Empty
			};

			this.AddTimelineRow(L(nameof(AppResources.KycTimelineSent)), this.SentText(), Steps[0], false);
			this.AddTimelineRow(L(nameof(AppResources.IdCardChipChecking)), L(nameof(AppResources.KycApplicationStatusTimelineReviewDescription)), Steps[1], false);
			this.AddTimelineRow(L(nameof(AppResources.KycTimelineReady)), ReadyDescription, Steps[2], true);
			this.ShowTimeline = true;
		}

		private void AddTimelineRow(string Title, string Description, KycTimelineStepState State, bool IsLast)
		{
			string StateText = State switch
			{
				KycTimelineStepState.Done => L(nameof(AppResources.KycTimelineDone)),
				KycTimelineStepState.Current => L(nameof(AppResources.KycTimelineNow)),
				_ => L(nameof(AppResources.KycTimelineLater))
			};
			string Spoken = string.IsNullOrWhiteSpace(Description)
				? string.Join(", ", Title, StateText)
				: string.Join(", ", Title, StateText, Description);

			this.StatusRows.Add(new KycApplicationStatusRow(Title, Description, State, IsLast, Spoken));
		}

		/// <summary>
		/// Gets when the application shown was sent, in local time, from the application the profile holds.
		/// </summary>
		/// <returns>The time, or an empty string when it is not known.</returns>
		private string SentText()
		{
			LegalIdentity? Application = ServiceRef.TagProfile.IdentityApplication;
			string? ActiveIdentityId = this.shownApplicationId;

			if (Application is null ||
				string.IsNullOrWhiteSpace(ActiveIdentityId) ||
				!string.Equals(Application.Id, ActiveIdentityId, StringComparison.OrdinalIgnoreCase) ||
				Application.Created == DateTime.MinValue)
			{
				return string.Empty;
			}

			DateTime Local = IdCardStateMapper.ToUtc(Application.Created).ToLocalTime();
			return Local.ToString("g", LocalizationManager.Current.CurrentCulture);
		}

		/// <summary>
		/// Reads whether the provider has peer review on and how many reviewers it asks for, and shows the people who confirm
		/// the user when it does.
		/// </summary>
		/// <param name="State">The state the page shows.</param>
		/// <param name="Load">The load that asked, so an answer that comes after a newer load is dropped.</param>
		private async Task LoadPeerReviewAsync(KycStatusState State, int Load)
		{
			try
			{
				IdApplicationAttributesEventArgs Attributes = await ServiceRef.XmppService.GetIdApplicationAttributes();
				int Needed = Attributes.NrReviewers;
				bool Show = KycStatusRules.ShowsPeerReview(State, Attributes.PeerReview, Needed);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (!this.loads.IsLatest(Load))
						return;

					// The profile counts confirmations for its own application only.
					int Confirmed = KycStatusRules.ConfirmedCountFor(this.shownApplicationId, ServiceRef.TagProfile.IdentityApplication?.Id,
						ServiceRef.TagProfile.NrReviews);

					this.ShowPeers = Show && this.shownSentApplicationId is not null;
					this.PeersCountText = ServiceRef.Localizer[nameof(AppResources.KycPeersCount), Math.Min(Confirmed, Needed), Needed];
					this.PeersDescription = Needed == 1
						? L(nameof(AppResources.KycPeersDescriptionOne))
						: ServiceRef.Localizer[nameof(AppResources.KycPeersDescription), Needed];
				});

				if (Show && this.loads.IsLatest(Load))
					await this.LoadSuggestedReviewersAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (this.loads.IsLatest(Load))
						this.ShowPeers = false;
				});
			}
		}

		private async Task LoadSuggestedReviewersAsync()
		{
			await ServiceRef.NetworkService.TryRequest(async () =>
			{
				this.suggestedReviewers = await ServiceRef.XmppService.GetServiceProvidersForPeerReviewAsync();
				MainThread.BeginInvokeOnMainThread(() => this.HasSuggestedReviewers = (this.suggestedReviewers?.Length ?? 0) > 0);
			}, displayAlert: false);
		}

		private static string L(string Key)
		{
			return ServiceRef.Localizer[Key];
		}
	}
}
