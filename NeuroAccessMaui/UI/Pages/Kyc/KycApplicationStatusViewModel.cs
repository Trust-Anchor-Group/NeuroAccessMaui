using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.CustomPermissions;
using NeuroAccessMaui.Extensions;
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
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Applications.Applications;
using NeuroAccessMaui.UI.Pages.Contacts.MyContacts;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using NeuroAccessMaui.UI.Pages.Main;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Contracts.EventArguments;
using Waher.Persistence;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// View model for the status page of an application for a Personal ID.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The page says where the application is, in the same states as the ID card on Home (<see cref="KycStatusRules"/>),
	/// and, while it runs, on the same step bar as Home's application card (<see cref="KycApplicationProgress"/>). Right
	/// after sending, it only says the details are being checked, with a timeline. When the automatic check left details
	/// open (<see cref="IdCardStateMapper.LeavesDetailsOpen"/>), the application is in review and the page is compact
	/// (<see cref="KycStatusSections"/>): one card of the details, with the Not confirmed yet row and the Already confirmed
	/// row, each folded until the user unfolds it, then, as an option only, the review services the provider lists and
	/// people who know the user, and last a card of the application with rows to see what was sent, send it again without
	/// the unconfirmed details, and withdraw it. No text names the provider.
	/// While a service works, the page says so, with a way to open it again or to choose another way; a service that could
	/// not confirm the user never shows the application as turned down. When the reviewer asks for changes, it lists one item
	/// per detail or photo, or shows the reviewer's message on its own (<see cref="KycNeedsChanges"/>).
	/// </para>
	/// <para>
	/// The latest load wins (<see cref="KycLoadSequence"/>): a load reads everything into locals, and only the latest one
	/// shows what it read. Withdraw, asking someone to confirm the user, and fixing a detail act on the application the page
	/// showed when it was drawn, never on what a later load may read.
	/// </para>
	/// <para>
	/// The provider's peer review setting comes from the broker's application attributes, <c>peerReview</c> and
	/// <c>nrReviewers</c>; the review services from its list of review providers, which the server gives only for an
	/// application it holds in its database. The confirmations the server counts are the reviews added to the application.
	/// The people and services asked are kept on the phone (<see cref="KycReviewRequestStore"/>).
	/// </para>
	/// </remarks>
	public partial class KycApplicationStatusViewModel : BaseViewModel
	{
		private static readonly TimeSpan waitingFactsTimeout = TimeSpan.FromSeconds(6);

		/// <summary>
		/// How long a withdrawn application's tidy-up waits before it tries clearing the chip check once more.
		/// </summary>
		private static readonly TimeSpan withdrawTidyUpRetryDelay = TimeSpan.FromMilliseconds(500);

		private readonly KycProcessNavigationArgs? navigationArguments;
		private readonly IAuthenticationService authenticationService;
		private readonly KycLoadSequence loads = new KycLoadSequence();
		private KycReference? shownReference;
		private KycApplicationStatus? shownStatus;
		private KycStatusState shownState = KycStatusState.NotSent;
		private string? shownApplicationId;
		private string? shownSentApplicationId;
		private int? fixesLeft;

		/// <summary>
		/// If the document's chip is read again before the application that needs changes is sent, since the chip read that
		/// was sent can't go with the next application.
		/// </summary>
		private bool readsChipAgain;
		private int reviewersNeeded;
		private IdApplicationAttributesEventArgs? providerAttributes;
		private ServiceProviderWithLegalId[]? reviewServices;
		private string? reviewServicesApplicationId;
		private string? activeServicePetitionId;
		private bool activeServiceHasAddress;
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
		/// Gets the steps of the timeline.
		/// </summary>
		public ObservableCollection<KycApplicationStatusRow> StatusRows { get; } = new ObservableCollection<KycApplicationStatusRow>();

		/// <summary>
		/// Gets the details and photos the reviewer asked the user to change.
		/// </summary>
		public ObservableCollection<KycReviewIssueItem> Issues { get; } = new ObservableCollection<KycReviewIssueItem>();

		/// <summary>
		/// Gets the details and photos the automatic check could not confirm, which an operator checks, shown as chips when the
		/// user unfolds the Not confirmed yet row.
		/// </summary>
		public ObservableCollection<KycStatusDetailRow> OpenDetails { get; } = new ObservableCollection<KycStatusDetailRow>();

		/// <summary>
		/// Gets the rows of the details and photos the automatic check confirmed, shown when the user unfolds the Already
		/// confirmed row. Only details the user gave are among them, never the chat address, the device or the ID's own
		/// attributes.
		/// </summary>
		public ObservableCollection<KycStatusDetailRow> ConfirmedDetails { get; } = new ObservableCollection<KycStatusDetailRow>();

		/// <summary>
		/// Gets the review services the provider offers to confirm the user.
		/// </summary>
		public ObservableCollection<KycServiceItem> Services { get; } = new ObservableCollection<KycServiceItem>();

		/// <summary>
		/// Gets the people and services the user asked to confirm their details.
		/// </summary>
		public ObservableCollection<KycAskedItem> Asked { get; } = new ObservableCollection<KycAskedItem>();

		/// <summary>
		/// Gets or sets a value indicating whether the status is being read for the first time.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowContent))]
		[NotifyPropertyChangedFor(nameof(ShowFooter))]
		[NotifyPropertyChangedFor(nameof(ShowSentLink))]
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
		[NotifyPropertyChangedFor(nameof(ShowSentLink))]
		private bool isError;

		/// <summary>
		/// Gets a value indicating whether the status chip is shown, which it is unless the status could not be read.
		/// </summary>
		public bool ShowChip => !this.IsError;

		/// <summary>
		/// Gets a value indicating whether the footer with the main action is shown. Seeing what was sent is a quiet link in
		/// the page instead (<see cref="ShowSentLink"/>).
		/// </summary>
		public bool ShowFooter => !this.IsLoading && !this.IsError && !this.IsActionALink;

		/// <summary>
		/// Gets a value indicating whether the page shows the quiet link that opens what was sent. In review, the card of the
		/// application has a row for it instead.
		/// </summary>
		public bool ShowSentLink => !this.IsLoading && !this.IsError && this.IsActionALink && !this.IsInReview;

		/// <summary>
		/// Gets or sets a value indicating whether the state's action is a quiet link rather than the main button.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowFooter))]
		[NotifyPropertyChangedFor(nameof(ShowSentLink))]
		private bool isActionALink;

		/// <summary>
		/// Gets or sets a value indicating whether the page shows the application in review, in its compact layout: the
		/// details an operator checks as chips, and the actions as rows in a card of the application.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowSentLink))]
		private bool isInReview;

		/// <summary>
		/// Gets or sets the stable key of the state, which tells the states apart for automation. It is empty until the
		/// status has been read.
		/// </summary>
		[ObservableProperty]
		private string stateKey = string.Empty;

		/// <summary>
		/// Gets or sets a value indicating whether the step bar shows, as it does while the application is sent and not
		/// finished.
		/// </summary>
		[ObservableProperty]
		private bool showsSteps;

		/// <summary>
		/// Gets or sets the step the application is on, counted from 1, as on Home's application card.
		/// </summary>
		[ObservableProperty]
		private int stepCurrent;

		/// <summary>
		/// Gets or sets the tint of the current step, the same as the status chip's.
		/// </summary>
		[ObservableProperty]
		private Tint stepTint = Tint.Blue;

		/// <summary>
		/// Gets or sets what screen readers say for the step bar, such as "Step 3 of 4: In review".
		/// </summary>
		[ObservableProperty]
		private string stepSpokenText = string.Empty;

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
		/// Gets or sets a value indicating whether the card of the details shows, with the Not confirmed yet row, which
		/// unfolds each detail the automatic check could not confirm as a chip.
		/// </summary>
		[ObservableProperty]
		private bool showOpenDetails;

		/// <summary>
		/// Gets or sets the names of the details that are not confirmed yet under the title of the folded Not confirmed yet
		/// row, such as "Name, date of birth, photo of you and more".
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(OpenToggleDescription))]
		private string openSummaryText = string.Empty;

		/// <summary>
		/// Gets or sets a value indicating whether the details that are not confirmed yet are unfolded.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(OpenToggleDescription))]
		private bool isOpenExpanded;

		/// <summary>
		/// Gets what screen readers say for the row that folds or unfolds the details that are not confirmed yet: its title,
		/// the names, and if the list is unfolded.
		/// </summary>
		public string OpenToggleDescription => string.Join(", ", L(nameof(AppResources.KycNotConfirmedYet)), this.OpenSummaryText,
			this.IsOpenExpanded ? L(nameof(AppResources.Expanded)) : L(nameof(AppResources.Collapsed)));

		/// <summary>
		/// Gets or sets the names of the confirmed details under the title of the folded Already confirmed row, such as
		/// "Phone number, email and address".
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ConfirmedToggleDescription))]
		private string confirmedSummaryText = string.Empty;

		/// <summary>
		/// Gets or sets a value indicating whether any detail the user gave was confirmed, so the Already confirmed row shows
		/// in the card of the open details.
		/// </summary>
		[ObservableProperty]
		private bool hasConfirmedDetails;

		/// <summary>
		/// Gets or sets a value indicating whether the confirmed details are unfolded.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ConfirmedToggleDescription))]
		private bool isConfirmedExpanded;

		/// <summary>
		/// Gets what screen readers say for the row that folds or unfolds the confirmed details: its title, the names, and if
		/// the list is unfolded.
		/// </summary>
		public string ConfirmedToggleDescription => string.Join(", ", L(nameof(AppResources.KycAlreadyConfirmed)), this.ConfirmedSummaryText,
			this.IsConfirmedExpanded ? L(nameof(AppResources.Expanded)) : L(nameof(AppResources.Collapsed)));

		/// <summary>
		/// Gets or sets a value indicating whether the optional ways to confirm the user are offered.
		/// </summary>
		[ObservableProperty]
		private bool showChoices;

		/// <summary>
		/// Gets or sets a value indicating whether review services are offered.
		/// </summary>
		[ObservableProperty]
		private bool hasServices;

		/// <summary>
		/// Gets or sets a value indicating whether people who know the user are offered.
		/// </summary>
		[ObservableProperty]
		private bool showPeopleChoice;

		/// <summary>
		/// Gets or sets the line under "People who know you", with how many people the provider counts.
		/// </summary>
		[ObservableProperty]
		private string peopleChoiceSubtitle = string.Empty;

		/// <summary>
		/// Gets or sets a value indicating whether the people and services the user asked are listed.
		/// </summary>
		[ObservableProperty]
		private bool showAsked;

		/// <summary>
		/// Gets or sets how many confirmations the server counts, of how many the provider asks for.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasAskedCount))]
		private string askedCountText = string.Empty;

		/// <summary>
		/// Gets a value indicating whether the count of confirmations is shown.
		/// </summary>
		public bool HasAskedCount => !string.IsNullOrEmpty(this.AskedCountText);

		/// <summary>
		/// Gets or sets a value indicating whether the user can ask someone else to confirm them.
		/// </summary>
		[ObservableProperty]
		private bool showAskSomeoneElse;

		/// <summary>
		/// Gets or sets a value indicating whether a review service works on the application now.
		/// </summary>
		[ObservableProperty]
		private bool showServiceWaiting;

		/// <summary>
		/// Gets or sets a value indicating whether the last review service could not confirm the user.
		/// </summary>
		[ObservableProperty]
		private bool showServiceFailed;

		/// <summary>
		/// Gets or sets the name of the review service that works on the application, or that could not confirm the user.
		/// </summary>
		[ObservableProperty]
		private string activeServiceName = string.Empty;

		/// <summary>
		/// Gets or sets the address of that service's logo, if it has one.
		/// </summary>
		[ObservableProperty]
		private string? activeServiceLogoUrl;

		/// <summary>
		/// Gets or sets the width that service gives for its logo.
		/// </summary>
		[ObservableProperty]
		private int activeServiceLogoWidth;

		/// <summary>
		/// Gets or sets the height that service gives for its logo.
		/// </summary>
		[ObservableProperty]
		private int activeServiceLogoHeight;

		/// <summary>
		/// Gets or sets the line that says the page waits for the service.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ServiceStatusText))]
		private string serviceWaitingText = string.Empty;

		/// <summary>
		/// Gets or sets a value indicating whether the app reads the service's questions now, before it shows them in the app
		/// or opens the service's web page.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ServiceStatusText))]
		private bool isGettingServiceQuestions;

		/// <summary>
		/// Gets or sets the line that says the app reads the service's questions.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ServiceStatusText))]
		private string serviceQuestionsText = string.Empty;

		/// <summary>
		/// Gets what screen readers say about the service that works on the application: that the app reads its questions,
		/// or that the page waits for it.
		/// </summary>
		public string ServiceStatusText => this.IsGettingServiceQuestions ? this.ServiceQuestionsText : this.ServiceWaitingText;

		/// <summary>
		/// Gets or sets the text of the button that opens the service again.
		/// </summary>
		[ObservableProperty]
		private string openServiceAgainText = string.Empty;

		/// <summary>
		/// Gets or sets a value indicating whether the service pushed an address that can be opened again.
		/// </summary>
		[ObservableProperty]
		private bool canOpenServiceAgain;

		/// <summary>
		/// Gets or sets the heading of the card that says the service could not confirm the user.
		/// </summary>
		[ObservableProperty]
		private string serviceFailedTitle = string.Empty;

		/// <summary>
		/// Gets or sets a value indicating whether the card of the application offers to send it again without the open
		/// details.
		/// </summary>
		[ObservableProperty]
		private bool canSendAgainWithoutOpen;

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
		/// Gets or sets a value indicating whether the quiet link that withdraws the application shows, as it does outside
		/// review while the application can be withdrawn.
		/// </summary>
		[ObservableProperty]
		private bool showWithdrawLink;

		/// <summary>
		/// Gets or sets a value indicating whether the card of the application has the row that withdraws it, in review.
		/// </summary>
		[ObservableProperty]
		private bool showWithdrawRow;

		/// <summary>
		/// Gets or sets where the row that opens what was sent sits in the card of the application.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition sentRowPosition = ListCardPosition.Only;

		/// <summary>
		/// Gets or sets where the row that sends the application again without the open details sits in the card of the
		/// application.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition sendAgainRowPosition = ListCardPosition.Last;

		/// <summary>
		/// Gets or sets where the row that withdraws the application sits in the card of the application.
		/// </summary>
		[ObservableProperty]
		private ListCardPosition withdrawRowPosition = ListCardPosition.Last;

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
			ServiceRef.KycService.ReviewRequests.Changed += this.ReviewRequests_Changed;
			ServiceRef.KycService.ReviewRequests.FetchingChanged += this.ReviewRequests_FetchingChanged;
			ServiceRef.TagProfile.Changed += this.TagProfile_Changed;
			this.isSubscribed = true;

			await this.LoadAsync(false);

			// A confirmation the user chose to add later is offered here too.
			_ = ServiceRef.ContractOrchestratorService.OfferPendingPeerReviewsAsync();
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			// A review service's first address only opens by itself while this page shows.
			ServiceRef.KycService.ReviewRequests.SetPageShown(true);

			// Coming back from the form, the application may have been changed or sent again; from the phone's settings,
			// notifications may have been turned on; and from a review service, it may have answered.
			if (this.hasAppeared)
				await this.LoadAsync(true);

			this.hasAppeared = true;
		}

		/// <inheritdoc/>
		public override async Task OnDisappearingAsync()
		{
			ServiceRef.KycService.ReviewRequests.SetPageShown(false);
			await base.OnDisappearingAsync();
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			ServiceRef.KycService.ReviewRequests.SetPageShown(false);

			if (this.isSubscribed)
			{
				ServiceRef.XmppService.IdentityApplicationChanged -= this.XmppService_IdentityApplicationChanged;
				ServiceRef.KycService.ApplicationReviewUpdated -= this.KycService_ApplicationReviewUpdated;
				ServiceRef.KycService.ReviewRequests.Changed -= this.ReviewRequests_Changed;
				ServiceRef.KycService.ReviewRequests.FetchingChanged -= this.ReviewRequests_FetchingChanged;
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
				string Title = this.PrimaryAction switch
				{
					KycStatusAction.ShowId => L(nameof(AppResources.AlertIdNotOpenedTitle)),
					KycStatusAction.TryAgain => L(nameof(AppResources.AlertKycStatusNotLoadedTitle)),
					_ => L(nameof(AppResources.KycOpenFailedTitle))
				};
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, Title);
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
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, L(nameof(AppResources.KycOpenFailedTitle)));
			}
		}

		/// <summary>
		/// Folds or unfolds the details that are not confirmed yet.
		/// </summary>
		[RelayCommand]
		private void ToggleOpen()
		{
			this.IsOpenExpanded = !this.IsOpenExpanded;
		}

		/// <summary>
		/// Folds or unfolds the details the automatic check confirmed.
		/// </summary>
		[RelayCommand]
		private void ToggleConfirmed()
		{
			this.IsConfirmedExpanded = !this.IsConfirmedExpanded;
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
		/// Shows what confirming with a review service means, and when the user continues, selects the service and asks it to
		/// confirm the user, after the PIN. Nothing opens before the user continues.
		/// </summary>
		/// <param name="Item">The review service.</param>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ChooseServiceAsync(KycServiceItem? Item)
		{
			if (Item is null || string.IsNullOrEmpty(Item.Provider.LegalId))
				return;

			try
			{
				if (!await KycServiceSheet.AskAsync(Item))
					return;

				ServiceProviderWithLegalId Provider = Item.Provider;
				Func<Task<bool>>? SelectService = Provider.External
					? null
					: () => ServiceRef.NetworkService.TryRequest(async () => await ServiceRef.XmppService.SelectPeerReviewService(Provider.Id, Provider.Type));

				await this.SendReviewRequestAsync(Provider.LegalId, Provider.Name, SelectService, Item);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, L(nameof(AppResources.AlertKycReviewRequestNotSentTitle)));
			}
		}

		/// <summary>
		/// Offers the ways to ask someone who knows the user to confirm their details, and asks the one the user picks.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task AskPeopleAsync()
		{
			try
			{
				KycAskPeopleChoice Choice = await KycAskPeopleSheet.AskAsync(this.PeopleDescription());

				switch (Choice)
				{
					case KycAskPeopleChoice.Contacts:
						await this.AskContactAsync();
						break;

					case KycAskPeopleChoice.Scan:
						await this.ScanPeerAsync();
						break;
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, L(nameof(AppResources.AlertKycReviewRequestNotSentTitle)));
			}
		}

		/// <summary>
		/// Opens again the last address the review service that works on the application pushed: its questions in the app
		/// when it serves a form the app can show, or else its web page in the browser.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenServiceAgainAsync()
		{
			string? PetitionId = this.activeServicePetitionId;
			if (string.IsNullOrEmpty(PetitionId))
				return;

			try
			{
				await ServiceRef.KycService.ReviewRequests.OpenAddressAsync(PetitionId);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Stops waiting for the review service on this phone, and shows the ways to choose from again.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task CancelServiceAsync()
		{
			string? PetitionId = this.activeServicePetitionId;
			if (string.IsNullOrEmpty(PetitionId))
				return;

			try
			{
				await ServiceRef.KycService.ReviewRequests.CancelAsync(PetitionId);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Leaves the card that says the service could not confirm the user, and shows the ways to choose from again.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ChooseAnotherWayAsync()
		{
			string? PetitionId = this.activeServicePetitionId;
			if (string.IsNullOrEmpty(PetitionId))
				return;

			try
			{
				await ServiceRef.KycService.ReviewRequests.SeeFailureAsync(PetitionId);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Opens what was sent and starts sending the application again without the unconfirmed details, which the user
		/// confirms there.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task SendAgainWithoutOpenAsync()
		{
			try
			{
				await this.OpenFormAsync(null, true);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, L(nameof(AppResources.KycOpenFailedTitle)));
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
			if (Outcome == KycWithdrawOutcome.Withdrawn)
				await TidyUpWithdrawnAsync(Reference, ApplicationId);

			if (Outcome is KycWithdrawOutcome.Withdrawn or KycWithdrawOutcome.Changed)
				await this.LoadAsync(true);
		}

		/// <summary>
		/// Makes sure a withdrawn application leaves no chip read behind. The withdrawal clears the application on the phone,
		/// and only logs it when that fails, so the clearing is tried again here when the phone still tracks the withdrawn
		/// application, and the chip check is cleared, keeping the scan, since it was read for the withdrawn application and
		/// can never go with the next one. Neither is done when the profile now holds another application, as the withdrawal
		/// decides (<see cref="KycWithdrawRules.ClearsSubmissionAfterWithdraw"/>). If clearing still fails, sending lets go of
		/// the chip read anyway (<see cref="KycChipReadoutRules.IsReadoutOutdated"/>).
		/// </summary>
		/// <param name="Reference">The application on the phone, as the page showed it.</param>
		/// <param name="WithdrawnId">The identifier of the application that was withdrawn.</param>
		/// <returns>A task representing the asynchronous operation.</returns>
		private static async Task TidyUpWithdrawnAsync(KycReference Reference, string WithdrawnId)
		{
			string? ProfileApplicationIdNow = ServiceRef.TagProfile.IdentityApplication?.Id;
			if (!KycWithdrawRules.ClearsSubmissionAfterWithdraw(WithdrawnId, ProfileApplicationIdNow))
				return;

			try
			{
				KycReference? Tracking = await ServiceRef.KycService.FindReferenceByIdentityIdAsync(WithdrawnId);
				if (Tracking is not null && string.Equals(Tracking.ObjectId, Reference.ObjectId, StringComparison.Ordinal))
				{
					if (KycWithdrawRules.SameApplication(ProfileApplicationIdNow, WithdrawnId))
						await ServiceRef.TagProfile.SetIdentityApplication(null, true);

					await ServiceRef.KycService.ClearSubmissionAsync(Reference, true);
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.RetryClearWithdrawnApplication"));
			}

			for (int i = 0; i < 2; i++)
			{
				if (i > 0)
					await Task.Delay(withdrawTidyUpRetryDelay);

				try
				{
					await ServiceRef.KycService.ClearChipCheckAsync(Reference);
					return;
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.ClearWithdrawnChipCheck"));
				}
			}
		}

		/// <summary>
		/// Asks someone in the user's contacts, who has a digital ID, to confirm the user's details.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task AskContactAsync()
		{
			IEnumerable<ContactInfo> All = await Database.Find<ContactInfo>(ContactStore.OwnerFilter());
			List<ContactInfo> WithId = All.Where(Contact => !string.IsNullOrEmpty(Contact.LegalId?.Value)).ToList();

			TaskCompletionSource<ContactInfoModel?> Selected = new();
			ContactListNavigationArgs Args = new(ServiceRef.Localizer[nameof(AppResources.ContactPickPeerTitle)], Selected)
			{
				Subtitle = ServiceRef.Localizer[nameof(AppResources.ContactPickPeerSubtitle)],
				OnlyDigitalIds = true,
				CanScanQrCode = true,
				Contacts = WithId
			};

			await ServiceRef.NavigationService.GoToAsync(nameof(MyContactsPage), Args, BackMethod.Pop);

			ContactInfoModel? Contact = await Selected.Task;
			string? LegalId = Contact?.LegalId?.Value;
			if (string.IsNullOrEmpty(LegalId))
				return;

			await this.SendReviewRequestAsync(LegalId, Contact?.FriendlyName, null, null);
		}

		/// <summary>
		/// Asks someone to confirm the user's details by scanning the code of their ID.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task ScanPeerAsync()
		{
			IdentityReference? Scan = await QrCode.GetQrService().ScanIdentityAsync(nameof(AppResources.KycScanPeerCode));
			if (Scan is null)
				return;

			await this.SendReviewRequestAsync(Scan.Identifier, await NameOfAsync(Scan), null, null);
		}

		/// <summary>
		/// Sends a request to confirm the user's details to a person or a review service, for the application the page shows.
		/// The request is signed with the user's keys, so the user confirms it once with the PIN first. It is kept on the
		/// phone before it is sent, since a service can push an address right away.
		/// </summary>
		/// <param name="ReviewerId">The legal ID of the person or service asked.</param>
		/// <param name="ReviewerName">Their name, if known, for the PIN line, the confirmation and the list of who was asked.</param>
		/// <param name="BeforeSending">Runs after the PIN and before the request is sent, such as choosing the review service.
		/// The request is not sent when it returns false.</param>
		/// <param name="ReviewService">The review service asked, or null when a person is asked.</param>
		/// <returns>If the request was sent.</returns>
		private async Task<bool> SendReviewRequestAsync(string? ReviewerId, string? ReviewerName, Func<Task<bool>>? BeforeSending,
			KycServiceItem? ReviewService)
		{
			string? ShownApplicationId = this.shownSentApplicationId;
			LegalIdentity? ToReview = KycApplicationWithdrawal.SentApplicationOf(this.shownReference);
			if (ToReview is null || string.IsNullOrEmpty(ReviewerId) || !KycWithdrawRules.SameApplication(ToReview.Id, ShownApplicationId))
				return false;

			string? Name = string.IsNullOrWhiteSpace(ReviewerName) ? null : ReviewerName.Trim();
			string Details = Name is null
				? ServiceRef.Localizer[nameof(AppResources.KycAskPeerPinDetailsUnnamed)]
				: ServiceRef.Localizer[nameof(AppResources.KycAskPeerPinDetails), Name];

			if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.RequestPeerReview, true, Details))
				return false;

			// The application may have been decided, or replaced, while the user entered the PIN.
			if (!KycWithdrawRules.SameApplication(ServiceRef.TagProfile.IdentityApplication?.Id, ToReview.Id))
			{
				await ServiceRef.ToastService.ShowTextAsync(L(nameof(AppResources.KycApplicationChangedWhileConfirming)));
				await this.LoadAsync(true);
				return false;
			}

			string PetitionId = Guid.NewGuid().ToString();
			string? ReviewerJid = null;

			if (ReviewService is not null)
			{
				// A service answers, and pushes any address to open, from the address that holds its legal ID. Only messages
				// from there are taken for the service's, so the request is not sent when that address can't be read.
				try
				{
					LegalIdentity Reviewer = await ServiceRef.XmppService.GetLegalIdentity(ReviewerId);
					ReviewerJid = Reviewer.GetJid();
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
					await ServiceRef.AlertService.ShowExceptionAsync(Ex, L(nameof(AppResources.AlertKycReviewRequestNotSentTitle)));
					return false;
				}

				if (string.IsNullOrWhiteSpace(ReviewerJid))
				{
					ServiceRef.LogService.LogWarning("The address of a review service could not be read, so it is not asked.",
						new KeyValuePair<string, object?>("ReviewerId", ReviewerId));
					await ServiceRef.AlertService.ShowErrorAsync(L(nameof(AppResources.AlertKycReviewRequestNotSentTitle)),
						L(nameof(AppResources.AlertKycServiceUnreachableBody)));
					return false;
				}
			}

			KycReviewRequest Request = new()
			{
				PetitionId = PetitionId,
				ApplicationId = ToReview.Id,
				Kind = ReviewService is null ? KycReviewRequestKind.Person : KycReviewRequestKind.Service,
				Name = Name,
				ReviewerId = ReviewerId,
				ReviewerJid = ReviewerJid,
				ServiceId = ReviewService?.Provider.Id,
				IconUrl = ReviewService?.LogoUrl,
				IconWidth = ReviewService?.LogoWidth ?? 0,
				IconHeight = ReviewService?.LogoHeight ?? 0,
				AskedUtc = DateTime.UtcNow,
				State = KycReviewRequestState.Waiting
			};

			try
			{
				if (BeforeSending is not null && !await BeforeSending())
					return false;

				// The user just chose to continue to a service, so the first address it pushes opens at once.
				await ServiceRef.KycService.ReviewRequests.AddAsync(Request, ReviewService is not null);

				try
				{
					await ServiceRef.XmppService.PetitionPeerReviewId(ReviewerId, ToReview, PetitionId,
						ServiceRef.Localizer[nameof(AppResources.CouldYouPleaseReviewMyIdentityInformation)]);
				}
				catch
				{
					await ServiceRef.KycService.ReviewRequests.ForgetAsync(PetitionId);
					throw;
				}

				if (ReviewService is null)
				{
					string Sent = Name is null
						? ServiceRef.Localizer[nameof(AppResources.KycAskPeerSentUnnamed)]
						: ServiceRef.Localizer[nameof(AppResources.KycAskPeerSent), Name];
					await ServiceRef.ToastService.ShowTextAsync(Sent);
				}

				return true;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, L(nameof(AppResources.AlertKycReviewRequestNotSentTitle)));
				return false;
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
		/// <param name="SendAgainWithoutOpen">If the form starts sending the application again without the unconfirmed
		/// details, once it shows what was sent.</param>
		private async Task OpenFormAsync(string? Mapping, bool SendAgainWithoutOpen = false)
		{
			KycReference? Reference = this.shownReference;
			if (Reference is null)
			{
				await this.ReturnToApplicationsAsync();
				return;
			}

			KycProcessNavigationArgs Args = new KycProcessNavigationArgs(Reference)
			{
				OpenMapping = Mapping,
				SendAgainWithoutOpen = SendAgainWithoutOpen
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

		/// <summary>
		/// Opens the approved Personal ID, or the user's applications when it can't be found.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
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

		/// <summary>
		/// Returns to the list of the user's applications.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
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
		/// final ID was made, takes the user to Home, where the card of the new ID is.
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
						await MainViewModel.ShowTabAsync(MainTabKeys.Home);
						return;
					}

					KycReference? Latest = await ServiceRef.KycService.FindReferenceByIdentityIdAsync(E.Identity.Id);
					if (E.Identity.State == IdentityState.Created &&
						Latest is not null &&
						Latest.IsFinalIdentity(E.Identity.Id) &&
						!string.IsNullOrWhiteSpace(Latest.PreviewIdentityId))
					{
						await MainViewModel.ShowTabAsync(MainTabKeys.Home);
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

			this.ReloadOnMainThread();
		}

		/// <summary>
		/// Reads the status again when a review of the application was stored.
		/// </summary>
		private void KycService_ApplicationReviewUpdated(object? Sender, ApplicationReviewEventArgs E)
		{
			this.ReloadOnMainThread();
		}

		/// <summary>
		/// Reads the status again when the people and services asked changed: a request was sent or answered, a service
		/// pushed an address, failed or was cancelled.
		/// </summary>
		private void ReviewRequests_Changed(object? Sender, EventArgs E)
		{
			this.ReloadOnMainThread();
		}

		/// <summary>
		/// Shows, on the main thread, if the app reads the questions of the review service that works on the application.
		/// </summary>
		private void ReviewRequests_FetchingChanged(object? Sender, EventArgs E)
		{
			MainThread.BeginInvokeOnMainThread(this.ApplyGettingQuestions);
		}

		/// <summary>
		/// Reads the status again, on the main thread.
		/// </summary>
		private void ReloadOnMainThread()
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
		/// Loads the application status from the KYC reference and the profile identities, and while the application waits
		/// for confirmation, the ways to confirm the user and who was asked. Everything is read into locals first, and only
		/// shown when no newer load has started meanwhile, so the page draws at once with its ways and lists.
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

				// A review is read only against the application it is for.
				ApplicationReview? Review = IdCardStateMapper.IsFor(Reference?.ApplicationReview, Status.ActiveIdentityId)
					? Reference?.ApplicationReview
					: null;

				KycStatusState State = Decision?.Route == IdentityApplicationRoute.ShowApprovedIdentity
					? KycStatusState.Approved
					: KycStatusRules.StatusPageStateOf(ApplicationStatus, Review, Confirmed);

				// A rejection because the phone number or email address could not be confirmed is kept, so the next
				// application asks for fresh codes before it is sent, whichever way it is started.
				if (KycContactRules.IsContactRejection(Review))
					await KycContactStore.RecordRejectionAsync(Review.ReceivedUtc);

				(KycNeedsChangesList NeedsChanges, int? Left) = State is KycStatusState.NeedsChanges or KycStatusState.NotApproved
					? await BuildNeedsChangesAsync(Reference)
					: (KycNeedsChangesList.Empty, (int?)null);
				bool ReadsChipAgain = State is KycStatusState.NeedsChanges or KycStatusState.ContactNotConfirmed &&
					await ReadsChipBeforeSendingAsync(Reference);

				LegalIdentity? SentApplication = KycApplicationWithdrawal.SentApplicationOf(Reference);
				string? SentApplicationId = SentApplication?.Id;
				bool MayWithdraw = KycApplicationWithdrawal.MayWithdraw(Reference);
				bool CarriesChipCheck = State == KycStatusState.WaitingForPeople && await CarriesChipCheckAsync(Reference, SentApplication);
				bool OffersNotifications = KycStatusRules.ShowsNotificationsOffer(State, await NotificationsAllowedAsync(), CanAskForNotifications);

				KycReviewDetailList Details = State == KycStatusState.WaitingForPeople
					? await BuildReviewDetailsAsync(Reference, Review)
					: KycReviewDetailList.Empty;

				WaitingFacts Waiting = State == KycStatusState.WaitingForPeople && SentApplicationId is not null
					? await this.LoadWaitingFactsAsync(SentApplicationId)
					: WaitingFacts.None;

				if (!this.loads.IsLatest(Load))
					return;

				this.shownReference = Reference;
				this.shownStatus = Status;
				this.shownState = State;
				this.shownApplicationId = Status.ActiveIdentityId;
				this.shownSentApplicationId = SentApplicationId;
				this.fixesLeft = State == KycStatusState.NeedsChanges ? Left : null;
				this.readsChipAgain = ReadsChipAgain;

				this.IsError = false;
				this.ApplyState(State, NeedsChanges, Confirmed, MayWithdraw, OffersNotifications, Details, Waiting,
					IdCardStateMapper.LeavesDetailsOpen(Review), CarriesChipCheck);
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
		/// What the page shows while the application waits for confirmation, besides the review: the provider's setting for
		/// people, the review services it lists, the confirmations the server counts, and who the user asked.
		/// </summary>
		/// <param name="PeerReview">If the provider has peer review on.</param>
		/// <param name="ReviewersNeeded">How many reviewers the provider asks for.</param>
		/// <param name="ReviewServices">The review services the provider lists for the application.</param>
		/// <param name="Counted">The confirmations the server counts for the application.</param>
		/// <param name="Requests">The people and services the user asked, newest first.</param>
		private sealed record WaitingFacts(bool PeerReview, int ReviewersNeeded, ServiceProviderWithLegalId[] ReviewServices, int Counted,
			IReadOnlyList<KycReviewRequest> Requests)
		{
			/// <summary>
			/// Nothing to show.
			/// </summary>
			public static readonly WaitingFacts None = new WaitingFacts(false, 0, Array.Empty<ServiceProviderWithLegalId>(), 0,
				Array.Empty<KycReviewRequest>());
		}

		/// <summary>
		/// Reads what the page shows while the application waits for confirmation. Each read from the server has a time limit,
		/// so a slow or missing connection shows the page without what didn't come.
		/// </summary>
		/// <param name="ApplicationId">The identifier of the application sent.</param>
		/// <returns>What was read.</returns>
		private async Task<WaitingFacts> LoadWaitingFactsAsync(string ApplicationId)
		{
			Task<IdApplicationAttributesEventArgs?> Attributes = this.ProviderAttributesAsync();
			Task<ServiceProviderWithLegalId[]> ReviewServices = this.ReviewServicesAsync(ApplicationId);
			Task<int> Counted = CountConfirmationsAsync(ApplicationId);
			Task<IReadOnlyList<KycReviewRequest>> Requests = ServiceRef.KycService.ReviewRequests.ForApplicationAsync(ApplicationId);

			IdApplicationAttributesEventArgs? ReadAttributes = await WithinTimeLimitAsync(Attributes, null);
			ServiceProviderWithLegalId[] ReadServices = await WithinTimeLimitAsync(ReviewServices, Array.Empty<ServiceProviderWithLegalId>());
			int ReadCount = await WithinTimeLimitAsync(Counted, CountConfirmationsOnPhone(ApplicationId));
			IReadOnlyList<KycReviewRequest> ReadRequests = await Requests;

			return new WaitingFacts(ReadAttributes?.PeerReview ?? false, ReadAttributes?.NrReviewers ?? 0, ReadServices, ReadCount, ReadRequests);
		}

		/// <summary>
		/// Reads the provider's settings for applications once, and keeps them while the page is open.
		/// </summary>
		/// <returns>The settings, or null when they could not be read.</returns>
		private async Task<IdApplicationAttributesEventArgs?> ProviderAttributesAsync()
		{
			if (this.providerAttributes is not null)
				return this.providerAttributes;

			try
			{
				IdApplicationAttributesEventArgs Attributes = await ServiceRef.XmppService.GetIdApplicationAttributes();
				this.providerAttributes = Attributes;
				return Attributes;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		/// <summary>
		/// Reads the review services the provider lists, and keeps them for the application while the page is open. The server
		/// lists none for an application it doesn't hold in its database, such as a preview, and then no services are shown.
		/// </summary>
		/// <param name="ApplicationId">The identifier of the application sent.</param>
		/// <returns>The review services, or none.</returns>
		private async Task<ServiceProviderWithLegalId[]> ReviewServicesAsync(string ApplicationId)
		{
			if (this.reviewServices is not null && KycWithdrawRules.SameApplication(this.reviewServicesApplicationId, ApplicationId))
				return this.reviewServices;

			ServiceProviderWithLegalId[] Listed = await ServiceRef.XmppService.GetServiceProvidersForPeerReviewAsync() ?? Array.Empty<ServiceProviderWithLegalId>();
			ServiceProviderWithLegalId[] Usable = Listed
				.Where(Provider => Provider is not null && !string.IsNullOrWhiteSpace(Provider.LegalId) && !string.IsNullOrWhiteSpace(Provider.Name))
				.ToArray();

			// An empty list may be a refusal or a lost connection, so it is asked again on the next load.
			if (Usable.Length > 0)
			{
				this.reviewServices = Usable;
				this.reviewServicesApplicationId = ApplicationId;
			}

			return Usable;
		}

		/// <summary>
		/// Counts the confirmations the server counts for the application: the reviews added to it, read from the server.
		/// </summary>
		/// <param name="ApplicationId">The identifier of the application sent.</param>
		/// <returns>The number of confirmations.</returns>
		private static async Task<int> CountConfirmationsAsync(string ApplicationId)
		{
			try
			{
				LegalIdentity Application = await ServiceRef.XmppService.GetLegalIdentity(ApplicationId);
				return KycConfirmations.Count(Application.Attachments?.Select(Attachment => Attachment.FileName));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return CountConfirmationsOnPhone(ApplicationId);
			}
		}

		/// <summary>
		/// Counts the reviews added to the application, as the profile's copy of it holds them, when the server can't be asked.
		/// </summary>
		/// <param name="ApplicationId">The identifier of the application sent.</param>
		/// <returns>The number of confirmations.</returns>
		private static int CountConfirmationsOnPhone(string ApplicationId)
		{
			LegalIdentity? Application = ServiceRef.TagProfile.IdentityApplication;
			if (Application is null || !KycWithdrawRules.SameApplication(Application.Id, ApplicationId))
				return 0;

			return KycConfirmations.Count(Application.Attachments?.Select(Attachment => Attachment.FileName));
		}

		/// <summary>
		/// Waits for a read, at most <see cref="waitingFactsTimeout"/>.
		/// </summary>
		/// <typeparam name="T">The type of what is read.</typeparam>
		/// <param name="Work">The read.</param>
		/// <param name="Fallback">What to use when the read fails or takes too long.</param>
		/// <returns>What was read, or the fallback.</returns>
		private static async Task<T> WithinTimeLimitAsync<T>(Task<T> Work, T Fallback)
		{
			Task Finished = await Task.WhenAny(Work, Task.Delay(waitingFactsTimeout));
			if (Finished != Work)
			{
				// The read goes on; its failure, if any, is observed so it is not reported as unobserved.
				_ = Work.ContinueWith(Failed => Failed.Exception, TaskContinuationOptions.OnlyOnFaulted);
				return Fallback;
			}

			try
			{
				return await Work;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return Fallback;
			}
		}

		/// <summary>
		/// Lists what the automatic check confirmed and what it left open, with the names the form uses for the details.
		/// </summary>
		/// <param name="Reference">The application on the phone.</param>
		/// <param name="Review">The review of the application shown, if any.</param>
		/// <returns>The details.</returns>
		private static async Task<KycReviewDetailList> BuildReviewDetailsAsync(KycReference? Reference, ApplicationReview? Review)
		{
			if (Review is null || Reference is null)
				return KycReviewDetailList.Empty;

			KycProcess? Process = null;
			try
			{
				Process = await Reference.GetProcess(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			return KycReviewDetails.Build(Review, (Mapping, IsPhoto) =>
				(Process is null ? null : FindFieldLabel(Process, Mapping)) ?? KnownNameOf(Mapping));
		}

		/// <summary>
		/// Gets the app's own name for a detail or photo the form has no label for, such as one the app adds itself
		/// (<see cref="KycDetailNames"/>).
		/// </summary>
		/// <param name="Mapping">The mapping of the detail, or the file name of the photo without its extension.</param>
		/// <returns>The name, or null when the app knows none.</returns>
		private static string? KnownNameOf(string Mapping)
		{
			string? Key = KycDetailNames.KeyOf(Mapping);
			return Key is null ? null : L(Key);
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

			// A phone number or email address the server could not confirm gets codes, not a change in the form, so it is never
			// counted as left to fix.
			ApplicationReview? Review = Reference.ApplicationReview;
			IEnumerable<KycReviewIssueItem> ToFix = List.Items.Where(Item => !KycContactRules.IsContactRejectionOf(Review, Item.Mapping));

			return KycFixProgress.Left(ToFix, FieldMappingsOf(Process), Changed);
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
		/// Shows a state: the step bar, the chip, the heading, the timeline, what to change or what an operator checks, the
		/// ways to confirm the user, who was asked, and the actions.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <param name="NeedsChanges">What the reviewer asked the user to change, if anything.</param>
		/// <param name="Confirmed">How many people the profile counts as having confirmed the application shown.</param>
		/// <param name="MayWithdraw">If the application can be withdrawn now.</param>
		/// <param name="OffersNotifications">If the page offers to turn on notifications.</param>
		/// <param name="Details">What the automatic check confirmed and left open.</param>
		/// <param name="Waiting">What the page shows while the application waits for confirmation.</param>
		/// <param name="DetailsOpen">If the automatic check left details open, which alone lets the page offer ways to
		/// confirm the user.</param>
		/// <param name="CarriesChipCheck">If the application was sent with the document's chip read, so it is never sent
		/// again without the unconfirmed details.</param>
		private void ApplyState(KycStatusState State, KycNeedsChangesList NeedsChanges, int Confirmed, bool MayWithdraw, bool OffersNotifications,
			KycReviewDetailList Details, WaitingFacts Waiting, bool DetailsOpen, bool CarriesChipCheck)
		{
			this.StateKey = KycStatusRules.KeyOf(State);
			this.ChipTint = KycStatusRules.TintOf(State);
			this.PrimaryAction = KycStatusRules.ActionOf(State);
			this.IsActionALink = KycStatusRules.ShowsActionAsLink(State);
			this.CanWithdraw = MayWithdraw;
			this.ShowNotifications = OffersNotifications;
			this.reviewersNeeded = Waiting.ReviewersNeeded;
			this.ApplySteps(State);

			bool OffersPeople = KycStatusRules.ShowsPeerReview(State, DetailsOpen, Waiting.PeerReview, Waiting.ReviewersNeeded);
			bool OffersServices = KycStatusRules.ShowsServices(State, DetailsOpen, Waiting.ReviewServices.Length);
			KycReviewRequest? ActiveService = State == KycStatusState.WaitingForPeople
				? KycReviewRequests.ActiveService(Waiting.Requests, this.shownSentApplicationId)
				: null;
			bool ServiceWorks = ActiveService?.State == KycReviewRequestState.Waiting;
			bool ServiceFailed = ActiveService?.State == KycReviewRequestState.Failed;

			IReadOnlyList<KycReviewDetailItem> AlreadyConfirmed = KycStatusRules.AlreadyConfirmedOf(Details.Confirmed);
			KycStatusSections Sections = KycStatusRules.SectionsOf(State, Details.Open.Count, AlreadyConfirmed.Count, ServiceWorks, MayWithdraw,
				CarriesChipCheck);
			this.ApplySections(Sections);

			(string Chip, string Title, string Description) = this.TextsOf(State, NeedsChanges, Confirmed, Details);
			if (ServiceWorks && ActiveService is not null)
			{
				Title = ServiceRef.Localizer[nameof(AppResources.KycServiceWaitingTitle), NameOfService(ActiveService)];
				Description = L(nameof(AppResources.KycServiceWaitingBody));
			}

			this.ChipText = Chip;
			this.TitleText = Title;
			this.DescriptionText = Description;
			this.PrimaryActionText = this.ActionTextOf(State);

			this.Issues.Clear();
			foreach (KycReviewIssueItem Item in NeedsChanges.Items)
				this.Issues.Add(WithAction(Item));
			this.HasIssues = this.Issues.Count > 0;
			this.MessageText = NeedsChanges.ShowsMessageOnly && NeedsChanges.Message is not null ? Quote(NeedsChanges.Message) : null;

			this.ApplyActiveService(ActiveService, ServiceWorks, ServiceFailed);
			this.ApplyDetails(Details.Open, AlreadyConfirmed, Sections);
			this.ApplyChoices(State, Waiting, OffersPeople, OffersServices, ActiveService is null);
			this.ApplyAsked(State, Waiting, OffersPeople, ServiceWorks);

			this.ApplyFixesLeft();
			this.BuildTimeline(State, ServiceWorks);
		}

		/// <summary>
		/// Shows the step bar for a state, the same as on Home's application card: the step, its tint, and the step in words
		/// for screen readers. It shows only while the application is sent and not finished.
		/// </summary>
		/// <param name="State">The state.</param>
		private void ApplySteps(KycStatusState State)
		{
			KycApplicationPhase Phase = KycStatusRules.PhaseOf(State);

			this.ShowsSteps = KycStatusRules.ShowsStepBar(State);
			this.StepCurrent = KycApplicationProgress.StepOf(Phase);
			this.StepTint = KycApplicationProgress.TintOf(Phase);
			this.StepSpokenText = KycApplicationProgress.SpokenStep(Phase, Localize);
		}

		/// <summary>
		/// Shows the review service that works on the application, or the one that could not confirm the user.
		/// </summary>
		/// <param name="Service">The request to the service, if any.</param>
		/// <param name="Works">If the service works now.</param>
		/// <param name="Failed">If the service could not confirm the user.</param>
		private void ApplyActiveService(KycReviewRequest? Service, bool Works, bool Failed)
		{
			this.activeServicePetitionId = Service?.PetitionId;
			this.ShowServiceWaiting = Works;
			this.ShowServiceFailed = Failed;

			if (Service is null)
			{
				this.ActiveServiceName = string.Empty;
				this.ActiveServiceLogoUrl = null;
				this.ActiveServiceLogoWidth = 0;
				this.ActiveServiceLogoHeight = 0;
				this.activeServiceHasAddress = false;
				this.ApplyGettingQuestions();
				return;
			}

			string Name = NameOfService(Service);
			this.ActiveServiceName = Name;
			this.ActiveServiceLogoUrl = Service.IconUrl;
			this.ActiveServiceLogoWidth = Service.IconWidth;
			this.ActiveServiceLogoHeight = Service.IconHeight;
			this.ServiceWaitingText = ServiceRef.Localizer[nameof(AppResources.KycServiceWaitingFor), Name];
			this.ServiceQuestionsText = ServiceRef.Localizer[nameof(AppResources.KycServiceGettingQuestions), Name];
			this.OpenServiceAgainText = ServiceRef.Localizer[nameof(AppResources.KycServiceOpenAgain), Name];
			this.activeServiceHasAddress = Works && !string.IsNullOrWhiteSpace(Service.LastUrl);
			this.ServiceFailedTitle = ServiceRef.Localizer[nameof(AppResources.KycServiceFailedTitle), Name];
			this.ApplyGettingQuestions();
		}

		/// <summary>
		/// Shows if the app reads the questions of the review service that works on the application. Meanwhile the card says
		/// so, and the service can't be opened again.
		/// </summary>
		private void ApplyGettingQuestions()
		{
			bool Getting = this.ShowServiceWaiting && ServiceRef.KycService.ReviewRequests.IsFetching(this.activeServicePetitionId);

			this.IsGettingServiceQuestions = Getting;
			this.CanOpenServiceAgain = this.activeServiceHasAddress && !Getting;
		}

		/// <summary>
		/// Shows the card of the details: the Not confirmed yet row, which names the details an operator checks and unfolds
		/// them as chips, and under it the Already confirmed row, which names the confirmed details the user gave and unfolds
		/// them as rows.
		/// </summary>
		/// <param name="Open">The details the automatic check left open, in the order of the review.</param>
		/// <param name="AlreadyConfirmed">The confirmed details the Already confirmed row names
		/// (<see cref="KycStatusRules.AlreadyConfirmedOf"/>).</param>
		/// <param name="Sections">Which sections the page shows.</param>
		private void ApplyDetails(IReadOnlyList<KycReviewDetailItem> Open, IReadOnlyList<KycReviewDetailItem> AlreadyConfirmed,
			KycStatusSections Sections)
		{
			this.OpenDetails.Clear();
			this.ConfirmedDetails.Clear();

			this.ShowOpenDetails = Sections.ShowsOpenDetails;
			this.HasConfirmedDetails = Sections.ShowsAlreadyConfirmed;
			if (!Sections.ShowsOpenDetails)
				return;

			foreach (KycStatusDetailRow Chip in KycStatusRules.RowsOf(Open, false))
				this.OpenDetails.Add(Chip);

			this.OpenSummaryText = KycStatusRules.DetailsSummary(Open.Select(Item => Item.Title).ToList(),
				LocalizationManager.Current.CurrentCulture, Localize);

			if (!Sections.ShowsAlreadyConfirmed)
			{
				this.ConfirmedSummaryText = string.Empty;
				return;
			}

			// The unfolded list sits under the row that names the confirmed details, in the same card.
			foreach (KycStatusDetailRow Row in KycStatusRules.RowsOf(AlreadyConfirmed, true))
				this.ConfirmedDetails.Add(Row);

			this.ConfirmedSummaryText = KycStatusRules.DetailsSummary(AlreadyConfirmed.Select(Item => Item.Title).ToList(),
				LocalizationManager.Current.CurrentCulture, Localize);
		}

		/// <summary>
		/// Shows the actions where the state has them: in review, as rows in the card of the application, each where it sits
		/// in the card; otherwise as the quiet links of the page.
		/// </summary>
		/// <param name="Sections">Which sections the page shows.</param>
		private void ApplySections(KycStatusSections Sections)
		{
			this.IsInReview = Sections.IsInReview;
			this.CanSendAgainWithoutOpen = Sections.ShowsSendAgainRow;
			this.ShowWithdrawRow = Sections.ShowsWithdrawRow;
			this.ShowWithdrawLink = Sections.ShowsWithdrawLink;

			// The row that opens what was sent is always first; withdrawing is always last.
			this.SentRowPosition = PositionOf(false, Sections.ShowsSendAgainRow || Sections.ShowsWithdrawRow);
			this.SendAgainRowPosition = PositionOf(true, Sections.ShowsWithdrawRow);
			this.WithdrawRowPosition = PositionOf(true, false);
		}

		/// <summary>
		/// Gets where a row sits in its card, from the rows that show before and after it.
		/// </summary>
		/// <param name="HasBefore">If a row shows before it.</param>
		/// <param name="HasAfter">If a row shows after it.</param>
		/// <returns>The position.</returns>
		private static ListCardPosition PositionOf(bool HasBefore, bool HasAfter)
		{
			if (HasBefore)
				return HasAfter ? ListCardPosition.Middle : ListCardPosition.Last;

			return HasAfter ? ListCardPosition.First : ListCardPosition.Only;
		}

		/// <summary>
		/// Shows the optional ways to confirm the user: the review services first, then people who know the user.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <param name="Waiting">What the page shows while the application waits for confirmation.</param>
		/// <param name="OffersPeople">If people are offered.</param>
		/// <param name="OffersServices">If review services are offered.</param>
		/// <param name="NoActiveService">If no review service works on the application, or waits for the user to see that it
		/// could not confirm them.</param>
		private void ApplyChoices(KycStatusState State, WaitingFacts Waiting, bool OffersPeople, bool OffersServices, bool NoActiveService)
		{
			this.Services.Clear();

			if (OffersServices)
			{
				string Subtitle = L(nameof(AppResources.KycServiceOpensSubtitle));
				foreach (ServiceProviderWithLegalId Provider in Waiting.ReviewServices)
					this.Services.Add(new KycServiceItem(Provider, Subtitle));
			}

			this.HasServices = this.Services.Count > 0;
			this.ShowPeopleChoice = OffersPeople;
			this.PeopleChoiceSubtitle = Waiting.ReviewersNeeded == 1
				? L(nameof(AppResources.KycPeopleChoiceBodyOne))
				: ServiceRef.Localizer[nameof(AppResources.KycPeopleChoiceBody), Waiting.ReviewersNeeded];
			this.ShowChoices = State == KycStatusState.WaitingForPeople && (OffersPeople || this.HasServices) && NoActiveService;
		}

		/// <summary>
		/// Shows who the user asked, with where each request is, and the confirmations the server counts.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <param name="Waiting">What the page shows while the application waits for confirmation.</param>
		/// <param name="OffersPeople">If people are offered.</param>
		/// <param name="ServiceWorks">If a review service works on the application now, which the page shows on its own.</param>
		private void ApplyAsked(KycStatusState State, WaitingFacts Waiting, bool OffersPeople, bool ServiceWorks)
		{
			this.Asked.Clear();

			if (State == KycStatusState.WaitingForPeople && !ServiceWorks)
			{
				foreach (KycReviewRequest Request in KycReviewRequests.Listed(Waiting.Requests, this.shownSentApplicationId))
					this.Asked.Add(this.AskedItemOf(Request));
			}

			this.ShowAsked = this.Asked.Count > 0;
			this.ShowAskSomeoneElse = this.ShowAsked && OffersPeople;
			this.AskedCountText = this.ShowAsked && OffersPeople
				? ServiceRef.Localizer[nameof(AppResources.KycAskedCount),
					KycStatusRules.ConfirmationsShown(Waiting.Counted, Waiting.ReviewersNeeded), Waiting.ReviewersNeeded]
				: string.Empty;
		}

		/// <summary>
		/// Makes the row of a person or service the user asked.
		/// </summary>
		/// <param name="Request">The request.</param>
		/// <returns>The row.</returns>
		private KycAskedItem AskedItemOf(KycReviewRequest Request)
		{
			string Name = Request.Kind == KycReviewRequestKind.Service
				? NameOfService(Request)
				: string.IsNullOrWhiteSpace(Request.Name) ? L(nameof(AppResources.KycAskedUnnamed)) : Request.Name;

			DateTime AnsweredUtc = Request.AnsweredUtc ?? Request.AskedUtc;

			(string When, string Chip, Tint ChipTint) = Request.State switch
			{
				KycReviewRequestState.Confirmed => (ServiceRef.Localizer[nameof(AppResources.KycAskedConfirmedAt), WhenText(AnsweredUtc)].Value,
					L(nameof(AppResources.KycAskedConfirmed)), Tint.Teal),
				KycReviewRequestState.Accepted => (ServiceRef.Localizer[nameof(AppResources.KycAskedConfirmedAt), WhenText(AnsweredUtc)].Value,
					L(nameof(AppResources.KycAskedAccepted)), Tint.Blue),
				KycReviewRequestState.Declined => (ServiceRef.Localizer[nameof(AppResources.KycAskedAnsweredAt), WhenText(AnsweredUtc)].Value,
					L(nameof(AppResources.KycAskedDeclined)), Tint.Grey),
				KycReviewRequestState.Failed => (ServiceRef.Localizer[nameof(AppResources.KycAskedAnsweredAt), WhenText(AnsweredUtc)].Value,
					L(nameof(AppResources.KycAskedFailed)), Tint.Orange),
				_ => (ServiceRef.Localizer[nameof(AppResources.KycAskedAt), WhenText(Request.AskedUtc)].Value,
					L(nameof(AppResources.KycAskedWaiting)), Tint.Grey)
			};

			return new KycAskedItem(Request, Name, When, Chip, ChipTint);
		}

		/// <summary>
		/// Gets the name of a review service the user asked, as the provider listed it.
		/// </summary>
		/// <param name="Request">The request to the service.</param>
		/// <returns>The name.</returns>
		private static string NameOfService(KycReviewRequest Request)
		{
			return string.IsNullOrWhiteSpace(Request.Name) ? L(nameof(AppResources.KycAskedUnnamed)) : Request.Name;
		}

		/// <summary>
		/// Writes a moment as the list of who was asked shows it: the time today, such as "today at 18:30", or else the date,
		/// such as "12 Mar 2025".
		/// </summary>
		/// <param name="Utc">The moment, in UTC.</param>
		/// <returns>The moment in words.</returns>
		private static string WhenText(DateTime Utc)
		{
			CultureInfo Culture = LocalizationManager.Current.CurrentCulture;
			DateTime Local = IdCardStateMapper.ToUtc(Utc).ToLocalTime();

			return Local.Date == DateTime.Today
				? ServiceRef.Localizer[nameof(AppResources.ChatTimeToday), Local.ToString("t", Culture)]
				: Local.ToString("d MMM yyyy", Culture);
		}

		/// <summary>
		/// Gets what people who confirm the user do, as an option, with how many the provider counts.
		/// </summary>
		/// <returns>The text.</returns>
		private string PeopleDescription()
		{
			return this.reviewersNeeded == 1
				? L(nameof(AppResources.KycPeersDescriptionOne))
				: ServiceRef.Localizer[nameof(AppResources.KycPeersDescription), Math.Max(this.reviewersNeeded, 1)];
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
			this.activeServicePetitionId = null;
			this.StateKey = KycStatusRules.KeyOf(KycStatusState.LoadFailed);
			this.ChipTint = KycStatusRules.TintOf(KycStatusState.LoadFailed);
			this.PrimaryAction = KycStatusRules.ActionOf(KycStatusState.LoadFailed);
			this.IsActionALink = false;
			this.ChipText = string.Empty;
			this.TitleText = L(nameof(AppResources.KycStatusErrorTitle));
			this.DescriptionText = L(nameof(AppResources.KycStatusErrorBody));
			this.PrimaryActionText = L(nameof(AppResources.TryAgain));
			this.CanWithdraw = false;
			this.ApplySections(KycStatusSections.None);
			this.ShowNotifications = false;
			this.ShowsSteps = false;
			this.StepSpokenText = string.Empty;
			this.ShowTimeline = false;
			this.HasIssues = false;
			this.MessageText = null;
			this.ShowOpenDetails = false;
			this.HasConfirmedDetails = false;
			this.ShowChoices = false;
			this.HasServices = false;
			this.ShowPeopleChoice = false;
			this.ShowAsked = false;
			this.ShowAskSomeoneElse = false;
			this.AskedCountText = string.Empty;
			this.ShowServiceWaiting = false;
			this.ShowServiceFailed = false;
			this.CanOpenServiceAgain = false;
			this.Issues.Clear();
			this.OpenDetails.Clear();
			this.ConfirmedDetails.Clear();
			this.Services.Clear();
			this.Asked.Clear();
			this.StatusRows.Clear();
			this.ApplyFixesLeft();
		}

		/// <summary>
		/// Gets the chip, the heading and the line under it for a state. They follow the ID card on Home.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <param name="NeedsChanges">What the reviewer asked the user to change, if anything.</param>
		/// <param name="Confirmed">How many people the profile counts as having confirmed the application shown.</param>
		/// <param name="Details">What the automatic check confirmed and left open.</param>
		/// <returns>The texts.</returns>
		private (string Chip, string Title, string Description) TextsOf(KycStatusState State, KycNeedsChangesList NeedsChanges, int Confirmed,
			KycReviewDetailList Details)
		{
			switch (State)
			{
				case KycStatusState.NotSent:
					return (L(nameof(AppResources.IdCardChipNotSent)), L(nameof(AppResources.IdCardNotSentTitle)), L(nameof(AppResources.IdCardNotSentBody)));

				case KycStatusState.Checking:
					return (L(nameof(AppResources.IdCardChipChecking)), L(nameof(AppResources.KycCheckingTitle)), L(nameof(AppResources.KycCheckingBody)));

				case KycStatusState.WaitingForPeople:
					string Chip = L(nameof(AppResources.IdCardChipWaitingConfirmation));
					if (Details.Open.Count == 0)
					{
						// As the ID card on Home says it: never that no one has confirmed the user.
						return Confirmed switch
						{
							<= 0 => (Chip, L(nameof(AppResources.IdCardWaitingConfirmationTitle)), L(nameof(AppResources.IdCardWaitingConfirmationBody))),
							1 => (Chip, L(nameof(AppResources.IdCardWaitingTitle)), L(nameof(AppResources.IdCardWaitingBodyOne))),
							_ => (Chip, L(nameof(AppResources.IdCardWaitingTitle)), ServiceRef.Localizer[nameof(AppResources.IdCardWaitingBodyMany), Confirmed].Value)
						};
					}

					// An operator checks by hand what the automatic check couldn't confirm, and the user needn't act. Who checks is
					// never named.
					return (Chip, L(nameof(AppResources.KycOperatorReviewTitle)), L(nameof(AppResources.KycOperatorReviewBody)));

				case KycStatusState.NeedsChanges:
					string NeedsChangesTitle = NeedsChanges.Items.Count switch
					{
						0 => L(nameof(AppResources.IdCardNeedsChangesTitle)),
						1 => L(nameof(AppResources.KycFixOneThingTitle)),
						_ => ServiceRef.Localizer[nameof(AppResources.KycFixThingsTitle), NeedsChanges.Items.Count]
					};
					string NeedsChangesBody = NeedsChanges.HasItems
						? this.NeedsChangesBodyText()
						: this.NeedsChangesFallbackText();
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

				case KycStatusState.RanOutOfTime:
					return (L(nameof(AppResources.IdCardChipRanOutOfTime)), L(nameof(AppResources.IdCardRanOutOfTimeTitle)),
						L(nameof(AppResources.IdCardRanOutOfTimeBody)));

				case KycStatusState.ContactNotConfirmed:
					return (L(nameof(AppResources.IdCardChipNotApproved)), L(nameof(AppResources.KycContactRejectedTitle)),
						this.ContactRejectedBodyText());

				default:
					return (L(nameof(AppResources.IdCardChipChecking)), L(nameof(AppResources.KycCheckingTitle)), L(nameof(AppResources.KycCheckingBody)));
			}
		}

		/// <summary>
		/// Gets the line under the heading of an application that needs changes: that everything else is kept, or, when the
		/// document's chip is read again before sending, that the passport's, the ID's or the document's chip is read again.
		/// </summary>
		/// <returns>The text.</returns>
		private string NeedsChangesBodyText()
		{
			if (!this.readsChipAgain)
				return L(nameof(AppResources.KycNeedsChangesBody));

			return this.DocumentChipText(
				nameof(AppResources.KycNeedsChangesBodyPassportChip),
				nameof(AppResources.KycNeedsChangesBodyIdChip),
				nameof(AppResources.KycNeedsChangesBodyDocumentChip));
		}

		/// <summary>
		/// Gets the line under the heading of an application that needs changes when the review names no detail: fix it and
		/// send it again, and, when the document's chip is read again before sending, that the chip is read too.
		/// </summary>
		/// <returns>The text.</returns>
		private string NeedsChangesFallbackText()
		{
			if (!this.readsChipAgain)
				return L(nameof(AppResources.IdCardNeedsChangesBody));

			return this.DocumentChipText(
				nameof(AppResources.KycNeedsChangesFallbackPassportChip),
				nameof(AppResources.KycNeedsChangesFallbackIdChip),
				nameof(AppResources.KycNeedsChangesFallbackDocumentChip));
		}

		/// <summary>
		/// Gets the line under the heading of an application the server rejected because its phone number and email address
		/// could not be confirmed: they need fresh codes, and, when the document's chip is read again before sending, that the
		/// passport's, the ID's or the document's chip is read too. The details and photos are kept.
		/// </summary>
		/// <returns>The text.</returns>
		private string ContactRejectedBodyText()
		{
			if (!this.readsChipAgain)
				return L(nameof(AppResources.KycContactRejectedBody));

			return this.DocumentChipText(
				nameof(AppResources.KycContactRejectedBodyPassportChip),
				nameof(AppResources.KycContactRejectedBodyIdChip),
				nameof(AppResources.KycContactRejectedBodyDocumentChip));
		}

		/// <summary>
		/// Gets the text that names the scanned document's chip the way the document is called
		/// (<see cref="KycChipReadoutRules.DocumentOf"/>): the passport's, the ID's, or the document's.
		/// </summary>
		/// <param name="PassportKey">The text for a passport.</param>
		/// <param name="IdCardKey">The text for an ID card.</param>
		/// <param name="DocumentKey">The text for any other document, or when the kind is not known.</param>
		/// <returns>The localized text.</returns>
		private string DocumentChipText(string PassportKey, string IdCardKey, string DocumentKey)
		{
			return KycChipReadoutRules.DocumentOf(this.shownReference?.TravelDocumentMrz) switch
			{
				KycChipDocument.Passport => L(PassportKey),
				KycChipDocument.IdCard => L(IdCardKey),
				_ => L(DocumentKey)
			};
		}

		/// <summary>
		/// Gets if the application shown was sent with the document's chip read (<see cref="KycReplaceRules.CarriesChipCheck"/>).
		/// When the form can't be read, the readout's file is looked for under its usual name.
		/// </summary>
		/// <param name="Reference">The application on the phone.</param>
		/// <param name="Sent">The application as it was sent, if the phone holds it.</param>
		/// <returns>If it carries a chip check.</returns>
		private static async Task<bool> CarriesChipCheckAsync(KycReference? Reference, LegalIdentity? Sent)
		{
			if (Reference is null)
				return false;

			string ChipFileName = KycNfcEvidencePolicy.DefaultAttachmentName;
			try
			{
				KycProcess? Process = await Reference.GetProcess(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
				string? Named = Process?.EvidencePolicy.TravelDocument.Nfc.AttachmentName;
				if (!string.IsNullOrWhiteSpace(Named))
					ChipFileName = Named;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			return KycReplaceRules.CarriesChipCheck(
				Reference.NfcReadoutXml,
				string.Equals(Reference.SubmittedVerificationMethod, KycService.NfcVerificationMethod, StringComparison.OrdinalIgnoreCase),
				Sent?.Attachments?.Select(Attachment => Attachment.FileName),
				ChipFileName);
		}

		/// <summary>
		/// Gets if the document's chip is read again before an application that needs changes is sent: the provider's form
		/// reads the chip, the phone can, and the chip read that was sent can't go with the next application
		/// (<see cref="KycDocumentRules.MustReadChipBeforeSending"/>, <see cref="KycChipReadoutRules.IsReadoutCurrent"/>).
		/// </summary>
		/// <param name="Reference">The application on the phone.</param>
		/// <returns>If the chip is read again. When that can't be told, it is not said.</returns>
		private static async Task<bool> ReadsChipBeforeSendingAsync(KycReference? Reference)
		{
			if (Reference is null)
				return false;

			try
			{
				KycProcess? Process = await Reference.GetProcess(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
				if (Process is null)
					return false;

				KycNfcEvidencePolicy Chip = Process.EvidencePolicy.TravelDocument.Nfc;
				bool ChipOffered = Process.ApplicationPolicy.Mode == KycApplicationMode.Preview &&
					Chip.Enabled &&
					ServiceRef.Provider.GetRequiredService<NeuroAccessMaui.Services.Nfc.INfcIsoDepSessionService>().IsPlatformSupported;
				bool HasCurrentReadout = KycChipReadoutRules.IsReadoutCurrent(
					!string.IsNullOrWhiteSpace(Reference.NfcReadoutXml),
					Reference.NfcReadoutSeedId,
					Reference.ReservedPreviewIdentityId);

				return KycDocumentRules.MustReadChipBeforeSending(
					ChipOffered,
					Chip.Enabled && Chip.Required,
					Reference.HasFullTravelDocumentMrz,
					HasCurrentReadout,
					Reference.TravelDocumentChipSkipped);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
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
				KycStatusState.ContactNotConfirmed => this.readsChipAgain
					? L(nameof(AppResources.KycConfirmAndReadChip))
					: L(nameof(AppResources.KycConfirmAndSend)),
				KycStatusState.Approved => L(nameof(AppResources.IdCardShowMyId)),
				KycStatusState.NotApproved or KycStatusState.Replaced or KycStatusState.RanOutOfTime => L(nameof(AppResources.IdCardApplyAgain)),
				KycStatusState.Expired => L(nameof(AppResources.IdCardRenew)),
				KycStatusState.Blocked => L(nameof(AppResources.IdCardGetNewId)),
				KycStatusState.LoadFailed => L(nameof(AppResources.TryAgain)),
				_ => L(nameof(AppResources.KycSeeWhatYouSent))
			};
		}

		/// <summary>
		/// Builds the timeline, with the time the application was sent when it is known. While a review service works on the
		/// application, the page shows the service on its own, without the timeline.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <param name="ServiceWorks">If a review service works on the application now.</param>
		private void BuildTimeline(KycStatusState State, bool ServiceWorks)
		{
			this.StatusRows.Clear();

			IReadOnlyList<KycTimelineStep> Steps = KycStatusRules.StepsOf(State);
			IReadOnlyList<KycTimelineStepState> States = KycStatusRules.TimelineOf(State);
			if (ServiceWorks || Steps.Count == 0 || Steps.Count != States.Count)
			{
				this.ShowTimeline = false;
				return;
			}

			for (int i = 0; i < Steps.Count; i++)
			{
				(string Title, string Description) = this.TimelineTextsOf(Steps[i], States[i]);
				this.AddTimelineRow(Title, Description, States[i], i == Steps.Count - 1);
			}

			this.ShowTimeline = true;
		}

		/// <summary>
		/// Gets the title and the line of a step on the timeline.
		/// </summary>
		/// <param name="Step">The step.</param>
		/// <param name="StepState">Where the application is in relation to the step.</param>
		/// <returns>The texts.</returns>
		private (string Title, string Description) TimelineTextsOf(KycTimelineStep Step, KycTimelineStepState StepState)
		{
			switch (Step)
			{
				case KycTimelineStep.Sent:
					return (L(nameof(AppResources.KycTimelineSent)), this.SentText());

				case KycTimelineStep.Checked:
					return (L(nameof(AppResources.IdCardChipChecking)), L(nameof(AppResources.KycApplicationStatusTimelineReviewDescription)));

				case KycTimelineStep.CheckedAutomatically:
					string Checked = StepState == KycTimelineStepState.Current ? L(nameof(AppResources.KycTimelineInProgress)) : string.Empty;
					return (L(nameof(AppResources.KycTimelineAutomatic)), Checked);

				default:
					string Ready = StepState switch
					{
						KycTimelineStepState.Current => L(nameof(AppResources.KycTimelineFinishingBody)),
						KycTimelineStepState.Upcoming => L(nameof(AppResources.KycTimelineReadyBody)),
						_ => string.Empty
					};
					return (L(nameof(AppResources.KycStatusApprovedTitle)), Ready);
			}
		}

		/// <summary>
		/// Adds a step to the timeline, with what screen readers say for it, since its state is drawn only as a dot.
		/// </summary>
		/// <param name="Title">The step's title.</param>
		/// <param name="Description">The step's line, or an empty string.</param>
		/// <param name="State">Where the application is in relation to the step.</param>
		/// <param name="IsLast">If the step is the last.</param>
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
		/// Gets a localized text.
		/// </summary>
		/// <param name="Key">The text's key.</param>
		/// <returns>The text.</returns>
		private static string L(string Key)
		{
			return ServiceRef.Localizer[Key];
		}

		/// <summary>
		/// Gets a localized text by its name, with its values put in, for the rules that write texts without MAUI.
		/// </summary>
		/// <param name="Key">The text's key.</param>
		/// <param name="Arguments">The values, if any.</param>
		/// <returns>The text.</returns>
		private static string Localize(string Key, object[] Arguments)
		{
			return Arguments.Length == 0
				? ServiceRef.Localizer[Key].Value
				: ServiceRef.Localizer[Key, Arguments].Value;
		}
	}
}
