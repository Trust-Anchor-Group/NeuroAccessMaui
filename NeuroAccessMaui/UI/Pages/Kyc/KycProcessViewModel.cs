using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Data;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Identity.ContactChange;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.Kyc.Actions;
using NeuroAccessMaui.Services.Kyc.Domain;
using NeuroAccessMaui.Services.Kyc.Models;
using NeuroAccessMaui.Services.Kyc.Photography;
using NeuroAccessMaui.Services.Kyc.ViewModels;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Photos;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI;
using NeuroAccessMaui.UI.MVVM;
using NeuroAccessMaui.UI.MVVM.Building;
using NeuroAccessMaui.UI.MVVM.Policies;
using NeuroAccessMaui.UI.MVVM.Reentrancy;
using NeuroAccessMaui.UI.Pages.Applications.Applications;
using NeuroAccessMaui.UI.Pages.Applications.ApplyId;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using SkiaSharp;
using Waher.Content.Html.Elements;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Contracts.EventArguments;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Orchestrates the interactive KYC flow, covering navigation, validation, summary projection, persistence scheduling, peer review, and submission.
	/// </summary>
	public partial class KycProcessViewModel : BaseViewModel, IDisposable, IKeyboardInsetAware
	{
		/// <summary>
		/// The standard tag of a legal ID's photo of its holder, as the ID pages read it.
		/// </summary>
		private const string profilePhotoMapping = "ProfilePhoto";

		/// <summary>
		/// How long a step of opening the application may take before the page stops waiting for it, says the application
		/// could not be opened and offers to try again.
		/// </summary>
		private static readonly TimeSpan openStepTimeout = TimeSpan.FromSeconds(30);

		/// <summary>
		/// The steps of opening the application, each with a time limit, and the step that runs, which is logged when opening
		/// fails.
		/// </summary>
		private readonly KycOpenSteps openSteps = new(openStepTimeout);

		private readonly IKycService kycService = ServiceRef.KycService;
		private readonly KycActionRegistry actionRegistry = ServiceRef.Provider.GetRequiredService<KycActionRegistry>();
		private readonly KycEvidenceValidationService evidenceValidationService = ServiceRef.Provider.GetRequiredService<KycEvidenceValidationService>();
		private readonly KycContentPolicyService contentPolicyService = new KycContentPolicyService();
		private bool disposedValue; // Disposal flag
		private readonly KycProcessNavigationArgs? navigationArguments;
		private KycProcess? process;
		private KycReference? kycReference;
		private int currentPageIndex = 0;
		private KycNavigationSnapshot navigation = new KycNavigationSnapshot(0, -1, KycFlowState.Form);
		private bool applicationSent;

		/// <summary>
		/// The server's copy of the reservation whose sending had begun and is finished by this send, or null when the send
		/// completes the reservation as usual (<see cref="KycReservationRecovery.FinishSending"/>).
		/// </summary>
		private LegalIdentity? reservationToFinish;
		private string? applicationId;
		private readonly ReentrancyGuard navigationGuard = new();
		private readonly ReentrancyGuard applyGuard = new();
		private IKycPageAction? currentPageAction;
		private int currentPageActionRefreshVersion;
		private int? fixesLeft;
		private readonly CancellationTokenSource lifetime = new CancellationTokenSource();
		private Tuple<string, ImageSource>? summaryPhotoCache;

		private List<Property> mappedValues;
		private List<LegalIdentityAttachment> attachments;

		private bool editingFromSummary;
		[ObservableProperty] private bool isLoading;

		/// <summary>
		/// If the application could not be opened, because a step of opening it failed or took too long. The page then says
		/// so and offers to try again, instead of loading for ever. The form stays hidden, as while loading.
		/// </summary>
		[ObservableProperty]
		private bool hasOpenFailed;

		/// <summary>
		/// Gets a value indicating whether the page shows that it is opening the application.
		/// </summary>
		public bool ShowOpening => this.IsLoading && !this.HasOpenFailed;

		partial void OnHasOpenFailedChanged(bool value)
		{
			this.OnPropertyChanged(nameof(this.ShowOpening));
		}

		/// <summary>
		/// Gets or sets a value indicating whether the application has been sent and waits for a decision, so the summary
		/// only shows what was sent.
		/// </summary>
		[ObservableProperty]
		private bool applicationSentPublic;

		[ObservableProperty] private int currentPagePosition;
		[ObservableProperty] private KycPage? currentPage;
		[ObservableProperty] private string? currentPageTitle;
		[ObservableProperty] private string? currentPageDescription;
		[ObservableProperty] private bool hasCurrentPageDescription;
		[ObservableProperty] private ReadOnlyObservableCollection<KycSection>? currentPageSections;
		[ObservableProperty] private bool hasSections;

		/// <summary>
		/// Gets or sets a value indicating whether the application is being sent.
		/// </summary>
		[ObservableProperty] private bool isSubmitting;

		[ObservableProperty] private bool hasCurrentPageAction;
		[ObservableProperty] private bool currentPageActionIsEnabled;
		[ObservableProperty] private bool currentPageActionIsBusy;
		[ObservableProperty] private string currentPageActionTitle = string.Empty;
		[ObservableProperty] private string currentPageActionDescription = string.Empty;
		[ObservableProperty] private string currentPageActionStatusText = string.Empty;
		[ObservableProperty] private string currentPageActionPrimaryText = string.Empty;
		[ObservableProperty] private string currentPageActionWarningText = string.Empty;
		[ObservableProperty] private string currentPageActionErrorText = string.Empty;
		[ObservableProperty] private bool hasCurrentPageActionTitle;
		[ObservableProperty] private bool hasCurrentPageActionDescription;
		[ObservableProperty] private bool hasCurrentPageActionStatusText;
		[ObservableProperty] private bool hasCurrentPageActionPrimaryText;
		[ObservableProperty] private bool hasCurrentPageActionWarningText;
		[ObservableProperty] private bool hasCurrentPageActionErrorText;

		[ObservableProperty] private ObservableCollection<DisplayQuad> personalInformationSummary;
		[ObservableProperty] private ObservableCollection<DisplayQuad> addressInformationSummary;
		[ObservableProperty] private ObservableCollection<DisplayQuad> attachmentInformationSummary;
		[ObservableProperty] private ObservableCollection<DisplayQuad> companyInformationSummary;
		[ObservableProperty] private ObservableCollection<DisplayQuad> companyAddressSummary;
		[ObservableProperty] private ObservableCollection<DisplayQuad> companyRepresentativeSummary;
		[ObservableProperty] private ObservableCollection<string> invalidatedItems = new ObservableCollection<string>();

		/// <summary>
		/// Gets or sets the optional details the user chooses to keep on, or leave out of, the finished identity.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasKeepChoices))]
		private ObservableCollection<KycKeepChoiceItem> keepChoices = new ObservableCollection<KycKeepChoiceItem>();

		/// <summary>
		/// Gets a value indicating whether there are optional details to choose about, so the ID contents step and its summary line apply.
		/// </summary>
		public bool HasKeepChoices => this.KeepChoices.Count > 0;

		/// <summary>
		/// Gets or sets the details every finished identity holds, which the user can't leave out, one on each line, as the
		/// unfolded Always on your ID row lists them.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasAlwaysKept))]
		private string alwaysKeptText = string.Empty;

		/// <summary>
		/// Gets a value indicating whether the ID contents step lists details every finished identity holds.
		/// </summary>
		public bool HasAlwaysKept => !string.IsNullOrWhiteSpace(this.AlwaysKeptText);

		/// <summary>
		/// Gets or sets the first few details every finished identity holds, under the title of the folded Always on your ID
		/// row, such as "Name, address, photo of you and more".
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(AlwaysKeptToggleDescription))]
		private string alwaysKeptSummaryText = string.Empty;

		/// <summary>
		/// Gets or sets a value indicating whether the details every finished identity holds are unfolded.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(AlwaysKeptToggleDescription))]
		private bool isAlwaysKeptExpanded;

		/// <summary>
		/// Gets what screen readers say for the row that folds or unfolds the details every finished identity holds: its
		/// title, the names, and if the list is unfolded.
		/// </summary>
		public string AlwaysKeptToggleDescription => string.Join(", ", ServiceRef.Localizer[nameof(AppResources.KycShowsAlwaysOnId)].Value,
			this.AlwaysKeptSummaryText, this.IsAlwaysKeptExpanded
				? ServiceRef.Localizer[nameof(AppResources.Expanded)].Value
				: ServiceRef.Localizer[nameof(AppResources.Collapsed)].Value);

		/// <summary>
		/// Gets or sets the line of the summary's Your ID shows card that names what the finished ID shows, the first few
		/// details and then "and more".
		/// </summary>
		[ObservableProperty]
		private string showsSummaryText = string.Empty;

		/// <summary>
		/// Gets or sets the line of the summary's Your ID shows card that names the optional details left off, or an empty
		/// text when none is.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasLeftOff))]
		private string leftOffText = string.Empty;

		/// <summary>
		/// Gets a value indicating whether the user left any optional detail off the finished ID.
		/// </summary>
		public bool HasLeftOff => !string.IsNullOrEmpty(this.LeftOffText);

		/// <summary>
		/// The names of the details every finished identity holds, in policy order.
		/// </summary>
		private List<string> alwaysKeptNames = new();

		/// <summary>
		/// Gets a value indicating whether the user can still change which optional details the finished identity shows.
		/// </summary>
		public bool CanChangeKeepChoices => this.HasKeepChoices && !this.ApplicationSentPublic;

		partial void OnKeepChoicesChanged(ObservableCollection<KycKeepChoiceItem> value)
		{
			this.OnPropertyChanged(nameof(this.CanChangeKeepChoices));
		}

		/// <summary>
		/// Gets or sets the details the reviewer asked the user to fix, shown in the rejection card of the summary.
		/// </summary>
		[ObservableProperty] private ObservableCollection<KycReviewIssueItem> reviewIssues = new ObservableCollection<KycReviewIssueItem>();

		/// <summary>
		/// Gets or sets the reviewer's message, shown on its own when the review names no detail to change.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasNeedsChangesMessage))]
		[NotifyPropertyChangedFor(nameof(ShowNeedsChangesFallback))]
		private string? needsChangesMessage;

		/// <summary>
		/// Gets a value indicating whether the reviewer's message is shown on its own.
		/// </summary>
		public bool HasNeedsChangesMessage => !string.IsNullOrWhiteSpace(this.NeedsChangesMessage);

		/// <summary>
		/// Gets a value indicating whether the summary says what the reviewer asked the user to change.
		/// </summary>
		public bool ShowNeedsChanges => this.ShouldShowRejectionBanner || this.HasReviewIssues;

		/// <summary>
		/// Gets a value indicating whether the reviewer asked for changes without naming a detail or giving a message, so
		/// the summary says so in general words.
		/// </summary>
		public bool ShowNeedsChangesFallback => this.ShowNeedsChanges && !this.HasReviewIssues && !this.HasNeedsChangesMessage;

		/// <summary>
		/// Gets a value indicating whether the provider has approved the application and its final ID is not there yet
		/// (<see cref="KycChipReadoutRules.IsAwaitingFinalIdentity"/>). The summary says the ID is being approved, and Send waits
		/// until the final ID arrives or the state changes.
		/// </summary>
		public bool IsAwaitingFinalId
		{
			get
			{
				KycReference? Reference = this.kycReference;
				if (Reference is null || this.applicationSent)
					return false;

				return KycChipReadoutRules.IsAwaitingFinalIdentity(
					KycServerStates.OfApplication(Reference.GetEffectiveApplicationIdentityState()),
					!string.IsNullOrWhiteSpace(Reference.FinalIdentityId),
					Reference.IdentityStage == KycIdentityApplicationStage.FinalizationInProgress);
			}
		}

		/// <summary>
		/// Gets the line above the details the reviewer asked the user to change: change them and send the application
		/// again, and, when the chip is read again before sending, that the document's chip is read too.
		/// </summary>
		public string NeedsChangesSummaryText => this.IsChipReadDue()
			? this.ChipText(
				nameof(AppResources.KycNeedsChangesSummaryPassportChip),
				nameof(AppResources.KycNeedsChangesSummaryIdChip),
				nameof(AppResources.KycNeedsChangesSummaryDocumentChip))
			: ServiceRef.Localizer[nameof(AppResources.KycNeedsChangesSummary)];

		/// <summary>
		/// Gets the line that says, in general words, that the reviewer asked for changes, when the review names no detail and
		/// gives no message, and, when the chip is read again before sending, that the document's chip is read too.
		/// </summary>
		public string NeedsChangesFallbackText => this.IsChipReadDue()
			? this.ChipText(
				nameof(AppResources.KycNeedsChangesFallbackPassportChip),
				nameof(AppResources.KycNeedsChangesFallbackIdChip),
				nameof(AppResources.KycNeedsChangesFallbackDocumentChip))
			: ServiceRef.Localizer[nameof(AppResources.IdCardNeedsChangesBody)];

		/// <summary>
		/// Gets the text that names the scanned document's chip the way the document is called
		/// (<see cref="KycChipReadoutRules.DocumentOf"/>): the passport's, the ID's, or the document's.
		/// </summary>
		/// <param name="PassportKey">The text for a passport.</param>
		/// <param name="IdCardKey">The text for an ID card.</param>
		/// <param name="DocumentKey">The text for any other document, or when the kind is not known.</param>
		/// <returns>The localized text.</returns>
		private string ChipText(string PassportKey, string IdCardKey, string DocumentKey)
		{
			string Key = KycChipReadoutRules.DocumentOf(this.kycReference?.TravelDocumentMrz) switch
			{
				KycChipDocument.Passport => PassportKey,
				KycChipDocument.IdCard => IdCardKey,
				_ => DocumentKey
			};

			return ServiceRef.Localizer[Key];
		}

		/// <summary>
		/// Gets or sets the details on the current form page that were read from the document, from its scanned
		/// machine-readable lines or from its chip, and are locked.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasVerifiedDetails))]
		[NotifyPropertyChangedFor(nameof(CanReportChipDetails))]
		private ObservableCollection<KycVerifiedDetailItem> verifiedDetails = new ObservableCollection<KycVerifiedDetailItem>();

		/// <summary>
		/// Gets a value indicating whether the current form page holds locked details read from the document.
		/// </summary>
		public bool HasVerifiedDetails => this.VerifiedDetails.Count > 0;

		/// <summary>
		/// Gets or sets a value indicating whether the locked details were read from the document's chip, so they are
		/// verified, rather than only scanned from its machine-readable lines. The page says which above them.
		/// </summary>
		[ObservableProperty]
		private bool areDetailsFromChip;

		/// <summary>
		/// Gets a value indicating whether the user can say that details read from the document are wrong, which they can
		/// until the application is sent. Those details can't be changed, so the way out is to scan the document again, or to
		/// type the details in without it when the provider does not require the chip.
		/// </summary>
		public bool CanReportChipDetails => this.HasVerifiedDetails && !this.ApplicationSentPublic;

		/// <summary>
		/// Gets or sets the user's full name, from the standard name details, for the card at the top of the summary. The card
		/// is hidden while it is empty, such as when the form has no name.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasSummaryHeader))]
		private string summaryName = string.Empty;

		/// <summary>
		/// Gets a value indicating whether the summary starts with a card of the user's photo and name.
		/// </summary>
		public bool HasSummaryHeader => !string.IsNullOrWhiteSpace(this.SummaryName);

		/// <summary>
		/// Gets or sets the line under the name: the birth date and nationality or country, when the form has them.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasSummaryBorn))]
		private string summaryBornText = string.Empty;

		/// <summary>
		/// Gets a value indicating whether the card shows the birth date or the country.
		/// </summary>
		public bool HasSummaryBorn => !string.IsNullOrWhiteSpace(this.SummaryBornText);

		/// <summary>
		/// Gets or sets the line that says which document's chip was read, such as "Passport, chip read".
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasSummaryDocument))]
		private string summaryDocumentText = string.Empty;

		/// <summary>
		/// Gets a value indicating whether the card says which document's chip was read.
		/// </summary>
		public bool HasSummaryDocument => !string.IsNullOrWhiteSpace(this.SummaryDocumentText);

		/// <summary>
		/// Gets or sets the photo of the user taken for the application, or null when there is none.
		/// </summary>
		[ObservableProperty]
		private ImageSource? summaryPhoto;

		/// <summary>
		/// Gets a value indicating whether the summary says how many details the reviewer named are left to change, in which
		/// case the application can't be sent again yet.
		/// </summary>
		public bool HasFixesLeft => this.IsInSummary && !this.ApplicationSentPublic && (this.fixesLeft ?? 0) > 0;

		/// <summary>
		/// Gets how many details are left to change, such as "2 things left to fix", or an empty string when none is.
		/// </summary>
		public string FixesLeftText => (this.fixesLeft ?? 0) switch
		{
			<= 0 => string.Empty,
			1 => ServiceRef.Localizer[nameof(AppResources.KycFixesLeftOne)],
			int Left => ServiceRef.Localizer[nameof(AppResources.KycFixesLeft), Left]
		};

		/// <summary>
		/// Gets or sets a value indicating whether the phone number and email address the application sends are confirmed
		/// with fresh codes before it is sent (<see cref="KycContactRules.NeedsCodes"/>), as the summary last found. Send asks
		/// again right before sending, which decides.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowContactCard))]
		[NotifyPropertyChangedFor(nameof(NextButtonText))]
		private bool needsContactCodes;

		/// <summary>
		/// Gets or sets the line of the summary's card that asks to confirm the phone number and email address: when they
		/// were last confirmed, when that is known, and that a code goes to each and the application is sent straight after.
		/// </summary>
		[ObservableProperty]
		private string contactCheckText = string.Empty;

		/// <summary>
		/// Gets a value indicating whether the summary shows the card that asks to confirm the phone number and email address,
		/// which it does until the application is sent.
		/// </summary>
		public bool ShowContactCard => this.NeedsContactCodes && !this.ApplicationSentPublic;

		[ObservableProperty] private string? errorDescription;
		[ObservableProperty] private bool hasErrorDescription;

		[ObservableProperty] private bool hasPersonalInformation;
		[ObservableProperty] private bool hasAddressInformation;
		[ObservableProperty] private bool hasAttachments;

		/// <summary>
		/// Gets or sets a value indicating whether the document's chip has been read, so the application is sent with the chip
		/// read. The summary offers no chip read: the chip is read on the way to it, after the last page of the form and the step
		/// that chooses what the ID shows.
		/// </summary>
		[ObservableProperty]
		private bool hasNfcReadout;
		[ObservableProperty] private bool hasCompanyInformation;
		[ObservableProperty] private bool hasCompanyAddress;
		[ObservableProperty] private bool hasCompanyRepresentative;
		[ObservableProperty] private bool isNavigating; // Combined busy state for navigation/apply

		// Throttling support for page refresh (avoid per-keystroke SetCurrentPage work)
		private static readonly TimeSpan pageRefreshThrottle = TimeSpan.FromMilliseconds(250);
		private static readonly TimeSpan fieldSnapshotThrottle = TimeSpan.FromMilliseconds(500);
		private readonly ObservableTask<int> pageRefreshTask;
		private readonly ObservableTask<int> fieldSnapshotTask;

		public ObservableCollection<KycPage> Pages => this.process is not null ? this.process.Pages : [];

		public bool IsInSummary => this.navigation.State == KycFlowState.Summary || this.navigation.State == KycFlowState.PendingSummary;

		/// <summary>
		/// Gets a value indicating whether the user is choosing which optional details the finished identity shows.
		/// </summary>
		public bool IsInIdContents => this.navigation.State == KycFlowState.IdContents;

		/// <summary>
		/// Gets a value indicating whether a form page is shown.
		/// </summary>
		public bool ShowForm => !this.IsLoading && !this.IsInSummary && !this.IsInIdContents;

		/// <summary>
		/// Gets a value indicating whether the step where the user chooses what the finished ID shows is on screen.
		/// </summary>
		public bool ShowIdContents => !this.IsLoading && this.IsInIdContents;

		/// <summary>
		/// Gets a value indicating whether the application has the step where the user chooses what the finished ID shows,
		/// before Check and send: a preview application whose form lets the user leave optional details off. It is counted
		/// from the form until the summary's details are built, and from the choices the step shows after that, so the bar
		/// never counts a step the flow skips once it knows.
		/// </summary>
		private bool HasKeepStep =>
			this.process is not null &&
			this.process.ApplicationPolicy.Mode == KycApplicationMode.Preview &&
			KycKeepChoices.GetChoiceGroups(this.process).Count > 0 &&
			(!this.keepChoicesBuilt || this.HasKeepChoices);

		/// <summary>
		/// If the summary's details, and with them the choices of what the ID shows, have been built at least once.
		/// </summary>
		private bool keepChoicesBuilt;

		/// <summary>
		/// Gets a value indicating whether the header shows the steps and where the user is, which it does until the
		/// application is sent.
		/// </summary>
		public bool ShowStepProgress => !this.IsLoading && !this.ApplicationSentPublic;

		/// <summary>
		/// Gets the number of step segments the header draws, or 0 when it draws none.
		/// </summary>
		public int HeaderStepCount => this.ShowStepProgress ? this.DisplayedStepTotal : 0;

		/// <summary>
		/// Gets what screen readers say for the header's steps, such as "Step 2 of 5". It is never shown as text.
		/// </summary>
		public string? HeaderStepDescription
		{
			get
			{
				int StepIndex = this.DisplayedStepIndex;
				int StepTotal = this.DisplayedStepTotal;
				if (!this.ShowStepProgress || StepIndex <= 0 || StepTotal <= 0)
					return null;

				return ServiceRef.Localizer[nameof(AppResources.ContractWizardStepFormat), false, StepIndex, StepTotal];
			}
		}

		/// <summary>
		/// Gets a value indicating whether the footer says that sending is confirmed with the PIN. While details the reviewer
		/// named are left to change, the footer says how many instead.
		/// </summary>
		public bool ShowPinNote => this.IsInSummary && !this.ApplicationSentPublic && !this.IsSubmitting && !this.HasFixesLeft &&
			!this.IsAwaitingFinalId;

		partial void OnIsSubmittingChanged(bool value)
		{
			this.OnPropertyChanged(nameof(this.ShowPinNote));
		}

		/// <summary>
		/// Gets a value indicating whether the summary is shown.
		/// </summary>
		public bool ShowSummary => !this.IsLoading && this.IsInSummary;

		partial void OnIsLoadingChanged(bool value)
		{
			this.OnPropertyChanged(nameof(this.ShowOpening));
			this.OnPropertyChanged(nameof(this.ShowForm));
			this.OnPropertyChanged(nameof(this.ShowIdContents));
			this.OnPropertyChanged(nameof(this.ShowStepProgress));
			this.OnPropertyChanged(nameof(this.HeaderStepCount));
			this.OnPropertyChanged(nameof(this.HeaderStepDescription));
			this.OnPropertyChanged(nameof(this.ShowSummary));
			this.OnPropertyChanged(nameof(this.ShowBottomBar));
			this.OnPropertyChanged(nameof(this.IsFirstStep));
			this.OnPropertyChanged(nameof(this.HeaderBackDescription));
		}

		/// <summary>
		/// Gets the primary button text: send, or send again after changes, in the summary, read the chip and send when the
		/// chip is read again before sending, or confirm and send when the phone number and email address get fresh codes
		/// first; return while editing from it, and otherwise continue.
		/// </summary>
		public string NextButtonText
		{
			get
			{
				if (this.IsInSummary)
				{
					if (this.IsChipReadDue())
						return ServiceRef.Localizer[nameof(AppResources.KycReadChipAndSend)];

					if (this.NeedsContactCodes)
						return ServiceRef.Localizer[nameof(AppResources.KycConfirmAndSend)];

					return this.ShowNeedsChanges
						? ServiceRef.Localizer[nameof(AppResources.KycSendAgain)]
						: ServiceRef.Localizer[nameof(AppResources.SendApplication)];
				}

				if (this.editingFromSummary)
					return ServiceRef.Localizer[nameof(AppResources.Kyc_Return)];

				return ServiceRef.Localizer[nameof(AppResources.Continue)];
			}
		}

		/// <summary>
		/// Gets the heading of the summary: check and send before the application is sent, and what was sent after.
		/// </summary>
		public string SummaryTitle => this.ApplicationSentPublic
			? ServiceRef.Localizer[nameof(AppResources.KycWhatYouSentTitle)]
			: ServiceRef.Localizer[nameof(AppResources.KycCheckAndSendTitle)];

		/// <summary>
		/// Gets a value indicating whether the summary says where the details go, which it does until the application is sent.
		/// </summary>
		public bool ShowSendNote => !this.ApplicationSentPublic;

		/// <summary>
		/// Occurs when the user tries to continue and the current page has invalid fields. The argument is the first
		/// invalid visible field, so the view can bring it into view.
		/// </summary>
		public event EventHandler<ObservableKycField>? ValidationFailed;

		/// <summary>
		/// Occurs when the user opens a field from the summary. The argument is the field, so the view can bring it into view.
		/// </summary>
		public event EventHandler<ObservableKycField>? FieldRevealRequested;

		/// <summary>
		/// Gets where the user is in the form: 1 for its first shown page, one more than the number of shown pages for the step
		/// where the user chooses what the ID shows, when there is one, and one more again for the summary. 0 when it is not
		/// known.
		/// </summary>
		private int FormPosition
		{
			get
			{
				if (this.process is null || this.CurrentPage is null)
					return 0;

				List<KycPage> Visible = this.Pages.Where(Page => Page.IsVisible(this.process.Values)).ToList();
				if (Visible.Count == 0)
					return 0;

				if (this.IsInIdContents)
					return Visible.Count + 1;

				if (this.IsInSummary)
					return Visible.Count + (this.HasKeepStep ? 2 : 1);

				int Index = Visible.IndexOf(this.CurrentPage);
				return Index >= 0 ? Index + 1 : 0;
			}
		}

		/// <summary>
		/// Gets a value indicating whether the application starts by scanning the document to read its chip, which is then the
		/// first step, as the scan page counts it.
		/// </summary>
		private bool HasScanStep =>
			this.process is not null &&
			this.process.ApplicationPolicy.Mode == KycApplicationMode.Preview &&
			this.process.EvidencePolicy.TravelDocument.Nfc.Enabled &&
			ServiceRef.Provider.GetRequiredService<NeuroAccessMaui.Services.Nfc.INfcIsoDepSessionService>().IsPlatformSupported;

		/// <summary>
		/// Gets the one-based step shown to the user, where the summary is the last step. When the application starts by
		/// scanning the document, the scan is the first step (<see cref="KycSteps"/>).
		/// </summary>
		public int DisplayedStepIndex => KycSteps.Number(this.FormPosition, this.HasScanStep);

		/// <summary>
		/// Gets the number of steps shown to the user: the scan of the document when there is one, the visible pages, the step
		/// where the user chooses what the ID shows when there is one, and the summary.
		/// </summary>
		public int DisplayedStepTotal
		{
			get
			{
				if (this.process is null)
					return 0;

				int VisibleCount = this.Pages.Count(Page => Page.IsVisible(this.process.Values));
				return KycSteps.Total(VisibleCount, this.HasScanStep, this.HasKeepStep);
			}
		}

		public bool IsEditingFromSummary => this.editingFromSummary;

		/// <summary>
		/// Gets a value indicating whether the review left details or photos for a person to check.
		/// </summary>
		private bool HasUnvalidatedItems => this.UnvalidatedMappingKeys().Count > 0;

		public bool HasInvalidatedItems => this.InvalidatedItems.Count > 0;

		/// <summary>
		/// Gets a value indicating whether the rejection card lists details to fix.
		/// </summary>
		public bool HasReviewIssues => this.ReviewIssues.Count > 0;

		public bool ShouldShowRejectionBanner => IdCardStateMapper.IsInvalid(this.kycReference?.ApplicationReview) || this.kycReference?.GetEffectiveApplicationIdentityState() == IdentityState.Rejected;

		private void SetEditingFromSummary(bool value)
		{
			if (this.editingFromSummary == value) return;
			this.editingFromSummary = value;
			this.OnPropertyChanged(nameof(this.IsEditingFromSummary));
			this.OnPropertyChanged(nameof(this.NextButtonText));
			this.OnPropertyChanged(nameof(this.IsFirstStep));
			this.OnPropertyChanged(nameof(this.HeaderBackDescription));
		}

		/// <summary>
		/// Gets a value indicating whether the first page of the form is shown, where the header's button closes the form
		/// instead of going back a step.
		/// </summary>
		public bool IsFirstStep => this.ShowForm && !this.editingFromSummary && this.FormPosition == 1;

		/// <summary>
		/// Gets the spoken name of the header's button: Close on the first page of the form, and Back otherwise.
		/// </summary>
		public string HeaderBackDescription => this.IsFirstStep
			? ServiceRef.Localizer[nameof(AppResources.Close)]
			: ServiceRef.Localizer[nameof(AppResources.Back)];

		/// <summary>
		/// Gets the fraction of the visible pages completed, persisted with the KYC snapshot.
		/// </summary>
		public double Progress
		{
			get
			{
				if (this.process is null || this.CurrentPage is null)
					return 0;

				ObservableCollection<KycPage> Visible = [.. this.Pages.Where(p => p.IsVisible(this.process.Values))];
				if (Visible.Count == 0)
					return 0;
				if (this.IsInSummary || this.IsInIdContents)
					return 1;
				int index = Visible.IndexOf(this.CurrentPage);
				if (index < 0)
				{
					// Current page disappeared (visibility rule change) -> treat as start until navigation picks another page.
					return 0;
				}
				return Math.Clamp((double)index / Visible.Count, 0, 1);
			}
		}

		/// <summary>
		/// Gets a value indicating whether any on-screen keyboard is currently visible.
		/// </summary>
		public bool IsKeyboardVisible => this.isKeyboardVisible;

		/// <summary>
		/// Backing field for keyboard visibility state.
		/// </summary>
		private bool isKeyboardVisible;

		/// <summary>
		/// Gets a value indicating whether the bottom navigation bar should be shown.
		/// Hidden while loading, when the application has been sent, or when the keyboard is visible.
		/// </summary>
		public bool ShowBottomBar => !this.IsLoading && !this.ApplicationSentPublic && !this.IsKeyboardVisible;

		/// <summary>
		/// Receives keyboard inset change notifications from the shell.
		/// </summary>
		/// <param name="args">Keyboard inset change arguments.</param>
		public void OnKeyboardInsetChanged(Services.UI.KeyboardInsetChangedEventArgs args)
		{
			bool Visible = args?.IsVisible ?? false;
			if (this.isKeyboardVisible == Visible)
				return;
			this.isKeyboardVisible = Visible;
			this.OnPropertyChanged(nameof(this.IsKeyboardVisible));
			this.OnPropertyChanged(nameof(this.ShowBottomBar));
		}


		public IAsyncRelayCommand NextCommand { get; }
		public IRelayCommand PreviousCommand { get; }

		public KycProcessViewModel()
		{
			this.navigationArguments = ServiceRef.NavigationService.PopLatestArgs<KycProcessNavigationArgs>();
			this.NextCommand = new AsyncRelayCommand(this.ExecuteNextAsync, this.CanExecuteNext);
			this.PreviousCommand = new AsyncRelayCommand(this.ExecutePrevious);
			this.PersonalInformationSummary = new ObservableCollection<DisplayQuad>();
			this.AddressInformationSummary = new ObservableCollection<DisplayQuad>();
			this.AttachmentInformationSummary = new ObservableCollection<DisplayQuad>();
			this.CompanyInformationSummary = new ObservableCollection<DisplayQuad>();
			this.CompanyAddressSummary = new ObservableCollection<DisplayQuad>();
			this.CompanyRepresentativeSummary = new ObservableCollection<DisplayQuad>();
			this.mappedValues = new List<Property>();
			this.attachments = new List<LegalIdentityAttachment>();
			this.ApplicationSentPublic = ServiceRef.TagProfile.IdentityApplication is not null;
			this.pageRefreshTask = new ObservableTaskBuilder()
				.Named("KYC Page Refresh")
				.AutoStart(false)
				.UseTaskRun(false)
				.WithPolicy(Policies.Debounce(pageRefreshThrottle))
				.Run(async context =>
				{
					CancellationToken CancellationToken = context.CancellationToken;
					if (CancellationToken.IsCancellationRequested || this.disposedValue)
					{
						return;
					}

					try
					{
						await MainThread.InvokeOnMainThreadAsync(() =>
						{
							if (CancellationToken.IsCancellationRequested || this.disposedValue)
							{
								return;
							}
							this.SetCurrentPage(this.currentPageIndex);
							this.NextCommand.NotifyCanExecuteChanged();
						});
					}
					catch (TaskCanceledException)
					{
					}
					catch (Exception Ex)
					{
						ServiceRef.LogService.LogException(Ex);
					}
				})
				.Build();
			this.fieldSnapshotTask = new ObservableTaskBuilder()
				.Named("KYC Field Snapshot")
				.AutoStart(false)
				.UseTaskRun(true)
				.WithPolicy(Policies.Debounce(fieldSnapshotThrottle))
				.Run(async context =>
				{
					if (context.CancellationToken.IsCancellationRequested || this.disposedValue)
					{
						return;
					}

					if (this.kycReference is null || this.process is null)
					{
						return;
					}

					KycReference Reference = this.kycReference;
					KycProcess Process = this.process;
					Reference.ApplyEvidenceStateToProcess(Process);
					string? CurrentPageId = this.CurrentPage?.Id;
					KycNavigationSnapshot NavigationSnapshot = this.navigation;
					double ProgressValue = this.Progress;

					await this.kycService.ScheduleSnapshotAsync(Reference, Process, NavigationSnapshot, ProgressValue, CurrentPageId);
				})
				.Build();
		}

		public override async Task OnInitializeAsync()
		{
			this.IsLoading = true;
			await base.OnInitializeAsync();
			await this.OpenAsync();
		}

		/// <summary>
		/// Opens the application, and then the page or action the navigation asked for, if any.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task OpenAsync()
		{
			if (!await this.TryOpenApplicationAsync())
				return;

			string? OpenMapping = this.navigationArguments?.OpenMapping;
			if (!string.IsNullOrWhiteSpace(OpenMapping))
				await this.GoToPageWithMapping(OpenMapping);

			if (this.navigationArguments?.SendAgainWithoutOpen == true)
				MainThread.BeginInvokeOnMainThread(this.StartSendAgainWithoutOpen);
		}

		/// <summary>
		/// Tries to open the application again, after opening it failed.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		[RelayCommand]
		private Task RetryOpenAsync()
		{
			return this.OpenAsync();
		}

		/// <summary>
		/// Opens the application. When a step of opening it fails, or takes longer than <see cref="openStepTimeout"/>, the
		/// failure is logged with the step it stopped at, and the page says the application could not be opened and offers
		/// to try again, instead of loading for ever.
		/// </summary>
		/// <returns>If the application was opened.</returns>
		private async Task<bool> TryOpenApplicationAsync()
		{
			this.HasOpenFailed = false;
			this.IsLoading = true;

			try
			{
				return await this.OpenApplicationAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex,
					new KeyValuePair<string, object?>("Operation", "KYC.OpenApplication"),
					new KeyValuePair<string, object?>("Step", this.openSteps.Current));
				this.HasOpenFailed = true;
				return false;
			}
		}

		/// <summary>
		/// Loads the application's form, sets it up, and shows where the user goes on: a page of the form or the summary.
		/// </summary>
		/// <remarks>
		/// It can run again, when the user tries again after opening failed, so it subscribes to changes only once.
		/// </remarks>
		/// <returns>If the application was opened. When it can't be, the user is told and the page closes.</returns>
		private async Task<bool> OpenApplicationAsync()
		{
			// A failed attempt may have subscribed to the form already. It stops listening before this attempt fills it in.
			this.UnsubscribeProcessHandlers();

			string Lang = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
			this.kycReference = this.navigationArguments?.Reference;
			if (this.kycReference is null)
			{
				await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.KycOpenFailedTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertKycApplicationNotFoundBody)]);
				await this.GoBack();
				return false;
			}

			KycReference Reference = this.kycReference;
			this.process = await this.openSteps.RunAsync("LoadForm", () => Reference.ToProcess(Lang));
			this.OnPropertyChanged(nameof(this.Pages));
			if (this.process is null)
			{
				await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.KycOpenFailedTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertKycFormNotLoadedBody)]);
				await this.GoBack();
				return false;
			}
			this.openSteps.Begin("SetUpForm");
			this.process.Initialize();
			this.RefreshDerivedEvidenceState();
			bool ForceFormResume = this.navigationArguments?.ForceFormResume == true;
			if (this.navigationArguments?.AbandonTravelDocumentAttempt == true)
				await this.openSteps.RunAsync("ForgetScan", this.AbandonTravelDocumentAttemptAsync);
			this.applicationId = this.kycReference.GetActiveApplicationIdentityId();

			string? ActiveApplicationIdentityId = this.kycReference.GetActiveApplicationIdentityId();
			IdentityState? EffectiveApplicationState = this.kycReference.GetEffectiveApplicationIdentityState();
			bool Pending = EffectiveApplicationState == IdentityState.Created && !string.IsNullOrEmpty(ActiveApplicationIdentityId);
			bool Rejected = EffectiveApplicationState == IdentityState.Rejected && !string.IsNullOrEmpty(ActiveApplicationIdentityId);
			this.applicationSent = Pending;
			this.ApplicationSentPublic = Pending;
			// A chip readout goes only with the reservation it was read for. One held without a reservation, such as one kept
			// from an application that was sent and has ended, is let go, so the summary no longer says the chip was read. The
			// scan stays, and the chip is read again before sending. A readout held with a reservation is checked when sending,
			// after the server has said what it holds for the reservation, or before the summary.
			if (!Pending && string.IsNullOrWhiteSpace(this.kycReference.ReservedPreviewIdentityId))
				await this.openSteps.RunAsync("DropOutdatedReadout", this.DropOutdatedReadoutAsync);
			// While a chip read's reservation is held, a field the user emptied stays empty instead of being filled from the
			// current ID, which would outdate the reservation.
			this.openSteps.Begin("FillFromId");
			if (KycDocumentRules.MayPrefillFromProfile(
				Pending || Rejected,
				!string.IsNullOrWhiteSpace(this.kycReference.ReservedPreviewIdentityId)))
			{
				this.PrefillFieldsFromProfile();
			}

			this.openSteps.Begin("WatchChanges");
			ServiceRef.XmppService.IdentityApplicationChanged -= this.XmppService_IdentityApplicationChanged;
			ServiceRef.XmppService.IdentityApplicationChanged += this.XmppService_IdentityApplicationChanged;

			ApplicationReview? ExistingReview = this.kycReference.ApplicationReview;
			if (ExistingReview is not null)
			{
				this.ErrorDescription = ExistingReview.Message;
				this.HasErrorDescription = !string.IsNullOrWhiteSpace(this.ErrorDescription);
				KycInvalidation.ApplyInvalidations(this.process, ExistingReview, this.ErrorDescription);
				this.UpdateReviewIndicators();
			}

			this.process.ClearValidation();
			foreach (KycPage Page in this.process.Pages)
			{
				Page.PropertyChanged += this.Page_PropertyChanged;
				foreach (ObservableKycField Field in Page.AllFields)
					Field.PropertyChanged += this.Field_PropertyChanged;
				foreach (KycSection Section in Page.AllSections)
				{
					Section.PropertyChanged += this.Section_PropertyChanged;
					foreach (ObservableKycField Field in Section.AllFields)
						Field.PropertyChanged += this.Field_PropertyChanged;
				}
			}
			foreach (KycPage Page in this.process.Pages)
				Page.UpdateVisibilities(this.process.Values);

			this.openSteps.Begin("ShowPage");
			int ResumeIndex = -1;
			if (!string.IsNullOrEmpty(this.kycReference.LastVisitedPageId))
			{
				for (int I = 0; I < this.Pages.Count; I++)
				{
					KycPage PageItem = this.Pages[I];
					if (PageItem.Id == this.kycReference.LastVisitedPageId && PageItem.IsVisible(this.process.Values))
					{
						ResumeIndex = I;
						break;
					}
				}
			}

			bool LastWasSummary =
				!ForceFormResume &&
				string.Equals(this.kycReference.LastVisitedMode, "Summary", StringComparison.OrdinalIgnoreCase);

			if (LastWasSummary)
			{
				int FirstInvalid = await this.openSteps.RunAsync("FindPageToShow", this.GetFirstInvalidVisiblePageIndexAsync);
				if (FirstInvalid >= 0)
				{
					// There are invalid fields -> go to first invalid page but mark editing from summary
					this.SetEditingFromSummary(true);
					this.currentPageIndex = FirstInvalid;
					this.CurrentPagePosition = FirstInvalid;
					this.SetCurrentPage(FirstInvalid);
				}
				else if (this.WhatComesAfterLastPage() == KycAfterLastPage.ReadChip)
					this.ShowLastPageBeforeChipRead();
				else
				{
					await this.openSteps.RunAsync("BuildSummary", this.BuildMappedValuesAsync);
					// Keep a valid page index for navigation (use last visited if available else first visible)
					this.currentPageIndex = ResumeIndex >= 0 ? ResumeIndex : this.GetFirstVisibleIndex();
					if (this.currentPageIndex >= 0)
					{
						this.CurrentPagePosition = this.currentPageIndex;
						this.SetCurrentPage(this.currentPageIndex);
					}
					int AnchorIndex = this.currentPageIndex >= 0 ? this.currentPageIndex : this.navigation.AnchorPageIndex;
					this.navigation = this.navigation with { State = KycFlowState.Summary, AnchorPageIndex = AnchorIndex, CurrentPageIndex = AnchorIndex >= 0 ? AnchorIndex : this.navigation.CurrentPageIndex };
					this.SetEditingFromSummary(false);
					this.NotifyNavigationChanged();
				}
			}
			else if (Rejected)
			{
				await this.openSteps.RunAsync("BuildSummary", this.BuildMappedValuesAsync);
				// For rejected applications, allow re-application: show summary but keep a valid page index
				int FirstInvalid = await this.openSteps.RunAsync("FindPageToShow", this.GetFirstInvalidVisiblePageIndexAsync);
				this.currentPageIndex = FirstInvalid >= 0 ? FirstInvalid : this.GetFirstVisibleIndex();
				if (this.currentPageIndex >= 0)
				{
					this.CurrentPagePosition = this.currentPageIndex;
					this.SetCurrentPage(this.currentPageIndex);
				}
				int AnchorIndexRejected = this.currentPageIndex >= 0 ? this.currentPageIndex : this.navigation.AnchorPageIndex;
				this.navigation = this.navigation with { State = KycFlowState.Summary, AnchorPageIndex = AnchorIndexRejected, CurrentPageIndex = AnchorIndexRejected >= 0 ? AnchorIndexRejected : this.navigation.CurrentPageIndex };
				this.SetEditingFromSummary(false);
				this.NotifyNavigationChanged();
			}
			else
			{
				// Normal form resume. After the chip read, or after going on without the chip, which brings the pages of document
				// photos back, the form opens where something is still needed.
				if (KycDocumentRules.OpensWhereSomethingIsNeeded(
					!string.IsNullOrWhiteSpace(this.kycReference.NfcReadoutXml),
					this.kycReference.TravelDocumentChipSkipped))
				{
					int FirstInvalid = await this.openSteps.RunAsync("FindPageToShow", this.GetFirstInvalidVisiblePageIndexAsync);
					this.currentPageIndex = FirstInvalid >= 0 ? FirstInvalid : this.GetFirstVisibleIndex();
					if (this.currentPageIndex >= 0)
					{
						this.navigation = this.navigation with { CurrentPageIndex = this.currentPageIndex };
						this.CurrentPagePosition = this.currentPageIndex;
						this.SetCurrentPage(this.currentPageIndex);
					}

					if (FirstInvalid < 0 && this.WhatComesAfterLastPage() == KycAfterLastPage.ReadChip)
						this.ShowLastPageBeforeChipRead();
					else if (FirstInvalid < 0)
					{
						await this.openSteps.RunAsync("BuildSummary", this.BuildMappedValuesAsync);
						int AnchorIndex = this.currentPageIndex >= 0 ? this.currentPageIndex : this.navigation.AnchorPageIndex;
						this.navigation = this.navigation with { State = KycFlowState.Summary, AnchorPageIndex = AnchorIndex, CurrentPageIndex = AnchorIndex >= 0 ? AnchorIndex : this.navigation.CurrentPageIndex };
						this.SetEditingFromSummary(false);
						this.NotifyNavigationChanged();
					}
				}
				else
				{
					this.currentPageIndex = ResumeIndex >= 0 ? ResumeIndex : this.GetFirstVisibleIndex();
					// Synchronize navigation snapshot so Back() logic and snapshot persistence have correct page index.
					if (this.currentPageIndex >= 0)
						this.navigation = this.navigation with { CurrentPageIndex = this.currentPageIndex };
					this.CurrentPagePosition = this.currentPageIndex; // Property change no longer triggers page set.
					this.SetCurrentPage(this.currentPageIndex);
				}
			}

			this.NotifyProgressUiChanged();
			this.OnPropertyChanged(nameof(this.IsAwaitingFinalId));
			MainThread.BeginInvokeOnMainThread(this.NextCommand.NotifyCanExecuteChanged);
			if (Pending)
			{
				await this.openSteps.RunAsync("BuildSummary", this.BuildMappedValuesAsync);
				int AnchorIndexPending = this.currentPageIndex >= 0 ? this.currentPageIndex : this.navigation.AnchorPageIndex;
				this.navigation = this.navigation with { State = KycFlowState.Summary, AnchorPageIndex = AnchorIndexPending, CurrentPageIndex = AnchorIndexPending >= 0 ? AnchorIndexPending : this.navigation.CurrentPageIndex };
				this.SetEditingFromSummary(false);
				this.NotifyNavigationChanged();
			}
			this.IsLoading = false;
			return true;
		}

		/// <summary>
		/// Starts replacing the application that waits for review with one without the details that wait for a person to
		/// check them, for a page opened to do that. It runs once the summary shows what was sent, and asks the user as a tap
		/// on the summary would.
		/// </summary>
		private void StartSendAgainWithoutOpen()
		{
			if (this.RemovePendingAndResubmitCommand.CanExecute(null))
				this.RemovePendingAndResubmitCommand.Execute(null);
		}

		private async Task AbandonTravelDocumentAttemptAsync()
		{
			if (this.kycReference is null)
				return;

			await this.ForgetReservedPreviewIdentityAsync();

			this.kycReference.TravelDocumentMrz = null;
			this.kycReference.TravelDocumentMrzUpdatedUtc = null;
			this.kycReference.NfcReadoutXml = null;
			this.kycReference.NfcReadoutUpdatedUtc = null;
			this.kycReference.NfcReadoutSeedId = null;
			this.kycReference.NfcVerifiedFieldIds = null;
			this.kycReference.ReservedFieldFingerprints = null;
			this.kycReference.ScannedFieldIds = null;
			this.kycReference.TravelDocumentChipSkipped = false;
			this.kycReference.LastVisitedMode = "Form";
			this.kycReference.LastVisitedPageId = null;
			this.kycReference.Version++;
			this.kycReference.UpdatedUtc = DateTime.UtcNow;
			await this.kycService.SaveKycReferenceAsync(this.kycReference);
			this.RefreshDerivedEvidenceState();
		}

		private async Task ForgetReservedPreviewIdentityAsync()
		{
			string ReservedPreviewIdentityId = this.kycReference?.ReservedPreviewIdentityId?.Trim() ?? string.Empty;
			if (this.kycReference is null || string.IsNullOrWhiteSpace(ReservedPreviewIdentityId))
				return;

			bool ClearMatchingProfileApplication = this.kycReference.IsUnsubmittedReservedPreviewIdentity(ReservedPreviewIdentityId) &&
				string.Equals(ServiceRef.TagProfile.IdentityApplication?.Id, ReservedPreviewIdentityId, StringComparison.OrdinalIgnoreCase);
			if (ClearMatchingProfileApplication)
				await ServiceRef.TagProfile.SetIdentityApplication(null, true);

			await this.kycService.ForgetReservedPreviewIdentityAsync(this.kycReference, ReservedPreviewIdentityId);
		}

		private int GetFirstVisibleIndex()
		{
			if (this.process is null) return -1;
			this.RefreshDerivedEvidenceState();
			for (int I = 0; I < this.Pages.Count; I++)
			{
				if (this.Pages[I].IsVisible(this.process.Values)) return I;
			}
			return -1;
		}

		/// <summary>
		/// Gets the index of the last page of the form that is shown.
		/// </summary>
		/// <returns>The index, or -1 when no page is shown.</returns>
		private int GetLastVisibleIndex()
		{
			if (this.process is null) return -1;
			this.RefreshDerivedEvidenceState();
			for (int I = this.Pages.Count - 1; I >= 0; I--)
			{
				if (this.Pages[I].IsVisible(this.process.Values)) return I;
			}
			return -1;
		}

		/// <summary>
		/// Gets a value indicating whether the provider's form offers the chip read and the phone can read chips.
		/// </summary>
		private bool IsChipOffered =>
			this.process is not null &&
			this.process.ApplicationPolicy.Mode == KycApplicationMode.Preview &&
			this.process.EvidencePolicy.TravelDocument.Nfc.Enabled &&
			ServiceRef.Provider.GetRequiredService<NeuroAccessMaui.Services.Nfc.INfcIsoDepSessionService>().IsPlatformSupported;

		/// <summary>
		/// Gets a value indicating whether the provider's form requires the chip, so sending waits for the chip read, as the
		/// check before sending (<see cref="KycEvidenceValidationService"/>) decides.
		/// </summary>
		private bool IsChipRequired =>
			this.process is not null &&
			this.process.EvidencePolicy.TravelDocument.Nfc.Enabled &&
			this.process.EvidencePolicy.TravelDocument.Nfc.Required;

		/// <summary>
		/// Decides what comes after the last page of the form (<see cref="KycDocumentRules.AfterLastPage"/>): the chip read,
		/// which scans the document first when nothing is scanned, or the summary. Nothing comes before the summary once the
		/// application is sent, nor while the provider's changes are made to a sent application: its summary says that the
		/// chip is read again, and sending opens the chip read (<see cref="TryRedirectToChipReadAsync"/>).
		/// </summary>
		/// <returns>What comes after the last page.</returns>
		private KycAfterLastPage WhatComesAfterLastPage()
		{
			if (this.process is null || this.kycReference is null || this.applicationSent || this.ShowNeedsChanges)
				return KycAfterLastPage.Summary;

			this.RefreshDerivedEvidenceState();
			bool HasReadout = !string.IsNullOrWhiteSpace(this.kycReference.NfcReadoutXml);

			return KycDocumentRules.AfterLastPage(
				this.IsChipOffered,
				this.IsChipRequired,
				this.kycReference.HasFullTravelDocumentMrz,
				HasReadout,
				this.kycReference.TravelDocumentChipSkipped,
				HasReadout && (this.IsReservationOutdated() || this.IsReadoutForAnotherIdentity()));
		}

		/// <summary>
		/// Gets if the chip readout belongs to what the application sent: it waits for review, or was approved and its final
		/// ID is not made yet, which takes the readout along (<see cref="KycChipReadoutRules.BelongsToSentApplication"/>).
		/// Such a readout is never let go here.
		/// </summary>
		/// <returns>If the readout belongs to the sent application.</returns>
		private bool ReadoutBelongsToSentApplication()
		{
			KycReference? Reference = this.kycReference;
			if (Reference is null)
				return false;

			return this.applicationSent || KycChipReadoutRules.BelongsToSentApplication(
				KycServerStates.OfApplication(Reference.GetEffectiveApplicationIdentityState()),
				!string.IsNullOrWhiteSpace(Reference.FinalIdentityId));
		}

		/// <summary>
		/// Gets if the chip readout can't be sent with the reservation held, because it was read for another identity, before
		/// the app kept which one, or while no reservation is held (<see cref="KycChipReadoutRules.IsReadoutOutdated"/>). A
		/// readout that belongs to a sent application is never outdated.
		/// </summary>
		/// <returns>If the readout is outdated.</returns>
		private bool IsReadoutForAnotherIdentity()
		{
			KycReference? Reference = this.kycReference;
			if (Reference is null || this.ReadoutBelongsToSentApplication())
				return false;

			return KycChipReadoutRules.IsReadoutOutdated(
				!string.IsNullOrWhiteSpace(Reference.NfcReadoutXml),
				Reference.NfcReadoutSeedId,
				Reference.ReservedPreviewIdentityId);
		}

		/// <summary>
		/// Gets if the chip must be read before the application can be sent, such as after the provider asked for changes to
		/// a sent application, whose chip read can't go with the next one (<see cref="KycDocumentRules.MustReadChipBeforeSending"/>).
		/// It changes nothing, so the page's texts can ask it.
		/// </summary>
		/// <returns>If a chip read is due.</returns>
		private bool IsChipReadDue()
		{
			KycReference? Reference = this.kycReference;
			if (Reference is null || this.process is null || this.ApplicationSentPublic || this.ReadoutBelongsToSentApplication())
				return false;

			bool HasReadout = !string.IsNullOrWhiteSpace(Reference.NfcReadoutXml);
			bool HasCurrentReadout = HasReadout && !this.IsReadoutForAnotherIdentity() && !this.IsReservationOutdated();

			return KycDocumentRules.MustReadChipBeforeSending(
				this.IsChipOffered,
				this.IsChipRequired,
				Reference.HasFullTravelDocumentMrz,
				HasCurrentReadout,
				Reference.TravelDocumentChipSkipped);
		}

		/// <summary>
		/// Gets if the chip read's reservation no longer holds what the form holds, because a value differs from the one it had
		/// when the chip was read (<see cref="KycDocumentRules.IsReservationOutdated"/>).
		/// </summary>
		/// <returns>If the reservation is outdated.</returns>
		private bool IsReservationOutdated()
		{
			if (this.process is null || this.kycReference is null)
				return false;

			return KycDocumentRules.IsReservationOutdated(
				!string.IsNullOrWhiteSpace(this.kycReference.ReservedPreviewIdentityId),
				this.kycReference.ReservedFieldFingerprints,
				KycReference.GetReservableFieldValues(this.process));
		}

		/// <summary>
		/// Opens the chip read when it comes after the last page of the form, and after the step that chooses what the ID shows
		/// when there is one, on the travel document page, which then leads to the summary. With nothing scanned, which happens only when the provider requires the chip, the page scans the
		/// document first. An outdated chip read is let go first, and the scan is kept. Its reservation goes with it when the
		/// reservation no longer holds what the form holds; a chip read made for another identity goes alone, and the chip
		/// read reuses the reservation when it still holds what the form holds.
		/// </summary>
		/// <returns><c>true</c> if the chip read was opened, so the summary is not shown; otherwise, <c>false</c>.</returns>
		private async Task<bool> TryOpenChipReadAsync()
		{
			if (this.kycReference is null || this.process is null || this.WhatComesAfterLastPage() != KycAfterLastPage.ReadChip)
				return false;

			if (!string.IsNullOrWhiteSpace(this.kycReference.NfcReadoutXml))
			{
				if (this.IsReservationOutdated())
					await this.DiscardChipReadAsync();
				else
					await this.DropChipReadoutAsync();
			}

			await this.kycService.FlushSnapshotAsync(this.kycReference, this.process, this.navigation, this.Progress, this.CurrentPage?.Id);
			// Back from the chip read returns to this form. Inherited, it would take the form's own Pop2 and land on the scan page
			// under the form, which asks for the document to be scanned again.
			await ServiceRef.NavigationService.GoToAsync(nameof(KycTravelDocumentPage), new KycProcessNavigationArgs(this.kycReference)
			{
				ReadChip = true
			}, BackMethod.Pop);
			return true;
		}

		/// <summary>
		/// Lets go of a chip read whose reservation can't be sent, and of the reservation, so the chip is read again.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task DiscardChipReadAsync()
		{
			if (this.kycReference is null)
				return;

			await this.ForgetReservedPreviewIdentityAsync();
			await this.DropChipReadoutAsync();
		}

		/// <summary>
		/// Lets go of a chip readout that can't be sent with the reservation held, and keeps the scan and the reservation.
		/// The chip is read again before sending, and that read reuses the reservation when it still holds what the form
		/// holds, or reserves a new preview. The saved copy is changed under the KYC service's lock, so a state the server
		/// reported meanwhile is never overwritten, and the page's copy follows it.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task DropChipReadoutAsync()
		{
			if (this.kycReference is null)
				return;

			await this.kycService.ClearChipCheckAsync(this.kycReference);
			this.RefreshDerivedEvidenceState();
			this.NotifyChipStateChanged();
		}

		/// <summary>
		/// Lets go of the chip readout when it is outdated (<see cref="IsReadoutForAnotherIdentity"/>), such as one kept from a
		/// sent application that has ended. A readout that belongs to a sent application stays.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task DropOutdatedReadoutAsync()
		{
			if (this.IsReadoutForAnotherIdentity())
				await this.DropChipReadoutAsync();
		}

		/// <summary>
		/// Tells the view that whether the application waits for its final ID may have changed, so Send, the note under it and
		/// the summary's note follow.
		/// </summary>
		private void NotifyAwaitingFinalIdChanged()
		{
			this.OnPropertyChanged(nameof(this.IsAwaitingFinalId));
			this.OnPropertyChanged(nameof(this.ShowPinNote));
			this.NextCommand.NotifyCanExecuteChanged();
		}

		/// <summary>
		/// Tells the view that what the chip read allows has changed: if the summary says the chip was read, or that it is
		/// read again before sending, and the texts that say so.
		/// </summary>
		private void NotifyChipStateChanged()
		{
			this.HasNfcReadout = !string.IsNullOrWhiteSpace(this.kycReference?.NfcReadoutXml);
			this.SummaryDocumentText = this.SummaryDocumentLine();
			this.OnPropertyChanged(nameof(this.NextButtonText));
			this.OnPropertyChanged(nameof(this.NeedsChangesSummaryText));
			this.OnPropertyChanged(nameof(this.NeedsChangesFallbackText));
		}

		/// <summary>
		/// Shows the last page of the form instead of the summary, when the chip read comes before the summary. Continue on
		/// that page opens the chip read.
		/// </summary>
		private void ShowLastPageBeforeChipRead()
		{
			int LastIndex = this.GetLastVisibleIndex();
			if (LastIndex < 0)
				return;

			this.currentPageIndex = LastIndex;
			this.navigation = this.navigation with { State = KycFlowState.Form, CurrentPageIndex = LastIndex };
			this.CurrentPagePosition = LastIndex;
			this.SetCurrentPage(LastIndex);
			this.SetEditingFromSummary(false);
			this.NotifyNavigationChanged();
		}

		private void RefreshDerivedEvidenceState()
		{
			if (this.process is null || this.kycReference is null)
				return;

			this.kycReference.ApplyEvidenceStateToProcess(this.process);
			foreach (KycPage Page in this.process.Pages)
				Page.UpdateVisibilities(this.process.Values);
		}

		[RelayCommand]
		private async Task GoToPageWithMapping(string? mapping)
		{
			if (string.IsNullOrWhiteSpace(mapping)) return;
			if (this.process is null) return;
			if (this.ApplicationSentPublic) return; // Cannot edit after application sent
			if (!this.process.IsMappingEditable(mapping)) return;

			int TargetIndex = this.FindPageIndexByMapping(mapping);
			if (TargetIndex < 0) return;

			// Transition from summary to edit mode
			this.navigation = this.navigation with { State = KycFlowState.Form };
			this.SetEditingFromSummary(true); // Allow quick return to summary
			this.currentPageIndex = TargetIndex;
			this.CurrentPagePosition = TargetIndex;
			this.SetCurrentPage(TargetIndex);
			this.NotifyNavigationChanged();
			await MainThread.InvokeOnMainThreadAsync(this.ScrollUp);

			ObservableKycField? Target = this.FindCurrentPageFieldByMapping(mapping.Trim());
			if (Target is not null)
				this.FieldRevealRequested?.Invoke(this, Target);
		}

		/// <summary>
		/// Finds the visible field on the current page that a summary or review mapping refers to, preferring an exact
		/// mapping match over a grouped one such as a birth date part.
		/// </summary>
		/// <param name="MappingKey">The trimmed mapping key.</param>
		/// <returns>The matching field, or <c>null</c> if the current page has none.</returns>
		private ObservableKycField? FindCurrentPageFieldByMapping(string MappingKey)
		{
			List<ObservableKycField> Fields = this.GetCurrentPageFields().ToList();
			return Fields.FirstOrDefault(Field => Field.Mappings.Any(Map => string.Equals(Map.Key, MappingKey, StringComparison.OrdinalIgnoreCase)))
				?? Fields.FirstOrDefault(Field => FieldMatches(Field, MappingKey));
		}

		private int FindPageIndexByMapping(string Mapping)
		{
			if (this.process is null) return -1;
			this.RefreshDerivedEvidenceState();
			string MappingKey = Mapping.Trim();
			for (int I = 0; I < this.Pages.Count; I++)
			{
				KycPage Page = this.Pages[I];
				if (!Page.IsVisible(this.process.Values)) continue;
				foreach (ObservableKycField Field in Page.AllFields)
				{
					if (FieldMatches(Field, MappingKey)) return I;
				}
				foreach (KycSection Section in Page.AllSections)
				{
					foreach (ObservableKycField Field in Section.AllFields)
					{
						if (FieldMatches(Field, MappingKey)) return I;
					}
				}
			}
			return -1;
		}

		/// <summary>
		/// Gets if a field holds the detail a mapping names, with the one matcher the form, the summary and the fix count all
		/// use (<see cref="KycMappingMatcher"/>).
		/// </summary>
		/// <param name="Field">The field.</param>
		/// <param name="MappingKey">The mapping that names the detail.</param>
		/// <returns>If the field holds the detail.</returns>
		private static bool FieldMatches(ObservableKycField Field, string MappingKey)
		{
			return Field.Mappings.Any(Map => KycMappingMatcher.Matches(MappingKey, Map.Key));
		}

		partial void OnApplicationSentPublicChanged(bool value)
		{
			if (value)
			{
				int anchor = this.currentPageIndex >= 0 ? this.currentPageIndex : this.navigation.AnchorPageIndex;
				this.navigation = this.navigation with { State = KycFlowState.Summary, AnchorPageIndex = anchor, CurrentPageIndex = anchor >= 0 ? anchor : this.navigation.CurrentPageIndex };
				this.SetEditingFromSummary(false);
				this.NotifyNavigationChanged();
			}
			this.OnPropertyChanged(nameof(this.ShowBottomBar));
			this.OnPropertyChanged(nameof(this.CanChangeKeepChoices));
			this.OnPropertyChanged(nameof(this.CanReportChipDetails));
			this.OnPropertyChanged(nameof(this.HasFixesLeft));
			this.OnPropertyChanged(nameof(this.ShowContactCard));
			this.OnPropertyChanged(nameof(this.SummaryTitle));
			this.OnPropertyChanged(nameof(this.ShowSendNote));
			this.OnPropertyChanged(nameof(this.ShowPinNote));
			this.OnPropertyChanged(nameof(this.ShowStepProgress));
			this.OnPropertyChanged(nameof(this.HeaderStepCount));
			this.OnPropertyChanged(nameof(this.HeaderStepDescription));
			this.NextCommand.NotifyCanExecuteChanged();
		}

		private void ScheduleCurrentPageActionRefresh(KycPage Page)
		{
			int Version = ++this.currentPageActionRefreshVersion;
			_ = this.RefreshCurrentPageActionAsync(Page, Version);
		}

		private async Task RefreshCurrentPageActionAsync(KycPage Page, int Version)
		{
			try
			{
				IKycPageAction? Action = this.actionRegistry.Resolve(Page.Metadata?.ActionName);
				if (Action is null || this.kycReference is null || this.process is null)
				{
					await MainThread.InvokeOnMainThreadAsync(() => this.ApplyCurrentPageActionState(null, null, Version));
					return;
				}

				KycPageActionContext Context = new KycPageActionContext(
					this.kycReference,
					this.process,
					Page,
					this.kycService,
					ServiceRef.NavigationService,
					CancellationToken.None);
				KycPageActionState State = await Action.GetStateAsync(Context);

				await MainThread.InvokeOnMainThreadAsync(() => this.ApplyCurrentPageActionState(Action, State, Version));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await MainThread.InvokeOnMainThreadAsync(() => this.ApplyCurrentPageActionState(null, null, Version));
			}
		}

		private void ApplyCurrentPageActionState(IKycPageAction? Action, KycPageActionState? State, int Version)
		{
			if (Version != this.currentPageActionRefreshVersion)
			{
				return;
			}

			this.currentPageAction = Action;

			if (Action is null || State is null || !State.IsVisible)
			{
				this.HasCurrentPageAction = false;
				this.CurrentPageActionIsEnabled = false;
				this.CurrentPageActionIsBusy = false;
				this.CurrentPageActionTitle = string.Empty;
				this.CurrentPageActionDescription = string.Empty;
				this.CurrentPageActionStatusText = string.Empty;
				this.CurrentPageActionPrimaryText = string.Empty;
				this.CurrentPageActionWarningText = string.Empty;
				this.CurrentPageActionErrorText = string.Empty;
				this.HasCurrentPageActionTitle = false;
				this.HasCurrentPageActionDescription = false;
				this.HasCurrentPageActionStatusText = false;
				this.HasCurrentPageActionPrimaryText = false;
				this.HasCurrentPageActionWarningText = false;
				this.HasCurrentPageActionErrorText = false;
				this.ExecuteCurrentPageActionCommand.NotifyCanExecuteChanged();
				return;
			}

			this.HasCurrentPageAction = true;
			this.CurrentPageActionIsEnabled = State.IsEnabled && !State.IsBusy;
			this.CurrentPageActionIsBusy = State.IsBusy;
			this.CurrentPageActionTitle = State.Title ?? string.Empty;
			this.CurrentPageActionDescription = State.Description ?? string.Empty;
			this.CurrentPageActionStatusText = State.StatusText ?? string.Empty;
			this.CurrentPageActionPrimaryText = State.PrimaryButtonText ?? string.Empty;
			this.CurrentPageActionWarningText = State.WarningText ?? string.Empty;
			this.CurrentPageActionErrorText = State.ErrorText ?? string.Empty;
			this.HasCurrentPageActionTitle = !string.IsNullOrWhiteSpace(this.CurrentPageActionTitle);
			this.HasCurrentPageActionDescription = !string.IsNullOrWhiteSpace(this.CurrentPageActionDescription);
			this.HasCurrentPageActionStatusText = !string.IsNullOrWhiteSpace(this.CurrentPageActionStatusText);
			this.HasCurrentPageActionPrimaryText = !string.IsNullOrWhiteSpace(this.CurrentPageActionPrimaryText);
			this.HasCurrentPageActionWarningText = !string.IsNullOrWhiteSpace(this.CurrentPageActionWarningText);
			this.HasCurrentPageActionErrorText = !string.IsNullOrWhiteSpace(this.CurrentPageActionErrorText);
			this.ExecuteCurrentPageActionCommand.NotifyCanExecuteChanged();
		}

		private bool CanExecuteCurrentPageAction()
		{
			return this.currentPageAction is not null &&
				this.CurrentPageActionIsEnabled &&
				!this.CurrentPageActionIsBusy;
		}

		[RelayCommand(CanExecute = nameof(CanExecuteCurrentPageAction))]
		private async Task ExecuteCurrentPageActionAsync()
		{
			IKycPageAction? Action = this.currentPageAction;
			KycPage? Page = this.CurrentPage;

			if (Action is null || this.kycReference is null || this.process is null || Page is null)
			{
				return;
			}

			this.CurrentPageActionIsBusy = true;
			this.CurrentPageActionIsEnabled = false;
			this.ExecuteCurrentPageActionCommand.NotifyCanExecuteChanged();

			try
			{
				KycPageActionContext Context = new KycPageActionContext(
					this.kycReference,
					this.process,
					Page,
					this.kycService,
					ServiceRef.NavigationService,
					CancellationToken.None);
				await Action.ExecuteAsync(Context);
			}
			finally
			{
				this.CurrentPageActionIsBusy = false;
				this.CurrentPageActionIsEnabled = true;
				this.ExecuteCurrentPageActionCommand.NotifyCanExecuteChanged();
			}
		}

		private void PrefillFieldsFromProfile()
		{
			if (this.process is null) return;
			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			if (Identity?.Properties is null) return;
			Dictionary<string, string> ByName = Identity.Properties
				.Where(p => p is not null && !string.IsNullOrWhiteSpace(p.Name))
				.GroupBy(p => p.Name!, StringComparer.OrdinalIgnoreCase)
				.Select(g => g.OrderByDescending(p => p?.Value?.Length ?? 0).First())
				.ToDictionary(p => p.Name!, p => p.Value ?? string.Empty, StringComparer.OrdinalIgnoreCase);
			IEnumerable<ObservableKycField> AllFields = this.process.Pages.SelectMany(p => p.AllFields)
				.Concat(this.process.Pages.SelectMany(p => p.AllSections).SelectMany(s => s.AllFields));
			foreach (ObservableKycField Field in AllFields)
			{
				if (!Field.IsEditable) continue;
				if (Field.FieldType == FieldType.Image || Field.FieldType == FieldType.File) continue;
				if (!string.IsNullOrWhiteSpace(Field.StringValue)) continue;
				if (Field.Mappings.Count == 0) continue;
				foreach (KycMapping Map in Field.Mappings)
				{
					if (string.IsNullOrWhiteSpace(Map.Key)) continue;
					// Details the ID leaves out unless the user opts in start empty, so they are never entered on the user's behalf.
					if (KycKeepChoices.IsLeftOutByDefault(this.process, Map.Key)) continue;
					if (ByName.TryGetValue(Map.Key, out string? Value) && !string.IsNullOrWhiteSpace(Value))
					{
						Field.StringValue = Value;
						this.process.Values[Field.Id] = Field.StringValue;
						break;
					}
				}
			}
		}

		partial void OnCurrentPagePositionChanged(int value)
		{
			// Removed recursive SetCurrentPage call to avoid double work.
			if (value >= 0 && value < this.Pages.Count)
			{
				this.currentPageIndex = value;
			}
		}

		private void Field_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
		{
			if (this.disposedValue) return;
			if (e.PropertyName == nameof(ObservableKycField.RawValue))
			{
				this.SchedulePageRefresh();
				this.ScheduleFieldSnapshot();
			}
			if (e.PropertyName == nameof(ObservableKycField.IsValid))
			{
				MainThread.BeginInvokeOnMainThread(this.NextCommand.NotifyCanExecuteChanged);
			}
		}

		private void ScheduleFieldSnapshot()
		{
			if (this.disposedValue)
				return;
			if (this.kycReference is null || this.process is null)
				return;
			this.fieldSnapshotTask.Run();
		}

		private void SchedulePageRefresh()
		{
			if (this.disposedValue) return;
			this.pageRefreshTask.Run();
		}

		private void Section_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
		{
			if (this.disposedValue) return;
			if (e.PropertyName == nameof(KycSection.IsVisible))
				this.SchedulePageRefresh();
		}

		private void Page_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
		{
			if (this.disposedValue) return;
			if (e.PropertyName == nameof(KycPage.IsVisible))
				this.SchedulePageRefresh();
		}

		private void SetCurrentPage(int index)
		{
			if (this.disposedValue) return;
			if (this.process is null) return;
			this.RefreshDerivedEvidenceState();
			if (index < 0 || index >= this.Pages.Count) return;
			// If target page is not visible (visibility changed), pick first visible page instead (unless in summary where we keep current page context).
			if (!this.IsInSummary && !this.Pages[index].IsVisible(this.process.Values))
			{
				int firstVisible = this.GetFirstVisibleIndex();
				if (firstVisible < 0) return; // No visible pages -> nothing to show.
				index = firstVisible;
			}

			// Clamp stale index if needed (visibility could have changed since last schedule)
			if (!this.IsInSummary && (this.currentPageIndex >= this.Pages.Count || (this.currentPageIndex >= 0 && !this.Pages[this.currentPageIndex].IsVisible(this.process.Values))))
			{
				int firstVisible = this.GetFirstVisibleIndex();
				if (firstVisible >= 0) index = firstVisible;
			}

			KycPage Page = this.Pages[index];
			bool pageChanged = !object.ReferenceEquals(this.CurrentPage, Page) || this.currentPageIndex != index;

			this.currentPageIndex = index;
			if (this.CurrentPagePosition != index)
			{
				this.CurrentPagePosition = index;
			}
			this.CurrentPage = Page;
			this.CurrentPageTitle = Page.Title?.Text ?? Page.Id;
			this.CurrentPageDescription = Page.Description?.Text;
			this.HasCurrentPageDescription = !string.IsNullOrWhiteSpace(this.CurrentPageDescription);
			this.CurrentPageSections = Page.VisibleSections;
			this.HasSections = this.CurrentPageSections is not null && this.CurrentPageSections.Count > 0;
			if (!this.IsInSummary && this.kycReference is not null && this.process is not null && pageChanged)
				_ = this.kycService.ScheduleSnapshotAsync(this.kycReference, this.process, this.navigation, this.Progress, Page.Id);
			this.ScheduleCurrentPageActionRefresh(Page);
			this.UpdateVerifiedDetails(Page);
			this.NotifyProgressUiChanged();
			this.NextCommand.NotifyCanExecuteChanged();
		}

		/// <summary>
		/// Collects the details on a page that were read from the document, from its scanned machine-readable lines or from
		/// its chip, and are locked. The page shows them together in one card instead of as inputs, and says where they come
		/// from (<see cref="KycDocumentRules.SourceOf"/>).
		/// </summary>
		/// <param name="Page">The page shown.</param>
		private void UpdateVerifiedDetails(KycPage Page)
		{
			List<KycVerifiedDetailItem> Items = new List<KycVerifiedDetailItem>();
			IEnumerable<ObservableKycField> Fields = Page.VisibleFields.Concat(Page.VisibleSections.SelectMany(Section => Section.VisibleFields));

			foreach (ObservableKycField Field in Fields)
			{
				if (!Field.IsReadOnly || !KycFieldTemplateSelector.IsInput(Field.FieldType))
					continue;

				string Value = DisplayValueOf(Field);
				if (string.IsNullOrWhiteSpace(Value))
					continue;

				string Label = Field.Label?.Text ?? Field.Id;
				Items.Add(new KycVerifiedDetailItem(Field, Label, Value, Items.Count > 0));
			}

			// The card says the details were read from the chip, and are verified, only when every one of them came from the chip.
			this.AreDetailsFromChip = KycDocumentRules.SourceOf(
				Items.Select(Item => Item.Field.Id),
				!string.IsNullOrWhiteSpace(this.kycReference?.NfcReadoutXml),
				this.kycReference?.NfcVerifiedFieldIds) == KycDetailsSource.Chip;
			this.VerifiedDetails = new ObservableCollection<KycVerifiedDetailItem>(Items);
		}

		/// <summary>
		/// Gets the value of a field as the user reads it: the name of a chosen option, a date in the app's culture, or the text.
		/// </summary>
		/// <param name="Field">The field.</param>
		/// <returns>The value, or an empty string when the field has none.</returns>
		private static string DisplayValueOf(ObservableKycField Field)
		{
			if (Field.RawValue is KycOption Option)
				return string.IsNullOrWhiteSpace(Option.Label.Text) ? Option.Value : Option.Label.Text;

			if (Field is ObservableDateField DateField && DateField.DateValue.HasValue)
				return DateField.DateValue.Value.ToString("D", LocalizationManager.Current.CurrentCulture);

			return Field.StringValue ?? string.Empty;
		}

		private bool CanExecuteNext()
		{
			// An application that needs changes is sent again once every detail the reviewer named has been changed. An approved
			// one waits for its final ID.
			if (this.IsInIdContents)
				return !this.ApplicationSentPublic;
			if (this.IsInSummary)
				return !this.ApplicationSentPublic && !this.HasFixesLeft && !this.IsAwaitingFinalId;
			if (this.CurrentPage is null) return false;
			IEnumerable<ObservableKycField> Fields = this.CurrentPage.VisibleFields;
			if (this.CurrentPageSections is not null)
				Fields = Fields.Concat(this.CurrentPageSections.SelectMany(s => s.VisibleFields));
			return Fields.All(f => f.IsValid);
		}

		private async Task ExecuteNextAsync()
		{
			if (!await this.navigationGuard.RunIfNotBusy(async () =>
			{
				this.IsNavigating = true;
				ServiceRef.PlatformSpecific.HideKeyboard();
				if (this.IsInSummary)
				{
					await this.ExecuteApplyAsync();
					return;
				}
				if (this.IsInIdContents)
				{
					await this.LeaveIdContentsAsync();
					return;
				}
				if (this.editingFromSummary)
				{
					bool OkEditing = await this.ValidateCurrentPageAsync();
					if (!OkEditing)
					{
						this.NotifyValidationFailed();
						return;
					}
					int FirstInvalidFromSummary = await this.GetFirstInvalidVisiblePageIndexAsync();
					if (FirstInvalidFromSummary >= 0)
					{
						this.currentPageIndex = FirstInvalidFromSummary;
						this.CurrentPagePosition = FirstInvalidFromSummary;
						this.SetCurrentPage(FirstInvalidFromSummary);
						this.NotifyValidationFailed();
						return;
					}
					await this.GoToSummaryAsync();
					this.SetEditingFromSummary(false);
					return;
				}
				bool Ok = await this.ValidateCurrentPageAsync();
				if (!Ok)
				{
					this.NotifyValidationFailed();
					return;
				}
				if (this.kycReference is not null && this.process is not null)
					await this.kycService.FlushSnapshotAsync(this.kycReference, this.process, this.navigation, this.Progress, this.CurrentPage?.Id);
				if (this.process is null) return;
				this.RefreshDerivedEvidenceState();
				List<int> VisibleIndices = new List<int>();
				for (int I = 0; I < this.Pages.Count; I++)
				{
					if (this.Pages[I].IsVisible(this.process.Values)) VisibleIndices.Add(I);
				}
				KycProcessState ProcessState = this.BuildProcessState();
				KycNavigationSnapshot NextSnap = KycTransitions.Advance(ProcessState, VisibleIndices);
				if (NextSnap.State == KycFlowState.Summary || NextSnap.State == KycFlowState.PendingSummary)
				{
					// After the last page the user chooses what the ID shows, when the form lets them leave details off. The chip
					// of a scanned document is read on the way from there to the summary.
					if (NextSnap.State == KycFlowState.Summary && await this.TryEnterIdContentsAsync(this.currentPageIndex))
						return;

					// Without that step, the chip of a scanned document is read right after the last page, so the summary comes
					// after it.
					if (NextSnap.State == KycFlowState.Summary && await this.TryOpenChipReadAsync())
						return;

					await this.BuildMappedValuesAsync();
					this.ScrollUp();
					this.SetEditingFromSummary(false);
					this.navigation = NextSnap with { AnchorPageIndex = NextSnap.AnchorPageIndex >= 0 ? NextSnap.AnchorPageIndex : this.navigation.AnchorPageIndex >= 0 ? this.navigation.AnchorPageIndex : this.currentPageIndex };
					this.NotifyNavigationChanged();
					this.OnPropertyChanged(nameof(this.Progress));
					if (this.kycReference is not null && this.process is not null)
						await this.kycService.FlushSnapshotAsync(this.kycReference, this.process, this.navigation, this.Progress, this.CurrentPage?.Id);
				}
				else
				{
					this.navigation = NextSnap;
					this.currentPageIndex = NextSnap.CurrentPageIndex;
					this.CurrentPagePosition = this.currentPageIndex;
					this.SetCurrentPage(this.currentPageIndex);
					this.ScrollUp();
					this.NotifyNavigationChanged();
				}
			}))
			{
				return; // Skipped due to ongoing navigation
			}
			this.IsNavigating = false;
		}

		public event EventHandler? ScrollToTop;
		private void ScrollUp() => this.ScrollToTop?.Invoke(this, EventArgs.Empty);

		public override Task OnDisposeAsync()
		{
			this.Dispose(true);
			return base.OnDisposeAsync();
		}

		private void UnsubscribeProcessHandlers()
		{
			if (this.process is null) return;
			foreach (KycPage Page in this.process.Pages)
			{
				Page.PropertyChanged -= this.Page_PropertyChanged;
				foreach (ObservableKycField Field in Page.AllFields)
					Field.PropertyChanged -= this.Field_PropertyChanged;
				foreach (KycSection Section in Page.AllSections)
				{
					Section.PropertyChanged -= this.Section_PropertyChanged;
					foreach (ObservableKycField Field in Section.AllFields)
						Field.PropertyChanged -= this.Field_PropertyChanged;
				}
			}
		}

		protected virtual void Dispose(bool disposing)
		{
			if (this.disposedValue)
			{
				return;
			}
			if (disposing)
			{
				try { this.UnsubscribeProcessHandlers(); } catch { }
				try { this.pageRefreshTask.Dispose(); } catch { }
				this.lifetime.Cancel();
				this.lifetime.Dispose();
				ServiceRef.XmppService.IdentityApplicationChanged -= this.XmppService_IdentityApplicationChanged;
			}
			this.disposedValue = true;
		}

		public void Dispose()
		{
			this.Dispose(true);
			GC.SuppressFinalize(this);
		}

		[RelayCommand]
		private async Task GoToSummaryAsync()
		{
			if (this.process is null) return;
			this.RefreshDerivedEvidenceState();
			bool Ok = await this.ValidateCurrentPageAsync();
			if (!Ok)
			{
				this.NotifyValidationFailed();
				return;
			}
			if (this.kycReference is not null && this.process is not null)
				await this.kycService.FlushSnapshotAsync(this.kycReference, this.process, this.navigation, this.Progress, this.CurrentPage?.Id);

			await this.ShowSummaryAsync();
		}

		/// <summary>
		/// Goes on from the step where the user chooses what the ID shows to the summary, or to the chip read first when it is
		/// due. The step shows no form page, so none is checked here; the summary lists what is still to change.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task LeaveIdContentsAsync()
		{
			if (this.process is null)
				return;

			this.RefreshDerivedEvidenceState();
			if (this.kycReference is not null)
				await this.kycService.FlushSnapshotAsync(this.kycReference, this.process, this.navigation, this.Progress, this.CurrentPage?.Id);

			await this.ShowSummaryAsync();
		}

		/// <summary>
		/// Shows the summary, or opens the chip read first when it is due, after the form or the step that came before it.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task ShowSummaryAsync()
		{
			// A detail typed in after the chip read, or a chip still to be read, sends the user to the chip read first.
			if (await this.TryOpenChipReadAsync())
				return;

			await this.BuildMappedValuesAsync();
			this.ScrollUp();
			KycProcessState ProcessState = this.BuildProcessState();
			this.navigation = KycTransitions.EnterSummary(ProcessState);
			int Anchor = this.navigation.AnchorPageIndex >= 0 ? this.navigation.AnchorPageIndex : this.currentPageIndex;
			if (Anchor >= 0)
			{
				this.currentPageIndex = Anchor;
				this.CurrentPagePosition = Anchor;
			}
			this.SetEditingFromSummary(false);
			this.NotifyNavigationChanged();
			if (this.kycReference is not null && this.process is not null)
				await this.kycService.FlushSnapshotAsync(this.kycReference, this.process, this.navigation, this.Progress, this.CurrentPage?.Id);
			this.OnPropertyChanged(nameof(this.Progress));
		}

		/// <summary>
		/// Opens the step where the user chooses what the finished ID shows, when the application has it and the form offers a
		/// choice for a detail the user gave. Nothing changes otherwise, so the caller goes on as before.
		/// </summary>
		/// <param name="FromPageIndex">The form page the step comes after, which Back returns to, or -1 to keep the page the
		/// summary returns to.</param>
		/// <returns>If the step opened.</returns>
		private async Task<bool> TryEnterIdContentsAsync(int FromPageIndex)
		{
			if (this.process is null || this.ApplicationSentPublic || !this.HasKeepStep)
				return false;

			// The summary's details are built already when the step opens from it.
			if (!this.IsInSummary)
				await this.BuildMappedValuesAsync();

			if (!this.HasKeepChoices)
				return false;

			this.navigation = FromPageIndex >= 0
				? this.navigation with { State = KycFlowState.IdContents, AnchorPageIndex = FromPageIndex, CurrentPageIndex = FromPageIndex }
				: KycTransitions.EnterIdContents(this.navigation, this.currentPageIndex);
			this.SetEditingFromSummary(false);
			this.IsAlwaysKeptExpanded = false;
			this.ScrollUp();
			this.NotifyNavigationChanged();
			this.NextCommand.NotifyCanExecuteChanged();
			if (this.kycReference is not null)
				await this.kycService.FlushSnapshotAsync(this.kycReference, this.process, this.navigation, this.Progress, this.CurrentPage?.Id);

			return true;
		}

		/// <summary>
		/// Goes back from the summary to the step where the user chooses what the finished ID shows, keeping the choices.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ChangeKeepChoicesAsync()
		{
			if (!this.CanChangeKeepChoices)
				return;

			await this.navigationGuard.RunIfNotBusy(async () =>
			{
				await this.TryEnterIdContentsAsync(-1);
			});
		}

		/// <summary>
		/// Folds or unfolds the details every finished identity holds.
		/// </summary>
		[RelayCommand]
		private void ToggleAlwaysKept()
		{
			this.IsAlwaysKeptExpanded = !this.IsAlwaysKeptExpanded;
		}

		private async Task ExecutePrevious()
		{
			if (this.process is null)
			{
				await base.GoBack();
				return;
			}
			this.RefreshDerivedEvidenceState();
			List<int> VisibleIndices = new List<int>();
			for (int I = 0; I < this.Pages.Count; I++)
			{
				if (this.Pages[I].IsVisible(this.process.Values)) VisibleIndices.Add(I);
			}
			if (this.IsInSummary)
			{
				bool Entered = false;
				if (!await this.navigationGuard.RunIfNotBusy(async () => Entered = await this.TryEnterIdContentsAsync(-1)) || Entered)
					return;
			}

			KycProcessState ProcessState = this.BuildProcessState();
			KycNavigationSnapshot PrevSnap = KycTransitions.Back(ProcessState, VisibleIndices);
			if (this.IsInSummary || this.IsInIdContents)
			{
				this.navigation = PrevSnap;
				this.currentPageIndex = PrevSnap.CurrentPageIndex;
				this.CurrentPagePosition = this.currentPageIndex;
				this.SetCurrentPage(this.currentPageIndex);
				this.ScrollUp();
				this.OnPropertyChanged(nameof(this.Progress));
				this.NotifyNavigationChanged();
				return;
			}
			if (PrevSnap.CurrentPageIndex == this.currentPageIndex)
			{
				// Already at the first visible page, so the form closes.
				await this.ExitAsync();
				return;
			}
			this.navigation = PrevSnap;
			this.currentPageIndex = PrevSnap.CurrentPageIndex;
			this.CurrentPagePosition = this.currentPageIndex;
			this.SetCurrentPage(this.currentPageIndex);
			this.ScrollUp();
			this.NotifyNavigationChanged();
			await this.ValidateCurrentPageAsync();
		}

		private void NotifyNavigationChanged()
		{
			this.OnPropertyChanged(nameof(this.IsInSummary));
			this.OnPropertyChanged(nameof(this.IsInIdContents));
			this.OnPropertyChanged(nameof(this.ShowIdContents));
			this.OnPropertyChanged(nameof(this.ShowForm));
			this.OnPropertyChanged(nameof(this.ShowStepProgress));
			this.OnPropertyChanged(nameof(this.ShowSummary));
			this.NotifyProgressUiChanged();
		}

		private void NotifyProgressUiChanged()
		{
			this.OnPropertyChanged(nameof(this.Progress));
			this.OnPropertyChanged(nameof(this.DisplayedStepIndex));
			this.OnPropertyChanged(nameof(this.DisplayedStepTotal));
			this.OnPropertyChanged(nameof(this.HeaderStepCount));
			this.OnPropertyChanged(nameof(this.HeaderStepDescription));
			this.OnPropertyChanged(nameof(this.NextButtonText));
			this.OnPropertyChanged(nameof(this.HasFixesLeft));
			this.OnPropertyChanged(nameof(this.ShowPinNote));
			this.OnPropertyChanged(nameof(this.IsFirstStep));
			this.OnPropertyChanged(nameof(this.HeaderBackDescription));
		}

		/// <summary>
		/// Tells the view which field to bring into view after a failed attempt to continue.
		/// </summary>
		private void NotifyValidationFailed()
		{
			ObservableKycField? FirstInvalid = this.GetCurrentPageFields().FirstOrDefault(Field => !Field.IsValid);
			if (FirstInvalid is not null)
				this.ValidationFailed?.Invoke(this, FirstInvalid);
		}

		private IEnumerable<ObservableKycField> GetCurrentPageFields()
		{
			if (this.CurrentPage is null)
				return Array.Empty<ObservableKycField>();

			IEnumerable<ObservableKycField> Fields = this.CurrentPage.VisibleFields;
			if (this.CurrentPageSections is not null)
				Fields = Fields.Concat(this.CurrentPageSections.SelectMany(Section => Section.VisibleFields));

			return Fields;
		}

		/// <summary>
		/// Confirms a sent application with haptic feedback and a screen reader announcement.
		/// </summary>
		private static void NotifyApplicationSubmitted()
		{
			MainThread.BeginInvokeOnMainThread(() =>
			{
				try
				{
					HapticFeedback.Default.Perform(HapticFeedbackType.LongPress);
				}
				catch (Exception)
				{
					// Devices without haptics still see the sent state in the summary.
				}

				try
				{
					SemanticScreenReader.Default.Announce(ServiceRef.Localizer[nameof(AppResources.KycApplicationSentAnnouncement)]);
				}
				catch (Exception)
				{
					// Announcements are best effort.
				}
			});
		}

		/// <summary>
		/// Goes back one step: from a form page to the one before it, from the summary to the form, and from the first page out
		/// of the form. An application that was sent can't be changed, so back leaves the page, usually for its status.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		public override async Task GoBack()
		{
			// While opening, or after opening failed, the page holds no form to step back through or to save, so it just closes.
			if (this.applicationSent || this.IsLoading || this.HasOpenFailed)
			{
				await base.GoBack();
				return;
			}
			if (this.editingFromSummary)
			{
				int FirstInvalid = await this.GetFirstInvalidVisiblePageIndexAsync();
				if (FirstInvalid >= 0)
				{
					this.currentPageIndex = FirstInvalid;
					this.CurrentPagePosition = FirstInvalid;
					this.SetCurrentPage(FirstInvalid);
				}
				else
				{
					await this.GoToSummaryAsync();
					this.SetEditingFromSummary(false);
				}
				return;
			}
			await this.ExecutePrevious();
		}

		/// <summary>
		/// Saves where the user is and closes the form. Nothing is lost, so the user isn't asked first.
		/// </summary>
		private async Task ExitAsync()
		{
			if (this.kycReference is not null && this.process is not null)
				await this.kycService.FlushSnapshotAsync(this.kycReference, this.process, this.navigation, this.Progress, this.CurrentPage?.Id);

			await base.GoBack();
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

		private async Task<bool> ValidateCurrentPageAsync()
		{
			if (this.CurrentPage is null) return false;
			this.RefreshDerivedEvidenceState();
			bool Ok = await this.kycService.ValidatePageAsync(this.CurrentPage);
			if (Ok && this.process is not null)
			{
				IEnumerable<ObservableKycField> Fields = this.CurrentPage.VisibleFields;
				if (this.CurrentPageSections is not null)
					Fields = Fields.Concat(this.CurrentPageSections.SelectMany(s => s.VisibleFields));
				foreach (ObservableKycField Field in Fields)
					this.process.Values[Field.Id] = Field.StringValue;
			}
			MainThread.BeginInvokeOnMainThread(this.NextCommand.NotifyCanExecuteChanged);
			return Ok;
		}

		private async Task<int> GetFirstInvalidVisiblePageIndexAsync()
		{
			if (this.process is null) return -1;
			this.RefreshDerivedEvidenceState();
			return await this.kycService.GetFirstInvalidVisiblePageIndexAsync(this.process);
		}

		/// <summary>
		/// Checks that every file the application sends fits the server's upload limit, and asks the user to take the photo
		/// again when one does not, instead of failing during the upload.
		/// </summary>
		/// <returns>If sending must stop.</returns>
		private async Task<bool> StopForOversizedFileAsync()
		{
			long MaxSize = ServiceRef.TagProfile.HttpFileUploadMaxSize;
			LegalIdentityAttachment? TooLarge = this.attachments?.FirstOrDefault(Attachment =>
				KycPhotoRules.IsOverUploadLimit(Attachment.Data?.LongLength ?? 0, MaxSize));
			if (TooLarge is null)
				return false;

			ServiceRef.LogService.LogWarning("KycAttachmentOverUploadLimit",
				new KeyValuePair<string, object?>("FileName", TooLarge.FileName),
				new KeyValuePair<string, object?>("Bytes", TooLarge.Data?.LongLength ?? 0),
				new KeyValuePair<string, object?>("MaxBytes", MaxSize));
			await ServiceRef.AlertService.ShowErrorAsync(
				ServiceRef.Localizer[nameof(AppResources.AlertKycApplicationNotSentTitle)],
				ServiceRef.Localizer[nameof(AppResources.KycApplicationPhotoTooLargeMessage)]);
			return true;
		}

		/// <summary>
		/// Gets what sending does with the chip readout (<see cref="KycChipReadoutRules.OnSend"/>): it is attached only when
		/// the application completes the reservation the readout was read for, and never to an identity sending makes.
		/// </summary>
		/// <param name="ReservedPreviewIdentityId">The reservation the application completes, as read once for this send, or an
		/// empty string when none is held.</param>
		/// <returns>What sending does with the readout.</returns>
		private KycReadoutOnSend ReadoutOnSend(string ReservedPreviewIdentityId)
		{
			KycReference? Reference = this.kycReference;
			if (Reference is null || this.process is null)
				return KycReadoutOnSend.SendWithout;

			bool CompletesReservation = this.process.ApplicationPolicy.Mode == KycApplicationMode.Preview &&
				!string.IsNullOrWhiteSpace(ReservedPreviewIdentityId);

			return KycChipReadoutRules.OnSend(
				!string.IsNullOrWhiteSpace(Reference.NfcReadoutXml),
				Reference.NfcReadoutSeedId,
				ReservedPreviewIdentityId,
				CompletesReservation);
		}

		/// <summary>
		/// Adds the chip readout to the attachments that are sent, when it may go with the application.
		/// </summary>
		/// <param name="MayAttach">If the readout may be sent with the application (<see cref="ReadoutOnSend"/>).</param>
		/// <returns>If the readout was added.</returns>
		private bool AddNfcReadoutAttachment(bool MayAttach)
		{
			if (!MayAttach ||
				this.kycReference is null ||
				this.process is null ||
				this.attachments is null ||
				string.IsNullOrWhiteSpace(this.kycReference.NfcReadoutXml))
			{
				return false;
			}

			KycNfcEvidencePolicy NfcPolicy = this.process.EvidencePolicy.TravelDocument.Nfc;
			string AttachmentName = this.NfcAttachmentName();
			string ContentType = string.IsNullOrWhiteSpace(NfcPolicy.ContentType)
				? KycNfcEvidencePolicy.DefaultContentType
				: NfcPolicy.ContentType;
			byte[] Data = Encoding.UTF8.GetBytes(this.kycReference.NfcReadoutXml);
			LegalIdentityAttachment? Existing = this.attachments.FirstOrDefault(Attachment =>
				string.Equals(Attachment.FileName, AttachmentName, StringComparison.OrdinalIgnoreCase));
			if (Existing is not null)
			{
				Existing.ContentType = ContentType;
				Existing.Data = Data;
				Existing.ContentLength = Data.Length;
				return true;
			}

			this.attachments.Add(new LegalIdentityAttachment(AttachmentName, ContentType, Data));
			return true;
		}

		/// <summary>
		/// Gets the file name the chip readout is sent under, as the provider's form names it.
		/// </summary>
		/// <returns>The file name.</returns>
		private string NfcAttachmentName()
		{
			string? Name = this.process?.EvidencePolicy.TravelDocument.Nfc.AttachmentName;
			return string.IsNullOrWhiteSpace(Name) ? KycNfcEvidencePolicy.DefaultAttachmentName : Name;
		}

		/// <summary>
		/// Gets if an identity on the server holds the chip readout's file.
		/// </summary>
		/// <param name="Identity">The identity, as the server holds it.</param>
		/// <returns>If it holds the file.</returns>
		private bool HoldsNfcReadout(LegalIdentity Identity)
		{
			string Name = this.NfcAttachmentName();
			return Identity.Attachments?.Any(Held =>
				string.Equals(Held.FileName, Name, StringComparison.OrdinalIgnoreCase)) == true;
		}

		/// <summary>
		/// Offers a way out when details read from the document, from its scanned machine-readable lines or from its chip,
		/// are wrong. Those details can't be changed, so the user can scan the document again, or type the details in without
		/// the document when the provider does not require the chip. Either way the scan, the chip read and its reserved
		/// preview are let go, so nothing typed in carries the document's mark.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ReportChipDetailsAsync()
		{
			if (this.kycReference is null || this.process is null || !this.CanReportChipDetails)
				return;

			try
			{
				bool CanTypeIn = KycDocumentRules.MayGoOnWithoutChip(this.IsChipRequired);
				KycChipDetailsChoice Choice = await KycChipDetailsSheet.AskAsync(CanTypeIn, this.AreDetailsFromChip);

				if (Choice == KycChipDetailsChoice.None)
					return;

				// The reserved preview holds the chip's details on the server, and is never sent now, so it is obsoleted there
				// too, or remembered as abandoned when the server can't be reached.
				string ReservedPreviewIdentityId = this.kycReference.ReservedPreviewIdentityId?.Trim() ?? string.Empty;
				bool IsUnsentReservation = this.kycReference.IsUnsubmittedReservedPreviewIdentity(ReservedPreviewIdentityId);

				await this.AbandonTravelDocumentAttemptAsync();

				if (IsUnsentReservation)
					await KycApplicationWithdrawal.ObsoleteOrAbandonAsync(ReservedPreviewIdentityId);

				// The page's fields were drawn as read from the document, so they are drawn again as fields to type in.
				this.CurrentPage = null;
				this.SetCurrentPage(this.currentPageIndex);

				if (Choice == KycChipDetailsChoice.ScanAgain)
					await ServiceRef.NavigationService.GoToAsync(nameof(KycTravelDocumentPage), new KycProcessNavigationArgs(this.kycReference), BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertKycDocumentDetailsNotClearedTitle)]);
			}
		}

		/// <summary>
		/// Checks, right before sending, that the chip read can be sent: the server still holds the reserved preview identity
		/// as one that waits, it still holds what the form holds, and the chip was read for it. When it can't, the chip read
		/// is let go and the user is sent to read the chip again.
		/// </summary>
		/// <remarks>
		/// <para>
		/// The chip is read after the last page of the form, before the summary (<see cref="TryOpenChipReadAsync"/>), so
		/// in the normal flow this check passes. It guards against what only the server knows, such as a reservation it no
		/// longer holds, and against a draft that reached the summary without the chip read
		/// (<see cref="KycDocumentRules.MustReadChipBeforeSending"/>). A reservation fixes the claims of the preview, and the
		/// final identity can only hold claims of the preview. The chip read is tied to the reservation, so a stale reservation
		/// takes the chip read with it.
		/// </para>
		/// <para>
		/// The chip is read with keys made from the reservation, so a chip read made for another identity, one made before the
		/// app kept which one, and one kept from a sent application that has ended, never go with this application
		/// (<see cref="KycChipReadoutRules.IsReadoutOutdated"/>). After the provider asked for changes, this is where the chip
		/// is read again.
		/// </para>
		/// <para>
		/// The app may have stopped between sending the reservation and recording it. The server only completes a preview that
		/// waits, so a reservation the provider has acted on is recorded as sent and shown on the status page, and is never
		/// sent again. One that waits and already holds files was being sent, so this send only uploads the files it lacks and
		/// marks it ready for approval (<see cref="KycChipReadoutRules.Recover"/>, <see cref="reservationToFinish"/>).
		/// </para>
		/// </remarks>
		/// <returns><c>true</c> if the application must not be sent now; otherwise, <c>false</c>.</returns>
		private async Task<bool> TryRedirectToChipReadAsync()
		{
			this.reservationToFinish = null;
			if (this.kycReference is null || this.process is null)
				return false;

			if (this.process.ApplicationPolicy.Mode != KycApplicationMode.Preview ||
				!this.process.EvidencePolicy.TravelDocument.Nfc.Enabled)
			{
				// The form reads no chip now, so a chip read left from before can't go with this application.
				await this.DropOutdatedReadoutAsync();
				return false;
			}

			string ReservedPreviewIdentityId = this.kycReference.ReservedPreviewIdentityId?.Trim() ?? string.Empty;
			if (!string.IsNullOrWhiteSpace(ReservedPreviewIdentityId))
			{
				(KycServerState ServerState, LegalIdentity? ReservedIdentity) = await ReadReservationAsync(ReservedPreviewIdentityId);
				bool HasAttachments = ReservedIdentity?.Attachments?.Length > 0;

				switch (KycChipReadoutRules.Recover(ServerState, HasAttachments))
				{
					case KycReservationRecovery.TryLater:
						// The reservation may still be valid, so the chip read is kept for a later attempt.
						await ServiceRef.AlertService.ShowErrorAsync(
							ServiceRef.Localizer[nameof(AppResources.AlertKycApplicationNotSentTitle)],
							ServiceRef.NetworkService.IsOnline
								? ServiceRef.Localizer[nameof(AppResources.KycCantCheckApplications)]
								: ServiceRef.Localizer[nameof(AppResources.AlertKycNotSentOfflineBody)]);
						return true;

					case KycReservationRecovery.RecordAsSent when ReservedIdentity is not null:
						await this.RecordSentReservationAsync(ReservedIdentity);
						return true;

					case KycReservationRecovery.Send or KycReservationRecovery.FinishSending when ReservedIdentity is not null:
						IReadOnlyList<Property> ReservationProperties = await this.kycService
							.PreparePreviewReservationPropertiesAsync(this.kycReference, CancellationToken.None);
						if (!KycTravelDocumentViewModel.ReservedIdentityMatches(ReservedIdentity, ReservationProperties))
							await this.DiscardChipReadAsync();
						else if (HasAttachments)
							this.reservationToFinish = ReservedIdentity;
						break;

					default:
						// The server no longer has the reservation, so it can never be sent.
						await this.DiscardChipReadAsync();
						break;
				}
			}

			await this.DropOutdatedReadoutAsync();

			// A user who chose to go on without the chip, which the provider allows, sends without it. When the provider requires
			// the chip, the travel document page opens even with nothing scanned, and scans the document first.
			if (!KycDocumentRules.MustReadChipBeforeSending(
				this.IsChipOffered,
				this.IsChipRequired,
				this.kycReference.HasFullTravelDocumentMrz,
				!string.IsNullOrWhiteSpace(this.kycReference.NfcReadoutXml),
				this.kycReference.TravelDocumentChipSkipped))
			{
				return false;
			}

			await this.OpenChipReadBeforeSendingAsync();
			return true;
		}

		/// <summary>
		/// Opens the chip read before sending, on the travel document page. Back from the chip read returns to this form, not
		/// to the scan page under it (see <see cref="TryOpenChipReadAsync"/>).
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task OpenChipReadBeforeSendingAsync()
		{
			if (this.kycReference is null)
				return;

			await ServiceRef.NavigationService.GoToAsync(nameof(KycTravelDocumentPage), new KycProcessNavigationArgs(this.kycReference)
			{
				ReadChip = true
			}, BackMethod.Pop);
		}

		/// <summary>
		/// Asks the server for a reserved preview identity and what it holds for it.
		/// </summary>
		/// <param name="IdentityId">The identifier of the reserved preview.</param>
		/// <returns>What the server holds, and the identity when the server has it.</returns>
		private static async Task<(KycServerState State, LegalIdentity? Identity)> ReadReservationAsync(string IdentityId)
		{
			if (!ServiceRef.NetworkService.IsOnline)
				return (KycServerState.Unreachable, null);

			try
			{
				LegalIdentity Identity = await ServiceRef.XmppService.GetLegalIdentity(IdentityId)
					.WaitAsync(Constants.Timeouts.GenericRequest);
				return (KycServerStates.Of(Identity.State), Identity);
			}
			catch (Waher.Networking.XMPP.StanzaErrors.StanzaExceptionException Ex)
			{
				// Only an answer that the reservation is gone, or not the user's, means it can never be sent.
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.ReadReservation"));
				return (KycChipReadoutRules.StateOfError(Ex.ErrorStanzaName), null);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.ReadReservation"));
				return (KycServerState.Unreachable, null);
			}
		}

		/// <summary>
		/// Records a reserved preview the server already holds as sent and acted on, such as when the app stopped between
		/// sending it and recording it, and shows its status. It is never sent again. An approved preview is made into the
		/// final ID as when the server tells the app, and an ended one lets its chip read go, keeping the scan. The chip read
		/// stays with an approved preview only when the preview holds it, since its final ID takes it along.
		/// </summary>
		/// <param name="Sent">The reserved preview, as the server holds it.</param>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task RecordSentReservationAsync(LegalIdentity Sent)
		{
			KycReference? Reference = this.kycReference;
			if (Reference is null)
				return;

			KycServerState State = KycServerStates.Of(Sent.State);
			bool SentWithReadout = this.HoldsNfcReadout(Sent);

			ServiceRef.LogService.LogInformational("KycReservationAlreadySent",
				new KeyValuePair<string, object?>("ApplicationId", Sent.Id),
				new KeyValuePair<string, object?>("State", Sent.State.ToString()),
				new KeyValuePair<string, object?>("SentWithReadout", SentWithReadout));

			await this.kycService.ApplyPreviewSubmissionAsync(Reference, Sent, SentWithReadout);

			if (State == KycServerState.Approved)
			{
				// A chip read the preview never got must not go with its final ID.
				if (!SentWithReadout)
					await this.kycService.ClearChipCheckAsync(Reference);

				try
				{
					IKycPreviewPromotionService Promotion = ServiceRef.Provider.GetRequiredService<IKycPreviewPromotionService>();
					await Promotion.HandleApprovedPreviewIdentityAsync(Reference, Sent);
				}
				catch (Exception Ex)
				{
					// The promotion is resumed when the app next reads the application's state.
					ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.PreviewPromotion"));
				}
			}
			else if (KycChipReadoutRules.DropsChipCheck(State))
			{
				await this.kycService.ClearChipCheckAsync(Reference);
				if (string.Equals(ServiceRef.TagProfile.IdentityApplication?.Id, Sent.Id, StringComparison.OrdinalIgnoreCase))
					await ServiceRef.TagProfile.SetIdentityApplication(null, true);
			}

			await this.OpenStatusAfterSendAsync();
		}

		[RelayCommand]
		private async Task ExecuteApplyAsync()
		{
			await this.ApplyAsync();
		}

		/// <summary>
		/// Sends the application, with the PIN as the only confirmation.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task ApplyAsync()
		{
			if (this.applicationSent)
				return;

			await this.applyGuard.RunIfNotBusy(async () =>
			{
				await this.SendCoreAsync(false, true);
			});
		}

		/// <summary>
		/// Sends the application. Before anything is sent, the server is asked for the user's own applications, so a second
		/// application never waits for review next to the first (<see cref="MaySendNewApplicationAsync"/>). Callers run it
		/// under the guard that keeps two sends from running at once.
		/// </summary>
		/// <param name="AlreadyConfirmed">If the user has confirmed sending with the PIN already, as part of replacing the
		/// application that waited for review, so the PIN is not asked for again.</param>
		/// <param name="CheckServer">If the server is asked for the user's own applications first. Replacing an application
		/// asks before the PIN instead.</param>
		/// <param name="ContactDone">The phone number and email address whose codes were dealt with already, as part of
		/// replacing the application that waited for review, so no code page opens and nothing is sent when they need codes
		/// again; or null, when this send decides on the codes itself.</param>
		/// <returns>If the application was sent.</returns>
		private async Task<bool> SendCoreAsync(bool AlreadyConfirmed, bool CheckServer, KycContactConfirmation? ContactDone = null)
		{
			if (this.applicationSent || this.process is null || this.kycReference is null)
				return false;

			if (await StopForContactChangeAsync())
				return false;

			// An approved application waits for its final ID, and is never sent again.
			if (this.IsAwaitingFinalId)
			{
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.KycIdBeingApproved)]);
				this.NotifyAwaitingFinalIdChanged();
				return false;
			}

			this.RefreshDerivedEvidenceState();
			await this.BuildMappedValuesAsync();
			if (await this.TryRedirectToChipReadAsync())
				return false;

			KycEvidenceValidationResult EvidenceValidation = this.evidenceValidationService.Validate(this.process, this.kycReference);
			if (!EvidenceValidation.CanSubmit)
			{
				string Title = EvidenceValidation.TitleResourceKey is null
					? ServiceRef.Localizer[nameof(AppResources.AlertKycApplicationNotSentTitle)]
					: ServiceRef.Localizer[EvidenceValidation.TitleResourceKey];
				string Message = EvidenceValidation.MessageResourceKey is null
					? ServiceRef.Localizer[nameof(AppResources.AlertKycNotSentTryLaterBody)]
					: ServiceRef.Localizer[EvidenceValidation.MessageResourceKey];
				await ServiceRef.AlertService.ShowErrorAsync(Title, Message);
				return false;
			}

			// A file larger than the server accepts would fail only after the application is reserved, so the user takes the
			// photo again before anything is sent.
			if (await this.StopForOversizedFileAsync())
				return false;

			if (CheckServer && !await this.MaySendNewApplicationAsync(null))
				return false;

			// The PIN is the only confirmation: its line says what is sent, as the summary does.
			if (!AlreadyConfirmed)
			{
				IAuthenticationService Auth = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
				if (!await Auth.AuthenticateUserAsync(AuthenticationPurpose.SignApplication, true,
					ServiceRef.Localizer[nameof(AppResources.KycSendPinDetails)]))
				{
					return false;
				}
			}
			if (this.attachments is null || this.mappedValues is null) return false;

			// The chip read goes only to the identity it was read for, which the server replays it with. When it would go to
			// another one, such as a new identity sending makes, nothing is sent and the chip is read again. The reservation is
			// read once here, so the attachment and the identity it goes to can't differ.
			string ReservedPreviewIdentityId = this.kycReference.ReservedPreviewIdentityId?.Trim() ?? string.Empty;
			KycReadoutOnSend Readout = this.ReadoutOnSend(ReservedPreviewIdentityId);
			if (Readout == KycReadoutOnSend.ReadChipAgain)
			{
				if (this.ReadoutBelongsToSentApplication())
				{
					// The chip read still belongs to the application sent before, which the provider approved and whose ID is
					// being made.
					await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.KycIdBeingApproved)]);
					this.NotifyAwaitingFinalIdChanged();
					return false;
				}

				await this.DropChipReadoutAsync();
				if (this.IsChipOffered)
				{
					await this.OpenChipReadBeforeSendingAsync();
					return false;
				}

				// The form reads no chip now, so the application is sent without the chip read.
				Readout = KycReadoutOnSend.SendWithout;
			}

			bool UsedNfc = this.AddNfcReadoutAttachment(Readout == KycReadoutOnSend.Attach);
			KycApplicationContentSet SubmissionContent = this.contentPolicyService.BuildFirstApplicationContent(
				this.process.ApplicationPolicy,
				this.mappedValues,
				this.attachments);
			(bool CanSubmitWithKeys, bool GenerateNewKeys) = await this.ResolveSubmissionKeyGenerationAsync(this.process.ApplicationPolicy.Mode == KycApplicationMode.Preview);
			if (!CanSubmitWithKeys)
			{
				await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertKycApplicationNotSentTitle)],
					ServiceRef.Localizer[nameof(AppResources.AlertKycNotSignedBody)]);
				return false;
			}

			// The phone number and email address the application sends get fresh codes when they were last confirmed long
			// ago, or differ from the ones confirmed, so the server accepts them. The codes come last, after the chip read and
			// the PIN, and change neither the reservation nor the chip read. They go to the values in the content that is sent,
			// which nothing changes meanwhile. The application is sent right after them, from the same network, which the
			// server checks them from. When the user goes back, nothing is sent.
			(string ContactPhone, string ContactEMail) = ContactValuesOf(SubmissionContent.Properties);
			if (ContactDone is not null)
			{
				// Replacing an application deals with the codes before it withdraws the one that waits, so no code page opens
				// here. The codes accepted then are kept as pending, so the check passes unless the values changed or the codes
				// grew old while the user waited. Then nothing is sent, and the form is left ready to send, which asks for the
				// codes first.
				KycContactCheck Contact = await KycContactStore.CheckAsync(ContactPhone, ContactEMail, this.kycReference?.ApplicationReview);
				await MainThread.InvokeOnMainThreadAsync(() => this.NeedsContactCodes = Contact.NeedsCodes);
				if (Contact.NeedsCodes)
				{
					ServiceRef.LogService.LogWarning("KYC replacement not sent: its phone number or email address needs codes again.");
					return false;
				}
			}
			else if (!await this.ConfirmContactIfNeededAsync(ContactPhone, ContactEMail))
			{
				return false;
			}

			(bool Succeeded, LegalIdentity? Added) = await this.SendApplicationAsync(SubmissionContent, GenerateNewKeys, ReservedPreviewIdentityId);
			if (Succeeded && Added is not null)
			{
				// Only now can the server's date for the phone number and email address have moved, so fresh pending codes for
				// them become the confirmation.
				await KycContactStore.PromotePendingAsync(ContactPhone, ContactEMail);

				if (!this.ValidateReservedPreviewSubmissionIdentity(Added, ReservedPreviewIdentityId))
				{
					await ServiceRef.AlertService.ShowErrorAsync(
						ServiceRef.Localizer[nameof(AppResources.AlertKycSendNotConfirmedTitle)],
						ServiceRef.Localizer[nameof(AppResources.AlertKycSendNotConfirmedBody)]);
					return false;
				}

				// The application is sent. A failure in what follows only affects how it is shown, so it is logged, and the
				// caller still learns that the application was sent.
				try
				{
					await ServiceRef.TagProfile.SetIdentityApplication(Added, true);
					this.applicationSent = true;
					NotifyApplicationSubmitted();
					if (this.kycReference is not null)
					{
						try
						{
							if (this.process.ApplicationPolicy.Mode == KycApplicationMode.Preview)
								await this.kycService.ApplyPreviewSubmissionAsync(this.kycReference, Added, UsedNfc);
							else
								await this.kycService.ApplySubmissionAsync(this.kycReference, Added, UsedNfc);
						}
						catch (Exception Ex) { ServiceRef.LogService.LogException(Ex); }
					}
					this.ErrorDescription = null;
					this.HasErrorDescription = false;
					this.InvalidatedItems.Clear();
					this.ReviewIssues.Clear();
					this.NeedsChangesMessage = null;
					this.OnPropertyChanged(nameof(this.HasReviewIssues));
					this.OnPropertyChanged(nameof(this.ShouldShowRejectionBanner));
					this.OnPropertyChanged(nameof(this.ShowNeedsChanges));
					this.OnPropertyChanged(nameof(this.ShowNeedsChangesFallback));
					this.RemovePendingAndResubmitCommand?.NotifyCanExecuteChanged();
					foreach (LegalIdentityAttachment LocalAttachment in this.attachments)
					{
						Attachment? Match = Added.Attachments.FirstOrDefault(Candidate => string.Equals(Candidate.FileName, LocalAttachment.FileName, StringComparison.OrdinalIgnoreCase));
						if (Match is not null && LocalAttachment.Data is not null && LocalAttachment.ContentType is not null)
						{
							await ServiceRef.AttachmentCacheService.Add(Match.Url, Added.Id, true, LocalAttachment.Data, LocalAttachment.ContentType);
						}
					}
					this.applicationId = Added.Id;
					this.ApplicationSentPublic = true;
					int AnchorAfterApply = this.currentPageIndex >= 0 ? this.currentPageIndex : this.navigation.AnchorPageIndex;
					this.navigation = this.navigation with { State = KycFlowState.Summary, AnchorPageIndex = AnchorAfterApply, CurrentPageIndex = AnchorAfterApply >= 0 ? AnchorAfterApply : this.navigation.CurrentPageIndex };
					this.NotifyNavigationChanged();
					await this.OpenStatusAfterSendAsync();
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}

				return true;
			}

			return false;
		}

		/// <summary>
		/// Shows the status of the application that was just sent, where the user follows it, asks people to confirm their
		/// details, and can withdraw it. The form and the pages before it are left, so back from the status leads home.
		/// </summary>
		private async Task OpenStatusAfterSendAsync()
		{
			if (this.kycReference is null)
				return;

			KycProcessNavigationArgs Args = new KycProcessNavigationArgs(this.kycReference);

			await ServiceRef.NavigationService.PopToRootAsync();
			await ServiceRef.NavigationService.GoToAsync(nameof(KycApplicationStatusPage), Args);
		}

		/// <summary>
		/// Asks the server for the user's own applications before a new one is sent, so a second application never waits for
		/// review next to the first. When one already waits, nothing is sent and its status is shown instead, as
		/// <see cref="KycAdoptionRules"/> decides. When the server can't be asked, nothing is sent and the user is told to try
		/// again.
		/// </summary>
		/// <remarks>
		/// <para>
		/// The server lists the account's own legal identities with their states (<c>getLegalIdentities</c>), but not
		/// previews, so the application the profile holds is also read on its own when the list does not have it.
		/// Applications the app has withdrawn but could not yet obsolete, the ID in use and the reserved preview the new
		/// application completes do not count. A direct application sent to the server removes the earlier ones that wait,
		/// so a second application waiting for review can only come from previews.
		/// </para>
		/// <para>
		/// The check can't be cancelled on the server, so an answer that comes after the user has left the form is dropped.
		/// </para>
		/// </remarks>
		/// <param name="ReplacingId">The application that is about to be withdrawn and replaced, which does not count, or null.</param>
		/// <returns>If the new application may be sent.</returns>
		private async Task<bool> MaySendNewApplicationAsync(string? ReplacingId)
		{
			CancellationToken Lifetime;
			try
			{
				Lifetime = this.lifetime.Token;
			}
			catch (ObjectDisposedException)
			{
				return false;
			}

			string? TrackedId = ServiceRef.TagProfile.IdentityApplication?.Id;
			List<string?> Excluded = new List<string?>
			{
				ReplacingId,
				ServiceRef.TagProfile.LegalIdentity?.Id,
				this.kycReference?.ReservedPreviewIdentityId
			};
			List<LegalIdentity> OnServer;

			try
			{
				LegalIdentity[] Listed = await ServiceRef.XmppService.GetLegalIdentities().WaitAsync(Lifetime);
				OnServer = Listed.Where(Identity => Identity is not null && !string.IsNullOrWhiteSpace(Identity.Id)).ToList();
				Excluded.AddRange(await this.kycService.GetAbandonedApplicationIdentityIdsAsync().WaitAsync(Lifetime));

				if (!string.IsNullOrWhiteSpace(TrackedId) &&
					!Excluded.Any(Id => KycPendingApplications.SameIdentity(Id, TrackedId)) &&
					!OnServer.Any(Identity => KycPendingApplications.SameIdentity(Identity.Id, TrackedId)))
				{
					LegalIdentity? TrackedOnServer = await ReadOwnApplicationAsync(TrackedId).WaitAsync(Lifetime);
					if (TrackedOnServer is not null)
						OnServer.Add(TrackedOnServer);
				}
			}
			catch (OperationCanceledException)
			{
				return false;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.CheckPendingApplications"));
				if (!this.IsStillShown(Lifetime))
					return false;

				await ServiceRef.AlertService.ShowErrorAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertKycApplicationNotSentTitle)],
					ServiceRef.Localizer[nameof(AppResources.KycCantCheckApplications)]);
				return false;
			}

			if (!this.IsStillShown(Lifetime))
				return false;

			List<KycServerApplication> Applications = OnServer
				.Select(Identity => new KycServerApplication(Identity.Id, Identity.State == IdentityState.Created, Identity.Created))
				.ToList();
			KycSendCheck Check = KycPendingApplications.Check(Applications, Excluded, TrackedId);
			if (Check.Kind == KycSendCheckKind.Send)
				return true;

			// Replace acts only on the application the page shows. Another one that waits is never taken over then: the user is
			// told, and nothing is withdrawn.
			if (KycReplaceRules.OtherApplicationStops(ReplacingId is not null, Check.Kind))
			{
				if (this.IsStillShown(Lifetime))
				{
					await ServiceRef.AlertService.ShowNoticeAsync(
						ServiceRef.Localizer[nameof(AppResources.KycReplaceNotPossibleTitle)],
						ServiceRef.Localizer[nameof(AppResources.KycReplaceOtherApplicationWaiting)]);
				}

				return false;
			}

			LegalIdentity? Waiting = OnServer.FirstOrDefault(Identity => KycPendingApplications.SameIdentity(Identity.Id, Check.ApplicationId));
			if (Waiting is null)
				return true;

			KycReference? Owner = await this.kycService.FindReferenceForIdentityAsync(Waiting);
			bool CanSign = await CanSignForAsync(Waiting);
			bool HasPreviewLink = !string.IsNullOrWhiteSpace(Waiting[Constants.XmppProperties.Preview]);
			KycAdoptionDecision Decision = KycAdoptionRules.Decide(Owner is not null, HasPreviewLink, CanSign);

			ServiceRef.LogService.LogInformational("KycSendFoundApplicationWaiting",
				new KeyValuePair<string, object?>("Check", Check.Kind.ToString()),
				new KeyValuePair<string, object?>("Decision", Decision.ToString()),
				new KeyValuePair<string, object?>("ApplicationId", Waiting.Id));

			if (!this.IsStillShown(Lifetime))
				return false;

			if (Decision == KycAdoptionDecision.SendNormally)
				return true;

			await this.ShowWaitingApplicationAsync(Waiting, Owner, Check.Kind == KycSendCheckKind.Adopt, Lifetime);
			return false;
		}

		/// <summary>
		/// Tells the user when a change of the phone number or email address waits for its new ID. An application sent now
		/// would remove that new ID's application on the server, so nothing is sent or asked for meanwhile.
		/// </summary>
		/// <returns>If a change waits, and the user was told.</returns>
		private static async Task<bool> StopForContactChangeAsync()
		{
			if (!await ContactChangeService.IsUnderWayAsync())
				return false;

			await ServiceRef.AlertService.ShowNoticeAsync(
				ServiceRef.Localizer[nameof(AppResources.AlertKycCantApplyYetTitle)],
				ServiceRef.Localizer[nameof(AppResources.KycContactChangeWaiting)]);
			return true;
		}

		/// <summary>
		/// Gets if the form is still the page the user sees, and still alive, so a late answer may act.
		/// </summary>
		/// <param name="Lifetime">The form's lifetime.</param>
		/// <returns>If the form is still shown.</returns>
		private bool IsStillShown(CancellationToken Lifetime)
		{
			BaseContentPage? Page = ServiceRef.NavigationService.CurrentPage;
			return !Lifetime.IsCancellationRequested &&
				!this.disposedValue &&
				(Page is null || ReferenceEquals(Page.BindingContext, this));
		}

		/// <summary>
		/// Reads one of the user's own applications from the server, also a preview, which the server's list leaves out.
		/// </summary>
		/// <param name="IdentityId">The application's identifier.</param>
		/// <returns>The application, or null when the server no longer has it.</returns>
		private static async Task<LegalIdentity?> ReadOwnApplicationAsync(string IdentityId)
		{
			try
			{
				return await ServiceRef.XmppService.GetLegalIdentity(IdentityId);
			}
			catch (Waher.Networking.XMPP.StanzaErrors.ItemNotFoundException)
			{
				return null;
			}
		}

		/// <summary>
		/// Gets if the phone's keys can sign for an identity. An identity they can't sign for is never taken in, since once
		/// approved it would replace the ID in use with one the phone can't use.
		/// </summary>
		/// <param name="Identity">The identity.</param>
		/// <returns>If the phone can sign for it. When that can't be told, it can't.</returns>
		private static async Task<bool> CanSignForAsync(LegalIdentity Identity)
		{
			try
			{
				return await ServiceRef.XmppService.CanSignWithCurrentKeysAsync(Identity);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
			}
		}

		/// <summary>
		/// Shows an application that already waits for review, instead of sending a second one. The application on the phone
		/// that follows it shows its status; when nothing follows it, the open application takes it over. One the profile does
		/// not hold is taken into the profile.
		/// </summary>
		/// <param name="Waiting">The application that waits for review.</param>
		/// <param name="Owner">The application on the phone that follows it, or null when none does.</param>
		/// <param name="Adopt">If the profile does not hold it yet.</param>
		/// <param name="Lifetime">The form's lifetime, so nothing is shown after the user has left.</param>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task ShowWaitingApplicationAsync(LegalIdentity Waiting, KycReference? Owner, bool Adopt, CancellationToken Lifetime)
		{
			if (Owner is null && this.kycReference is not null)
			{
				// Nothing on the phone follows it, and it links to no preview, so this application takes it over. Its earlier
				// preview, scanned document and chip check are let go, since the server holds none of them for this application.
				await this.ForgetReservedPreviewIdentityAsync();
				await this.kycService.AdoptApplicationAsync(this.kycReference, Waiting);
				Owner = this.kycReference;
			}

			if (Owner is null || !this.IsStillShown(Lifetime))
				return;

			if (Adopt)
				await ServiceRef.TagProfile.SetIdentityApplication(Waiting, true);

			await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.KycApplicationAlreadyWaiting)]);
			await ServiceRef.NavigationService.PopToRootAsync();
			await ServiceRef.NavigationService.GoToAsync(nameof(KycApplicationStatusPage), new KycProcessNavigationArgs(Owner));
		}

		private async Task<(bool CanSubmit, bool GenerateNewKeys)> ResolveSubmissionKeyGenerationAsync(bool PreviewMode)
		{
			if (PreviewMode)
			{
				string ReservedPreviewIdentityId = this.kycReference?.ReservedPreviewIdentityId?.Trim() ?? string.Empty;
				if (!string.IsNullOrWhiteSpace(ReservedPreviewIdentityId))
				{
					bool CanSignForReservedPreview = await this.CanSignForIdentityAsync(ReservedPreviewIdentityId);
					if (!CanSignForReservedPreview)
					{
						ServiceRef.LogService.LogWarning(
							"KYC preview submission blocked because the current signing keys cannot sign for the reserved preview identity.",
							new KeyValuePair<string, object?>("HasReservedPreviewIdentityId", true));
						return (false, false);
					}

					return (true, false);
				}
			}

			try
			{
				bool HasExistingSigningKey = await this.HasExistingSigningKeyAsync();
				return (true, !HasExistingSigningKey);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex,
					new KeyValuePair<string, object?>("Operation", "KYC.SubmissionSigningKeyCheck"));
				return (false, false);
			}
		}

		/// <summary>
		/// Sends the application while the view shows that it is being sent.
		/// </summary>
		/// <param name="SubmissionContent">The properties and attachments to submit.</param>
		/// <param name="GenerateNewKeys">Whether new signing keys should be generated.</param>
		/// <param name="ReservedPreviewIdentityId">The reservation the application completes, as read once for this send, or an
		/// empty string when none is held.</param>
		/// <returns>Whether the request succeeded, and the identity that was added.</returns>
		private async Task<(bool Succeeded, LegalIdentity? Identity)> SendApplicationAsync(
			KycApplicationContentSet SubmissionContent,
			bool GenerateNewKeys,
			string ReservedPreviewIdentityId)
		{
			await MainThread.InvokeOnMainThreadAsync(() => this.IsSubmitting = true);
			try
			{
				return await this.SubmitApplicationContentAsync(SubmissionContent, GenerateNewKeys, ReservedPreviewIdentityId);
			}
			finally
			{
				await MainThread.InvokeOnMainThreadAsync(() => this.IsSubmitting = false);
			}
		}

		/// <summary>
		/// Sends the application: a direct application, a preview that makes a new identity, or the reservation it completes.
		/// A reservation whose sending had begun is finished instead (<see cref="FinishSendingReservationAsync"/>).
		/// </summary>
		/// <param name="SubmissionContent">The properties and attachments to submit.</param>
		/// <param name="GenerateNewKeys">Whether new signing keys should be generated.</param>
		/// <param name="ReservedPreviewIdentityId">The reservation the application completes, as read once for this send, or an
		/// empty string when none is held.</param>
		/// <returns>Whether the request succeeded, and the identity that was added.</returns>
		private async Task<(bool Succeeded, LegalIdentity? Identity)> SubmitApplicationContentAsync(
			KycApplicationContentSet SubmissionContent,
			bool GenerateNewKeys,
			string ReservedPreviewIdentityId)
		{
			if (this.process is null)
				return (false, null);

			if (this.process.ApplicationPolicy.Mode != KycApplicationMode.Preview)
			{
				return await ServiceRef.NetworkService.TryRequest(() =>
					ServiceRef.XmppService.AddLegalIdentity(
						SubmissionContent.Properties.ToArray(),
						GenerateNewKeys,
						SubmissionContent.Attachments.ToArray()));
			}

			if (string.IsNullOrWhiteSpace(ReservedPreviewIdentityId))
			{
				// A new identity was never read from a chip, so no chip read goes with it.
				string NfcName = this.NfcAttachmentName();
				LegalIdentityAttachment[] WithoutReadout = SubmissionContent.Attachments
					.Where(Item => !string.Equals(Item.FileName, NfcName, StringComparison.OrdinalIgnoreCase))
					.ToArray();

				return await ServiceRef.NetworkService.TryRequest(() =>
					ServiceRef.XmppService.AddPreviewLegalIdentity(
						SubmissionContent.Properties.ToArray(),
						GenerateNewKeys,
						WithoutReadout));
			}

			LegalIdentity? ToFinish = this.reservationToFinish;
			if (ToFinish is not null && KycWithdrawRules.SameApplication(ToFinish.Id, ReservedPreviewIdentityId))
			{
				IReadOnlyList<LegalIdentityAttachment> Attachments = SubmissionContent.Attachments.ToList();
				return await ServiceRef.NetworkService.TryRequest(() =>
					this.FinishSendingReservationAsync(ReservedPreviewIdentityId, ToFinish, Attachments));
			}

			return await ServiceRef.NetworkService.TryRequest(() =>
				ServiceRef.XmppService.CompletePreviewLegalIdentity(
					ReservedPreviewIdentityId,
					SubmissionContent.Attachments.ToArray()));
		}

		/// <summary>
		/// Finishes sending a reservation whose sending had begun, such as when the app stopped while the files were uploaded
		/// or before the reservation was marked ready for approval. The server refuses a file it already holds, so only the
		/// files it lacks are uploaded (<see cref="KycChipReadoutRules.FilesToUpload"/>), with the same upload sending uses, and
		/// then the reservation is marked ready for approval.
		/// </summary>
		/// <param name="ReservedPreviewIdentityId">The reservation.</param>
		/// <param name="OnServer">The reservation as the server held it before this send.</param>
		/// <param name="Attachments">The files the application sends.</param>
		/// <returns>The reservation after the files were uploaded.</returns>
		private async Task<LegalIdentity> FinishSendingReservationAsync(string ReservedPreviewIdentityId, LegalIdentity OnServer,
			IReadOnlyList<LegalIdentityAttachment> Attachments)
		{
			string NfcName = this.NfcAttachmentName();
			bool SendsReadout = Attachments.Any(Item =>
				string.Equals(Item.FileName, NfcName, StringComparison.OrdinalIgnoreCase));
			bool ServerHoldsReadoutName = this.HoldsNfcReadout(OnServer);
			IReadOnlyList<string> ToUpload = KycChipReadoutRules.FilesToUpload(
				Attachments.Select(Item => Item.FileName ?? string.Empty),
				(OnServer.Attachments ?? Array.Empty<Attachment>()).Select(Held => Held.FileName ?? string.Empty),
				SendsReadout ? NfcName : null);

			LegalIdentity Result = OnServer;
			foreach (LegalIdentityAttachment ToSend in Attachments)
			{
				if (!ToUpload.Contains(ToSend.FileName ?? string.Empty, StringComparer.OrdinalIgnoreCase))
					continue;

				bool IsReadout = string.Equals(ToSend.FileName, NfcName, StringComparison.OrdinalIgnoreCase);
				try
				{
					Result = await ServiceRef.XmppService.UploadLegalIdentityAttachments(ReservedPreviewIdentityId, ToSend);
				}
				catch (Waher.Networking.XMPP.StanzaErrors.ForbiddenException Ex) when (IsReadout && ServerHoldsReadoutName)
				{
					// The server refuses the very same chip read a second time, so it is already there.
					ServiceRef.LogService.LogInformational("KycReservationReadoutAlreadyUploaded",
						new KeyValuePair<string, object?>("Message", Ex.Message));
				}
			}

			await ServiceRef.XmppService.ReadyLegalIdentityForApproval(ReservedPreviewIdentityId);
			ServiceRef.LogService.LogInformational("KycReservationSendingFinished",
				new KeyValuePair<string, object?>("ApplicationId", ReservedPreviewIdentityId),
				new KeyValuePair<string, object?>("Uploaded", ToUpload.Count));
			return Result;
		}

		/// <summary>
		/// Gets if the identity that sending returned is the reservation the application completed, when it completed one.
		/// </summary>
		/// <param name="Identity">The identity sending returned.</param>
		/// <param name="ReservedPreviewIdentityId">The reservation the application completed, as read once for this send, or
		/// an empty string when none was held.</param>
		/// <returns>If the identity is the one expected.</returns>
		private bool ValidateReservedPreviewSubmissionIdentity(LegalIdentity Identity, string ReservedPreviewIdentityId)
		{
			if (this.process?.ApplicationPolicy.Mode != KycApplicationMode.Preview)
				return true;

			if (string.IsNullOrWhiteSpace(ReservedPreviewIdentityId))
				return true;

			return string.Equals(Identity.Id, ReservedPreviewIdentityId, StringComparison.OrdinalIgnoreCase);
		}

		private async Task<bool> HasExistingSigningKeyAsync()
		{
			if (await ServiceRef.XmppService.HasSigningKeysAsync())
				return true;

			string IdentityId = ServiceRef.TagProfile.LegalIdentity?.Id?.Trim() ?? string.Empty;
			if (!string.IsNullOrWhiteSpace(IdentityId) && await ServiceRef.XmppService.HasPrivateKey(IdentityId))
				return true;

			string? ApplicationIdentityId = this.kycReference?.GetActiveApplicationIdentityId();
			return !string.IsNullOrWhiteSpace(ApplicationIdentityId) &&
				await ServiceRef.XmppService.HasPrivateKey(ApplicationIdentityId);
		}

		private async Task<bool> CanSignForIdentityAsync(string IdentityId)
		{
			if (string.IsNullOrWhiteSpace(IdentityId))
				return false;

			try
			{
				LegalIdentity Identity = await ServiceRef.XmppService.GetLegalIdentity(IdentityId.Trim());
				return await ServiceRef.XmppService.CanSignWithCurrentKeysAsync(Identity);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex,
					new KeyValuePair<string, object?>("Operation", "KYC.SubmissionPrivateKeyCheck"));
				return false;
			}
		}

		private async Task XmppService_IdentityApplicationChanged(object? sender, LegalIdentityEventArgs E)
		{
			// The server ends an application the user withdrew here as rejected or obsoleted. That is not a decision by the
			// provider, and the act that withdrew it updates the page, so nothing here changes, the page's copy included.
			if (ServiceRef.KycService.UserWithdrawals.IsUserWithdrawal(E.Identity.Id,
				E.Identity.State is IdentityState.Rejected or IdentityState.Obsoleted, DateTime.UtcNow))
			{
				return;
			}

			await MainThread.InvokeOnMainThreadAsync(async () =>
			{
				this.ApplicationSentPublic = ServiceRef.TagProfile.IdentityApplication is not null;

				// While an approved application waits for its final ID, the saved copy follows the final ID the app makes, so it
				// is read again: the form then moves on as below, or Send comes back when the state changed otherwise.
				if (this.IsAwaitingFinalId)
					await this.ReloadReferenceAsync();

				if (this.kycReference is not null && this.kycReference.MatchesIdentityId(E.Identity.Id))
				{
					KycReference? UpdatedReference = await this.kycService.FindReferenceByIdentityIdAsync(E.Identity.Id);
					if (UpdatedReference is null ||
						!string.Equals(UpdatedReference.ObjectId, this.kycReference.ObjectId, StringComparison.Ordinal))
					{
						return;
					}

					this.kycReference = UpdatedReference;
					if (E.Identity.State == IdentityState.Approved)
					{
						await this.ReturnToApplicationsAsync();
						return;
					}
					else if (E.Identity.State == IdentityState.Created &&
						this.kycReference.IsFinalIdentity(E.Identity.Id) &&
						!string.IsNullOrWhiteSpace(this.kycReference.PreviewIdentityId))
					{
						await this.ReturnToApplicationsAsync();
						return;
					}
					else if (E.Identity.State == IdentityState.Rejected || E.Identity.State == IdentityState.Obsoleted || E.Identity.State == IdentityState.Compromised)
					{
						this.applicationSent = false;
						this.ApplicationSentPublic = false;
						try
						{
							await ServiceRef.TagProfile.SetIdentityApplication(null, true);
						}
						catch (Exception Ex)
						{
							ServiceRef.LogService.LogException(Ex);
						}
						// The chip read went with the application that ended, so the chip is read again before sending.
						await this.DropOutdatedReadoutAsync();
						await this.BuildMappedValuesAsync();
						int AnchorRejected = this.currentPageIndex >= 0 ? this.currentPageIndex : this.navigation.AnchorPageIndex;
						this.navigation = this.navigation with { State = KycFlowState.Summary, AnchorPageIndex = AnchorRejected, CurrentPageIndex = AnchorRejected >= 0 ? AnchorRejected : this.navigation.CurrentPageIndex };
						this.SetEditingFromSummary(false);
						if (this.kycReference is not null && this.process is not null)
							await this.kycService.FlushSnapshotAsync(this.kycReference, this.process, this.navigation, this.Progress, this.CurrentPage?.Id);
						this.NotifyNavigationChanged();
						this.OnPropertyChanged(nameof(this.Progress));
						string AlertTitle;
						string AlertMessage;
						switch (E.Identity.State)
						{
							case IdentityState.Obsoleted when this.kycReference?.IsPreviewIdentity(E.Identity.Id) == true:
								// The server removed the preview before the application was finished.
								AlertTitle = ServiceRef.Localizer[nameof(AppResources.IdCardRanOutOfTimeTitle)];
								AlertMessage = ServiceRef.Localizer[nameof(AppResources.IdCardRanOutOfTimeBody)];
								break;
							case IdentityState.Obsoleted:
								AlertTitle = ServiceRef.Localizer[nameof(AppResources.AlertKycApplicationObsoletedTitle)];
								AlertMessage = ServiceRef.Localizer[nameof(AppResources.AlertKycApplicationEndedBody)];
								break;
							case IdentityState.Compromised:
								AlertTitle = ServiceRef.Localizer[nameof(AppResources.AlertKycApplicationCompromisedTitle)];
								AlertMessage = ServiceRef.Localizer[nameof(AppResources.AlertKycApplicationEndedBody)];
								break;
							default:
								AlertTitle = ServiceRef.Localizer[nameof(AppResources.AlertKycApplicationRejectedTitle)];
								AlertMessage = ServiceRef.Localizer[nameof(AppResources.AlertKycApplicationEndedBody)];
								break;
						}
						await ServiceRef.AlertService.ShowNoticeAsync(AlertTitle, AlertMessage);
					}
				}
				this.UpdateReviewIndicators();
			});
		}

		private Task BuildMappedValuesAsync()
		{
			if (this.process is null)
			{
				this.mappedValues = new();
				this.attachments = new();
				return Task.CompletedTask;
			}
			this.RefreshDerivedEvidenceState();
			return Task.Run(async () =>
			{
				(IReadOnlyList<Property> Props, IReadOnlyList<LegalIdentityAttachment> Atts) = await this.kycService.PreparePropertiesAndAttachmentsAsync(this.process, CancellationToken.None);
				this.mappedValues = Props.ToList();
				this.attachments = Atts.ToList();
				string? Jid = ServiceRef.TagProfile.LegalIdentity?.Properties.FirstOrDefault(p => p.Name == Constants.XmppProperties.Jid)?.Value ?? ServiceRef.XmppService.BareJid ?? string.Empty;
				string? Phone = ServiceRef.TagProfile.LegalIdentity?.Properties.FirstOrDefault(p => p.Name == Constants.XmppProperties.Phone)?.Value ?? ServiceRef.TagProfile.PhoneNumber ?? string.Empty;
				string? Email = ServiceRef.TagProfile.LegalIdentity?.Properties.FirstOrDefault(p => p.Name == Constants.XmppProperties.EMail)?.Value ?? ServiceRef.TagProfile.EMail ?? string.Empty;
				this.mappedValues.Add(new Property(Constants.XmppProperties.DeviceId, ServiceRef.PlatformSpecific.GetDeviceId()));
				if (!this.process.HasMapping(Constants.XmppProperties.Jid)) this.mappedValues.Add(new Property(Constants.XmppProperties.Jid, Jid));
				if (!this.process.HasMapping(Constants.XmppProperties.Phone)) this.mappedValues.Add(new Property(Constants.XmppProperties.Phone, Phone));
				if (!this.process.HasMapping(Constants.XmppProperties.EMail)) this.mappedValues.Add(new Property(Constants.XmppProperties.EMail, Email));
				if (!this.process.HasMapping(Constants.XmppProperties.Country) && !string.IsNullOrEmpty(ServiceRef.TagProfile.SelectedCountry))
					this.mappedValues.Add(new Property(Constants.XmppProperties.Country, ServiceRef.TagProfile.SelectedCountry));
				ISet<string> Invalid = KycSummary.BuildInvalidMappingSet(this.kycReference);
				KycSummaryModel Model = KycSummary.Generate(this.process, this.mappedValues, this.attachments, Invalid);
				// Wait until the summary is applied, so callers can decide on the next step from the keep choices it builds.
				// The photo is decoded here, off the main thread, and only when it changed.
				ImageSource? Photo = this.PhotoOfUser();
				await MainThread.InvokeOnMainThreadAsync(() => this.ApplySummaryModel(Model, Photo));
				await this.RefreshContactCheckAsync();
			});
		}

		/// <summary>
		/// Works out if the phone number and email address the application sends get fresh codes before it is sent, so the
		/// summary shows the card that says so and Send reads "Confirm and send". Send decides again right before sending.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task RefreshContactCheckAsync()
		{
			KycContactCheck Contact = KycContactCheck.None;
			try
			{
				if (!this.applicationSent && this.mappedValues is not null)
				{
					Contact = await KycContactStore.CheckAsync(
						this.MappedValueOf(Constants.XmppProperties.Phone),
						this.MappedValueOf(Constants.XmppProperties.EMail),
						this.kycReference?.ApplicationReview);
				}
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.ContactCheck"));
			}

			string Text = ContactCheckTextOf(Contact);
			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				this.NeedsContactCodes = Contact.NeedsCodes;
				this.ContactCheckText = Text;
			});
		}

		/// <summary>
		/// Gets the line of the summary's card that asks to confirm the phone number and email address, such as "Last
		/// confirmed 3 Mar 2024. We send a code to each, then your application goes straight away."
		/// </summary>
		/// <param name="Contact">What was decided about the phone number and email address.</param>
		/// <returns>The line.</returns>
		private static string ContactCheckTextOf(KycContactCheck Contact)
		{
			if (!Contact.LastConfirmedUtc.HasValue)
				return ServiceRef.Localizer[nameof(AppResources.KycContactCardBodyNoDate)];

			CultureInfo Culture = LocalizationManager.Current.CurrentCulture;
			string Date = KycContactRules.ToUtc(Contact.LastConfirmedUtc.Value).ToLocalTime().ToString("d MMM yyyy", Culture);
			return ServiceRef.Localizer[nameof(AppResources.KycContactCardBody), Date];
		}

		/// <summary>
		/// Gets the phone number and email address the application sends, from the values built for it.
		/// </summary>
		/// <returns>The two, or empty strings when the application sends none.</returns>
		private (string Phone, string EMail) ContactValues()
		{
			if (this.mappedValues is null)
				return (string.Empty, string.Empty);

			return ContactValuesOf(this.mappedValues);
		}

		/// <summary>
		/// Gets the phone number and email address among the details of an application.
		/// </summary>
		/// <param name="Properties">The details.</param>
		/// <returns>The two, or empty strings when the details hold none.</returns>
		private static (string Phone, string EMail) ContactValuesOf(IEnumerable<Property> Properties)
		{
			string Phone = string.Empty;
			string EMail = string.Empty;

			foreach (Property Item in Properties)
			{
				if (Item is null)
					continue;

				if (Phone.Length == 0 && string.Equals(Item.Name, Constants.XmppProperties.Phone, StringComparison.OrdinalIgnoreCase))
					Phone = Item.Value?.Trim() ?? string.Empty;
				else if (EMail.Length == 0 && string.Equals(Item.Name, Constants.XmppProperties.EMail, StringComparison.OrdinalIgnoreCase))
					EMail = Item.Value?.Trim() ?? string.Empty;
			}

			return (Phone, EMail);
		}

		/// <summary>
		/// Gets the phone number and email address the replacement of the application that waits for review will send: the
		/// values sent now, except one whose form fields are emptied because they hold details left out
		/// (<see cref="ClearUnvalidatedFieldsAsync"/>). A value the form does not hold comes from the ID in use, as now.
		/// </summary>
		/// <returns>The two, or empty strings for one the replacement will not send.</returns>
		private (string Phone, string EMail) ReplacementContactValues()
		{
			(string Phone, string EMail) = this.ContactValues();
			HashSet<string> LeftOut = this.UnvalidatedMappingKeys();

			if (this.IsEmptiedOnReplace(Constants.XmppProperties.Phone, LeftOut))
				Phone = string.Empty;

			if (this.IsEmptiedOnReplace(Constants.XmppProperties.EMail, LeftOut))
				EMail = string.Empty;

			return (Phone, EMail);
		}

		/// <summary>
		/// Gets if a detail the form holds is emptied when the application that waits for review is replaced: every field
		/// the application takes it from also holds a detail left out, so it is cleared, as
		/// <see cref="ClearUnvalidatedFieldsAsync"/> does.
		/// </summary>
		/// <param name="Mapping">The detail, such as <c>PHONE</c>.</param>
		/// <param name="LeftOut">The details and photos left out.</param>
		/// <returns>If the replacement sends no value for the detail.</returns>
		private bool IsEmptiedOnReplace(string Mapping, HashSet<string> LeftOut)
		{
			if (this.process is null || LeftOut.Count == 0 || !this.process.HasMapping(Mapping))
				return false;

			bool Held = false;
			foreach (ObservableKycField Field in this.SentFields())
			{
				if (string.IsNullOrWhiteSpace(Field.StringValue) ||
					!Field.Mappings.Any(Map => string.Equals(Map.Key, Mapping, StringComparison.OrdinalIgnoreCase)))
				{
					continue;
				}

				Held = true;
				if (!Field.Mappings.Any(Map => LeftOut.Contains(Map.Key)))
					return false;
			}

			return Held;
		}

		/// <summary>
		/// Gets the fields an application takes its details from: the visible fields on the visible pages, as the service
		/// that prepares the details reads them.
		/// </summary>
		/// <returns>The fields, in page order.</returns>
		private IEnumerable<ObservableKycField> SentFields()
		{
			if (this.process is null)
				yield break;

			foreach (KycPage Page in this.process.Pages)
			{
				if (!Page.IsVisible(this.process.Values))
					continue;

				foreach (ObservableKycField Field in Page.VisibleFields)
					yield return Field;

				foreach (KycSection Section in Page.AllSections)
				{
					foreach (ObservableKycField Field in Section.VisibleFields)
						yield return Field;
				}
			}
		}

		/// <summary>
		/// Decides if the phone number and email address get fresh codes (<see cref="KycContactStore.CheckAsync"/>), and when
		/// they do, asks for them on their own page.
		/// </summary>
		/// <param name="Phone">The phone number the application sends.</param>
		/// <param name="EMail">The email address the application sends.</param>
		/// <returns>If the application may be sent: no codes were needed, or every code was accepted. False when the user went
		/// back, so nothing is sent.</returns>
		private async Task<bool> ConfirmContactIfNeededAsync(string Phone, string EMail)
		{
			KycContactCheck Contact = await KycContactStore.CheckAsync(Phone, EMail, this.kycReference?.ApplicationReview);
			await MainThread.InvokeOnMainThreadAsync(() => this.NeedsContactCodes = Contact.NeedsCodes);
			if (!Contact.NeedsCodes)
				return true;

			if (!await ConfirmContactAsync(Phone, EMail))
				return false;

			// The codes were accepted and kept as pending, so a send that fails now is tried again without asking for them
			// while they are fresh.
			await MainThread.InvokeOnMainThreadAsync(() => this.NeedsContactCodes = false);
			return true;
		}

		/// <summary>
		/// Confirms the phone number and email address the application sends with a code each, on their own page, right
		/// before the application is sent. The codes go to exactly the number and the address the application sends. Nothing
		/// is sent from here, and the form, its chip read and its reservation stay as they are.
		/// </summary>
		/// <param name="Phone">The phone number the application sends.</param>
		/// <param name="EMail">The email address the application sends.</param>
		/// <returns>If every code was accepted. When the user went back, or the page could not open or show, nothing was
		/// confirmed.</returns>
		private static async Task<bool> ConfirmContactAsync(string Phone, string EMail)
		{
			KycConfirmContactNavigationArgs Args = new KycConfirmContactNavigationArgs(Phone, EMail);
			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(KycConfirmContactPage), Args, BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.ConfirmContact"));
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertKycContactCheckNotOpenedTitle)]);
				return false;
			}

			// The navigation says when the page has shown, or that it failed to. A page that never showed can never answer, so
			// the send is let go instead of waiting for good.
			Task<bool> Confirmed = Args.Confirmed;
			Task<bool> Shown = Args.NavigationCompletionSource.Task;
			if (await Task.WhenAny(Confirmed, Shown) == Shown && !await Shown && !Confirmed.IsCompleted)
			{
				ServiceRef.LogService.LogWarning("KYC phone and email confirmation page did not show.");
				return false;
			}

			return await Confirmed;
		}

		private void ApplySummaryModel(KycSummaryModel model, ImageSource? Photo)
		{
			this.PersonalInformationSummary = new ObservableCollection<DisplayQuad>(model.Get(KycSummary.Personal)?.Items ?? Array.Empty<DisplayQuad>());
			this.AddressInformationSummary = new ObservableCollection<DisplayQuad>(model.Get(KycSummary.Address)?.Items ?? Array.Empty<DisplayQuad>());
			this.AttachmentInformationSummary = new ObservableCollection<DisplayQuad>(model.Get(KycSummary.Attachments)?.Items ?? Array.Empty<DisplayQuad>());
			this.CompanyInformationSummary = new ObservableCollection<DisplayQuad>(model.Get(KycSummary.CompanyInfo)?.Items ?? Array.Empty<DisplayQuad>());
			this.CompanyAddressSummary = new ObservableCollection<DisplayQuad>(model.Get(KycSummary.CompanyAddress)?.Items ?? Array.Empty<DisplayQuad>());
			this.CompanyRepresentativeSummary = new ObservableCollection<DisplayQuad>(model.Get(KycSummary.CompanyRepresentative)?.Items ?? Array.Empty<DisplayQuad>());
			this.HasPersonalInformation = this.PersonalInformationSummary.Count > 0;
			this.HasAddressInformation = this.AddressInformationSummary.Count > 0;
			this.HasAttachments = this.AttachmentInformationSummary.Count > 0;
			this.HasNfcReadout = !string.IsNullOrWhiteSpace(this.kycReference?.NfcReadoutXml);
			this.HasCompanyInformation = this.CompanyInformationSummary.Count > 0;
			this.HasCompanyAddress = this.CompanyAddressSummary.Count > 0;
			this.HasCompanyRepresentative = this.CompanyRepresentativeSummary.Count > 0;
			this.KeepChoices = new ObservableCollection<KycKeepChoiceItem>(this.BuildKeepChoices(model));
			this.keepChoicesBuilt = true;
			this.alwaysKeptNames = this.BuildAlwaysKeptNames(model);
			this.AlwaysKeptText = string.Join(Environment.NewLine, this.alwaysKeptNames);
			this.UpdateShowsTexts();
			this.ApplySummaryHeader(model, Photo);
			this.UpdateReviewIndicators();
		}

		/// <summary>
		/// Fills the card at the top of the summary: the photo of the user, the name, the birth date with the nationality or
		/// country, and which document's chip was read. It uses only the standard legal ID details, never a field of a
		/// particular form, and is hidden when the form has no name.
		/// </summary>
		/// <param name="Model">The summary model holding the displayed details.</param>
		/// <param name="Photo">The photo of the user, decoded off the main thread, or null.</param>
		private void ApplySummaryHeader(KycSummaryModel Model, ImageSource? Photo)
		{
			this.SummaryName = KycSummaryHeader.NameOf(
				this.MappedValueOf(Constants.XmppProperties.FirstName),
				this.MappedValueOf(Constants.XmppProperties.MiddleNames),
				this.MappedValueOf(Constants.XmppProperties.LastNames));

			string? BirthDate = SummaryValueOf(Model, Constants.CustomXmppProperties.BirthDate);
			string? Country = SummaryValueOf(Model, Constants.XmppProperties.Nationality) ?? SummaryValueOf(Model, Constants.XmppProperties.Country);
			string Born = string.IsNullOrWhiteSpace(BirthDate) ? string.Empty : ServiceRef.Localizer[nameof(AppResources.KycSummaryBorn), BirthDate];
			this.SummaryBornText = KycSummaryHeader.LineOf(Born, Country);

			this.SummaryDocumentText = this.SummaryDocumentLine();
			this.SummaryPhoto = Photo;
		}

		/// <summary>
		/// Gets the line of the summary's card that says which document's chip was read, such as "Passport, chip read", or,
		/// once a chip read was let go, that the chip is read again before sending. Details are no longer said to be read from
		/// the chip until it is read again.
		/// </summary>
		/// <returns>The line, or an empty string when no chip is read or due.</returns>
		private string SummaryDocumentLine()
		{
			bool ReadAgain = this.IsChipReadDue();
			if (!ReadAgain && string.IsNullOrWhiteSpace(this.kycReference?.NfcReadoutXml))
				return string.Empty;

			return ReadAgain
				? this.ChipText(
					nameof(AppResources.KycSummaryPassportChipReadAgain),
					nameof(AppResources.KycSummaryIdCardChipReadAgain),
					nameof(AppResources.KycSummaryChipReadAgain))
				: this.ChipText(
					nameof(AppResources.KycSummaryPassportChipRead),
					nameof(AppResources.KycSummaryIdCardChipRead),
					nameof(AppResources.KycSummaryChipRead));
		}

		/// <summary>
		/// Gets the value the application sends for a property.
		/// </summary>
		/// <param name="Name">The property's name, such as <c>FIRST</c>.</param>
		/// <returns>The value, or null when the application has none.</returns>
		private string? MappedValueOf(string Name)
		{
			return this.mappedValues
				.FirstOrDefault(Property => string.Equals(Property.Name, Name, StringComparison.OrdinalIgnoreCase))?
				.Value;
		}

		/// <summary>
		/// Gets the value the summary shows for a detail, such as a birth date or a country name written out.
		/// </summary>
		/// <param name="Model">The summary model.</param>
		/// <param name="Mapping">The detail's mapping.</param>
		/// <returns>The value, or null when the summary has no such detail.</returns>
		private static string? SummaryValueOf(KycSummaryModel Model, string Mapping)
		{
			string? Value = Model.Sections
				.Where(Section => !string.Equals(Section.Id, KycSummary.Attachments, StringComparison.OrdinalIgnoreCase))
				.SelectMany(Section => Section.Items)
				.FirstOrDefault(Item => string.Equals(Item.Mapping, Mapping, StringComparison.OrdinalIgnoreCase))?
				.Value;

			return string.IsNullOrWhiteSpace(Value) ? null : Value;
		}

		/// <summary>
		/// Gets the photo of the user taken for the application: the photo field with the standard tag of a legal ID's photo
		/// of its holder.
		/// </summary>
		/// <returns>The photo, or null when the form has none or it was not taken.</returns>
		private ImageSource? PhotoOfUser()
		{
			if (this.process is null)
				return null;

			IEnumerable<ObservableKycField> Fields = this.process.Pages
				.SelectMany(Page => Page.AllFields.Concat(Page.AllSections.SelectMany(Section => Section.AllFields)));
			ObservableImageField? Photo = Fields
				.OfType<ObservableImageField>()
				.FirstOrDefault(Field => !string.IsNullOrWhiteSpace(Field.StringValue) &&
					Field.Mappings.Any(Map => string.Equals(Map.Key, profilePhotoMapping, StringComparison.OrdinalIgnoreCase)));
			if (Photo?.StringValue is not string Base64)
				return null;

			// The same photo is decoded once; a new photo replaces the decoded one.
			Tuple<string, ImageSource>? Cached = this.summaryPhotoCache;
			if (Cached is not null && string.Equals(Cached.Item1, Base64, StringComparison.Ordinal))
				return Cached.Item2;

			try
			{
				byte[] Bytes = Convert.FromBase64String(Base64);
				ImageSource Source = ImageSource.FromStream(() => new MemoryStream(Bytes));
				this.summaryPhotoCache = new Tuple<string, ImageSource>(Base64, Source);
				return Source;
			}
			catch (FormatException)
			{
				return null;
			}
		}

		/// <summary>
		/// Lists the details every finished identity holds, which the user can't leave out: the retained details and photos
		/// of the content policy that the summary shows.
		/// </summary>
		/// <remarks>
		/// Only preview applications have a final identity built from retained details, so none are listed in direct mode.
		/// </remarks>
		/// <param name="Model">The summary model holding the displayed details.</param>
		/// <returns>The names of the details, or an empty list.</returns>
		private List<string> BuildAlwaysKeptNames(KycSummaryModel Model)
		{
			if (this.process is null || this.process.ApplicationPolicy.Mode != KycApplicationMode.Preview)
				return new List<string>();

			List<string> Names = new List<string>();
			KycContentPolicy Policy = this.process.ApplicationPolicy.Content;

			foreach (string Mapping in KycKeepChoices.GetAlwaysKeptMappings(this.process))
			{
				DisplayQuad? Detail = Model.Sections
					.Where(Section => !string.Equals(Section.Id, KycSummary.Attachments, StringComparison.OrdinalIgnoreCase))
					.SelectMany(Section => Section.Items)
					.FirstOrDefault(Item => string.Equals(Item.Mapping, Mapping, StringComparison.OrdinalIgnoreCase));
				if (Detail is not null && !Names.Contains(Detail.Label, StringComparer.OrdinalIgnoreCase))
					Names.Add(Detail.Label);
			}

			foreach (DisplayQuad Photo in Model.Get(KycSummary.Attachments)?.Items ?? Array.Empty<DisplayQuad>())
			{
				bool Kept = Policy.KeepAttachmentNames.Contains(Photo.Label, StringComparer.OrdinalIgnoreCase) ||
					(Photo.Mapping is not null && Policy.KeepAttachmentTags.Contains(Photo.Mapping, StringComparer.OrdinalIgnoreCase));
				if (Kept && !Names.Contains(Photo.Value, StringComparer.OrdinalIgnoreCase))
					Names.Add(Photo.Value);
			}

			return Names;
		}

		/// <summary>
		/// Puts what the finished ID shows in words: the first few details every ID holds under the folded Always on your ID
		/// row, and on the summary's Your ID shows card, the first few details it shows and the optional ones left off
		/// (<see cref="KycStatusRules.DetailsSummary"/>).
		/// </summary>
		private void UpdateShowsTexts()
		{
			CultureInfo Culture = LocalizationManager.Current.CurrentCulture;
			List<string> Shown = this.alwaysKeptNames
				.Concat(this.KeepChoices.Where(Choice => Choice.IsKept).Select(Choice => Choice.Label))
				.ToList();
			List<string> LeftOff = this.KeepChoices
				.Where(Choice => !Choice.IsKept)
				.Select(Choice => KycApplicationNews.InSentence(Choice.Label, Culture))
				.ToList();

			this.AlwaysKeptSummaryText = KycStatusRules.DetailsSummary(this.alwaysKeptNames, Culture, Localize);
			this.ShowsSummaryText = KycStatusRules.DetailsSummary(Shown, Culture, Localize);
			this.LeftOffText = LeftOff.Count == 0
				? string.Empty
				: ServiceRef.Localizer[nameof(AppResources.KycShowsLeftOff), KycApplicationNews.JoinAnd(LeftOff, Localize)].Value;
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

		/// <summary>
		/// Builds the keep choices for optional retained details that have a value in the summary.
		/// </summary>
		/// <remarks>
		/// Choices only matter when a preview application verifies the details before the final identity is created,
		/// so none are offered in direct mode.
		/// </remarks>
		/// <param name="Model">The summary model holding the displayed details.</param>
		/// <returns>The keep choices, in content policy order.</returns>
		private List<KycKeepChoiceItem> BuildKeepChoices(KycSummaryModel Model)
		{
			List<KycKeepChoiceItem> Result = new List<KycKeepChoiceItem>();
			if (this.process is null || this.process.ApplicationPolicy.Mode != KycApplicationMode.Preview)
				return Result;

			foreach (KycKeepChoiceGroup Group in KycKeepChoices.GetChoiceGroups(this.process))
			{
				DisplayQuad? Detail = Model.Sections
					.SelectMany(Section => Section.Items)
					.FirstOrDefault(Item => string.Equals(Item.Mapping, Group.Id, StringComparison.OrdinalIgnoreCase));
				if (Detail is null || Group.PropertyKeys.Count == 0)
					continue;

				bool IsKept = KycKeepChoices.IsKept(this.process, Group.PropertyKeys[0]);
				Result.Add(new KycKeepChoiceItem(Group.Id, Detail.Label, Detail.Value, Group.PropertyKeys, IsKept, this.OnKeepChoiceChanged));
			}

			return Result;
		}

		private void OnKeepChoiceChanged(KycKeepChoiceItem Item)
		{
			if (this.process is null || this.ApplicationSentPublic)
				return;

			KycKeepChoices.SetKept(this.process, Item.PropertyKeys, Item.IsKept);
			this.UpdateShowsTexts();
			_ = this.PersistKeepChoicesAsync();
		}

		/// <summary>
		/// Saves keep choices right away instead of through the debounced field snapshot.
		/// </summary>
		/// <remarks>
		/// The user may send the application straight after changing a choice, and the final identity is built later from the saved values.
		/// </remarks>
		private async Task PersistKeepChoicesAsync()
		{
			if (this.kycReference is null || this.process is null)
				return;

			try
			{
				await this.kycService.FlushSnapshotAsync(this.kycReference, this.process, this.navigation, this.Progress, this.CurrentPage?.Id);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		private KycProcessState BuildProcessState()
		{
			if (this.process is null)
				return new KycProcessState(Array.Empty<KycPageState>(), this.navigation, this.applicationSent);

			this.RefreshDerivedEvidenceState();
			List<KycPageState> PageStates = new List<KycPageState>(this.process.Pages.Count);
			foreach (KycPage Page in this.process.Pages)
			{
				bool IsVisible = Page.IsVisible(this.process.Values);
				List<KycFieldState> FieldStates = new List<KycFieldState>();
				foreach (ObservableKycField Field in Page.AllFields)
				{
					if (!Field.IsVisible) continue;
					string? Value = string.IsNullOrWhiteSpace(Field.StringValue) ? null : Field.StringValue;
					FieldStates.Add(new KycFieldState(Field.Id, Field.IsValid, Value));
				}
				foreach (KycSection Section in Page.AllSections)
				{
					if (!Section.IsVisible) continue;
					foreach (ObservableKycField Field in Section.AllFields)
					{
						if (!Field.IsVisible) continue;
						string? Value = string.IsNullOrWhiteSpace(Field.StringValue) ? null : Field.StringValue;
						FieldStates.Add(new KycFieldState(Field.Id, Field.IsValid, Value));
					}
				}
				PageStates.Add(new KycPageState(Page.Id, IsVisible, FieldStates));
			}
			return new KycProcessState(PageStates, this.navigation, this.applicationSent);
		}

		/// <summary>
		/// Gets if the form shows an application: its stored application follows that identity. A review is only shown on
		/// the form of the application it names.
		/// </summary>
		/// <param name="ApplicationId">The identifier of the application.</param>
		/// <returns>If the form shows that application.</returns>
		public bool ShowsApplication(string? ApplicationId)
		{
			return this.kycReference?.MatchesIdentityId(ApplicationId) == true;
		}

		public async Task ApplyApplicationReviewAsync(ApplicationReview review)
		{
			this.ErrorDescription = review.Message;
			this.HasErrorDescription = !string.IsNullOrWhiteSpace(review.Message);
			if (this.kycReference is not null)
				await this.kycService.ApplyApplicationReviewAsync(this.kycReference, review);
			KycInvalidation.ApplyInvalidations(this.process, review, this.ErrorDescription);
			this.UpdateReviewIndicators();
			await this.BuildMappedValuesAsync();
		}

		/// <summary>
		/// Gets a value indicating whether the application that waits for review can be replaced: it may be withdrawn now, it
		/// holds details that wait for a person to check them, which the new application leaves out, and the review named no
		/// detail to fix. It uses the one guard for withdrawing (<see cref="KycApplicationWithdrawal.MayWithdraw"/>), so it is
		/// never offered while the ID is being made. Whether the replacement can be sent is checked when it starts, so the user
		/// is told why when it can't.
		/// </summary>
		public bool CanReplaceWithoutUnvalidated => this.HasUnvalidatedItems &&
			this.InvalidatedItems.Count == 0 &&
			KycApplicationWithdrawal.MayWithdraw(this.kycReference) &&
			this.HasUnvalidatedFieldsToClear();

		/// <summary>
		/// Replaces the application that waits for review with one without the details that wait for a person to check them.
		/// It is one act, run under the same guard as sending, so a tap on Send meanwhile can't start a second send.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanReplaceWithoutUnvalidated))]
		private async Task RemovePendingAndResubmitAsync()
		{
			await this.applyGuard.RunIfNotBusy(this.ReplacePendingAsync);
		}

		/// <summary>
		/// Replaces the application that waits for review. Everything is checked first: that the replacement can be sent with
		/// what was sent, minus only the details left out (<see cref="KycReplaceRules"/>), that the phone number and email
		/// address have fresh codes when they need them, and that the server holds no other application waiting for review.
		/// Then the user answers one question, on a sheet that warns the provider might not accept the application without
		/// those details and lists them (<see cref="KycSendAgainSheet"/>), and enters one PIN. After the PIN the
		/// application is read again, and nothing is withdrawn or sent when it changed meanwhile. The scanned document and its
		/// chip check stay through the withdrawal, so the replacement carries what was sent. If the replacement can't be sent
		/// after the withdrawal, the user is told so plainly, and the form is ready to send it with one PIN.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task ReplacePendingAsync()
		{
			KycReference? Reference = this.kycReference;
			LegalIdentity? Pending = KycApplicationWithdrawal.SentApplicationOf(Reference);
			if (Reference is null || Pending is null || this.process is null)
				return;

			if (await StopForContactChangeAsync())
				return;

			KycReplaceCheck Check = KycReplaceRules.Check(this.ReplaceFactsOf(Reference));
			if (Check != KycReplaceCheck.Replace)
			{
				string? Refusal = RefusalOf(Check);
				if (Refusal is not null)
				{
					await ServiceRef.AlertService.ShowNoticeAsync(
						ServiceRef.Localizer[nameof(AppResources.KycReplaceNotPossibleTitle)],
						ServiceRef.Localizer[Refusal]);
				}

				return;
			}

			// The codes come before anything else is asked or done, so a cancelled or missing code leaves the application that
			// waits as it is. The replacement then sends without asking for them again. The values are built afresh, as the
			// send builds them.
			await this.BuildMappedValuesAsync();

			(string ContactPhone, string ContactEMail) = this.ReplacementContactValues();
			if (!await this.ConfirmContactIfNeededAsync(ContactPhone, ContactEMail))
				return;

			KycContactConfirmation ContactDone = new KycContactConfirmation(ContactPhone, ContactEMail, DateTime.UtcNow);

			string PendingId = Pending.Id;
			List<string> LeftOut = this.DetailsLeftOutNames();
			if (LeftOut.Count == 0)
				return;

			if (!await KycSendAgainSheet.AskAsync(LeftOut))
				return;

			// Nothing is withdrawn unless the server can be reached and holds no other application that waits for review.
			// Replace acts only on the application the page shows, so another one that waits stops it.
			if (!await this.MaySendNewApplicationAsync(PendingId))
				return;

			// One PIN for the whole act. The new application is signed, so the purpose is signing an application, which is a
			// strong one.
			IAuthenticationService Auth = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
			if (!await Auth.AuthenticateUserAsync(AuthenticationPurpose.SignApplication, true,
				ServiceRef.Localizer[nameof(AppResources.KycReplacePinDetails)]))
			{
				return;
			}

			KycWithdrawOutcome Outcome = await KycApplicationWithdrawal.WithdrawConfirmedAsync(Reference, PendingId);
			if (Outcome == KycWithdrawOutcome.Changed)
			{
				await this.ReloadReferenceAsync();
				return;
			}

			if (Outcome != KycWithdrawOutcome.Withdrawn)
				return;

			// From here the waiting application is withdrawn, so any failure is told plainly, and the form is left ready to
			// send the new application with one PIN.
			bool Sent = false;
			try
			{
				// The server's update of the withdrawn application can swap the page's copy meanwhile, so the saved copy is read.
				await this.ReloadReferenceAsync();
				await this.ShowWithdrawnAsync();
				await this.ClearUnvalidatedFieldsAsync();

				try
				{
					if (this.process is not null && this.kycReference is not null)
						await this.kycService.FlushSnapshotAsync(this.kycReference, this.process, this.navigation, this.Progress, this.CurrentPage?.Id);
				}
				catch (Exception Ex)
				{
					// Saving the form is not needed to send it.
					ServiceRef.LogService.LogException(Ex);
				}

				Sent = await this.SendCoreAsync(true, false, ContactDone);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex, new KeyValuePair<string, object?>("Operation", "KYC.ReplaceApplication"));
			}

			if (!KycReplaceRules.ReportsNotSent(Outcome, Sent))
				return;

			try
			{
				this.ShowReadyToSend();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			await ServiceRef.AlertService.ShowErrorAsync(
				ServiceRef.Localizer[nameof(AppResources.AlertKycReplacementNotSentTitle)],
				ServiceRef.Localizer[nameof(AppResources.KycReplaceNotSent)]);
		}

		/// <summary>
		/// Gets the message that says why the application that waits for review can't be replaced, and what to do instead.
		/// </summary>
		/// <param name="Check">Why it can't be replaced.</param>
		/// <returns>The message's resource key, or null when nothing is said, because nothing was offered.</returns>
		private static string? RefusalOf(KycReplaceCheck Check)
		{
			return Check switch
			{
				KycReplaceCheck.CarriesChipCheck => nameof(AppResources.KycReplaceNeedsChipCheck),
				KycReplaceCheck.ChipRequired => nameof(AppResources.KycReplaceChipRequired),
				KycReplaceCheck.ChipReadFirst => nameof(AppResources.KycReplaceChipReadFirst),
				_ => null
			};
		}

		/// <summary>
		/// Gathers what decides if the application that waits for review can be replaced in place.
		/// </summary>
		/// <param name="Reference">The application on the phone.</param>
		/// <returns>The facts.</returns>
		private KycReplaceFacts ReplaceFactsOf(KycReference Reference)
		{
			KycNfcEvidencePolicy? Chip = this.process?.EvidencePolicy.TravelDocument.Nfc;

			return new KycReplaceFacts
			{
				MayWithdraw = KycApplicationWithdrawal.MayWithdraw(Reference),
				HasDetailsToLeaveOut = this.HasUnvalidatedFieldsToClear(),
				IsPreview = this.process?.ApplicationPolicy.Mode == KycApplicationMode.Preview,
				ChipEnabled = Chip?.Enabled == true,
				ChipRequired = Chip?.Required == true,
				PhoneReadsChips = ServiceRef.Provider.GetRequiredService<NeuroAccessMaui.Services.Nfc.INfcIsoDepSessionService>().IsPlatformSupported,
				HasChipCheck = KycReplaceRules.CarriesChipCheck(
					Reference.NfcReadoutXml,
					string.Equals(Reference.SubmittedVerificationMethod, KycService.NfcVerificationMethod, StringComparison.OrdinalIgnoreCase),
					KycApplicationWithdrawal.SentApplicationOf(Reference)?.Attachments?.Select(Attachment => Attachment.FileName),
					this.NfcAttachmentName()),
				HasScannedDocument = Reference.HasFullTravelDocumentMrz
			};
		}

		/// <summary>
		/// Gets the mappings of the details and photos that wait for a person to check them. The ID's own attributes the server
		/// adds are left out (<see cref="IdCardStateMapper.TechnicalClaims"/>).
		/// </summary>
		/// <returns>The mappings, and the file names and base names of the photos.</returns>
		private HashSet<string> UnvalidatedMappingKeys()
		{
			HashSet<string> MappingKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			ApplicationReview? Review = this.kycReference?.ApplicationReview;
			if (Review is null)
				return MappingKeys;

			foreach (string Claim in Review.UnvalidatedClaims ?? Array.Empty<string>())
			{
				if (IdCardStateMapper.IsUserDetail(Claim))
					MappingKeys.Add(Claim.Trim());
			}
			foreach (string Photo in Review.UnvalidatedPhotos ?? Array.Empty<string>())
			{
				if (!string.IsNullOrWhiteSpace(Photo))
				{
					string Trimmed = Photo.Trim();
					MappingKeys.Add(Trimmed);
					string? BaseName = Path.GetFileNameWithoutExtension(Trimmed);
					if (!string.IsNullOrWhiteSpace(BaseName))
						MappingKeys.Add(BaseName.Trim());
				}
			}

			return MappingKeys;
		}

		/// <summary>
		/// Gets the names of the details a replacement leaves out: the fields that hold a value and wait for a person to check
		/// them, by the labels the form uses, each once, in the order of the form.
		/// </summary>
		/// <returns>The names, or an empty list when nothing is left out.</returns>
		private List<string> DetailsLeftOutNames()
		{
			List<string> Names = new();
			if (this.process is null)
				return Names;

			HashSet<string> MappingKeys = this.UnvalidatedMappingKeys();
			if (MappingKeys.Count == 0)
				return Names;

			IEnumerable<ObservableKycField> Fields = this.process.Pages
				.SelectMany(Page => Page.AllFields.Concat(Page.AllSections.SelectMany(Section => Section.AllFields)));

			foreach (ObservableKycField Field in Fields)
			{
				if (string.IsNullOrWhiteSpace(Field.StringValue) || !Field.Mappings.Any(Map => MappingKeys.Contains(Map.Key)))
					continue;

				string Name = (Field.Label?.Text ?? Field.Id).Trim();
				if (Name.Length > 0 && !Names.Contains(Name, StringComparer.OrdinalIgnoreCase))
					Names.Add(Name);
			}

			return Names;
		}

		/// <summary>
		/// Checks if a field of the form holds a value for a detail or photo that waits for a person to check it, so a new
		/// application can leave it out.
		/// </summary>
		/// <returns>If there is such a value.</returns>
		private bool HasUnvalidatedFieldsToClear()
		{
			if (this.process is null)
				return false;

			HashSet<string> MappingKeys = this.UnvalidatedMappingKeys();
			if (MappingKeys.Count == 0)
				return false;

			return this.process.Pages
				.SelectMany(Page => Page.AllFields.Concat(Page.AllSections.SelectMany(Section => Section.AllFields)))
				.Any(Field => !string.IsNullOrWhiteSpace(Field.StringValue) && Field.Mappings.Any(Map => MappingKeys.Contains(Map.Key)));
		}

		/// <summary>
		/// Shows the summary of an application that was withdrawn, so it can be changed and sent again.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task ShowWithdrawnAsync()
		{
			this.ShowReadyToSend();
			this.RefreshDerivedEvidenceState();
			await this.BuildMappedValuesAsync();
		}

		/// <summary>
		/// Shows the summary with Send, once the application that waited for review is withdrawn, so the new application is
		/// sent with one PIN. It only changes what the page shows.
		/// </summary>
		private void ShowReadyToSend()
		{
			this.applicationSent = false;
			this.ApplicationSentPublic = false;

			int AnchorAfterRevoke = this.currentPageIndex >= 0 ? this.currentPageIndex : this.navigation.AnchorPageIndex;
			this.navigation = this.navigation with { State = KycFlowState.Summary, AnchorPageIndex = AnchorAfterRevoke, CurrentPageIndex = AnchorAfterRevoke >= 0 ? AnchorAfterRevoke : this.navigation.CurrentPageIndex };
			this.SetEditingFromSummary(false);
			this.NotifyNavigationChanged();
			this.NextCommand.NotifyCanExecuteChanged();
		}

		/// <summary>
		/// Reads the saved copy of the application again, such as after it changed while the user confirmed, or after it was
		/// withdrawn, and shows it as it is.
		/// </summary>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task ReloadReferenceAsync()
		{
			string? ObjectId = this.kycReference?.ObjectId;
			if (!string.IsNullOrEmpty(ObjectId))
			{
				try
				{
					KycReference? Saved = await Waher.Persistence.Database.TryLoadObject<KycReference>(ObjectId);
					if (Saved is not null)
						this.kycReference = Saved;
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			}

			this.UpdateReviewIndicators();
		}

		private async Task<bool> ClearUnvalidatedFieldsAsync()
		{
			if (this.process is null || this.kycReference?.ApplicationReview is null)
				return false;

			ApplicationReview review = this.kycReference.ApplicationReview;
			HashSet<string> mappingKeys = this.UnvalidatedMappingKeys();

			if (mappingKeys.Count == 0)
				return false;

			bool cleared = this.ClearFieldsForMappings(mappingKeys);

			if (!cleared)
				return false;

			this.mappedValues = this.mappedValues
				.Where(p => !mappingKeys.Contains(p.Name ?? string.Empty))
				.ToList();
			this.attachments = this.attachments
				.Where(a =>
				{
					string fileName = a.FileName ?? string.Empty;
					string baseName = Path.GetFileNameWithoutExtension(fileName) ?? fileName;
					return !mappingKeys.Contains(fileName.Trim()) && !mappingKeys.Contains(baseName.Trim());
				})
				.ToList();

			review.UnvalidatedClaims = Array.Empty<string>();
			review.UnvalidatedPhotos = Array.Empty<string>();

			await this.kycService.ApplyApplicationReviewAsync(this.kycReference, review);
			this.UpdateReviewIndicators();
			return true;
		}

		private bool ClearFieldsForMappings(HashSet<string> mappingKeys)
		{
			if (this.process is null || mappingKeys.Count == 0)
				return false;

			bool cleared = false;
			foreach (KycPage Page in this.process.Pages)
			{
				cleared |= this.ClearFields(Page.AllFields, mappingKeys);

				foreach (KycSection Section in Page.AllSections)
				{
					cleared |= this.ClearFields(Section.AllFields, mappingKeys);
				}
			}
			return cleared;
		}

		private bool ClearFields(IEnumerable<ObservableKycField> fields, HashSet<string> mappingKeys)
		{
			bool cleared = false;
			foreach (ObservableKycField Field in fields)
			{
				if (!Field.Mappings.Any(m => mappingKeys.Contains(m.Key)))
					continue;

				if (!string.IsNullOrWhiteSpace(Field.StringValue))
				{
					Field.StringValue = null;
					if (this.process is not null && this.process.Values.ContainsKey(Field.Id))
						this.process.Values[Field.Id] = null;
					cleared = true;
				}
			}
			return cleared;
		}

		private void UpdateReviewIndicators()
		{
			ApplicationReview? review = this.kycReference?.ApplicationReview;
			if (review is null)
			{
				this.InvalidatedItems.Clear();
				this.ReviewIssues.Clear();
				this.NeedsChangesMessage = null;
			}
			else
			{
				this.ApplyNeedsChanges(review);
			}

			this.fixesLeft = this.CountFixesLeft();

			this.OnPropertyChanged(nameof(this.HasReviewIssues));
			this.OnPropertyChanged(nameof(this.ShouldShowRejectionBanner));
			this.OnPropertyChanged(nameof(this.ShowNeedsChanges));
			this.OnPropertyChanged(nameof(this.ShowNeedsChangesFallback));
			this.OnPropertyChanged(nameof(this.IsAwaitingFinalId));
			this.OnPropertyChanged(nameof(this.NeedsChangesSummaryText));
			this.OnPropertyChanged(nameof(this.NeedsChangesFallbackText));
			this.OnPropertyChanged(nameof(this.NextButtonText));
			this.OnPropertyChanged(nameof(this.HasFixesLeft));
			this.OnPropertyChanged(nameof(this.FixesLeftText));
			this.OnPropertyChanged(nameof(this.ShowPinNote));
			this.RemovePendingAndResubmitCommand?.NotifyCanExecuteChanged();
			MainThread.BeginInvokeOnMainThread(this.NextCommand.NotifyCanExecuteChanged);
		}

		/// <summary>
		/// Counts the details the reviewer named, that the form can open, and that the user has not changed since the review.
		/// </summary>
		/// <returns>The number left, or null when the app kept no fingerprints for this application's review, so nothing is
		/// held back.</returns>
		private int? CountFixesLeft()
		{
			KycReference? Reference = this.kycReference;
			if (this.process is null ||
				this.ReviewIssues.Count == 0 ||
				Reference?.ReviewedFieldFingerprints is null ||
				!KycWithdrawRules.SameApplication(Reference.ReviewedIdentityId, Reference.GetActiveApplicationIdentityId()))
			{
				return null;
			}

			IEnumerable<KeyValuePair<string, string?>> Values = KycReference.CreatePersistentFields(this.process)
				.Select(Field => new KeyValuePair<string, string?>(Field.FieldId, Field.Value));
			HashSet<string> Changed = KycReviewFingerprints.ChangedFields(Reference.ReviewedFieldFingerprints, Values);

			List<KeyValuePair<string, IReadOnlyCollection<string>>> FieldMappings = new List<KeyValuePair<string, IReadOnlyCollection<string>>>();
			foreach (KycPage Page in this.process.Pages)
			{
				foreach (ObservableKycField Field in Page.AllFields.Concat(Page.AllSections.SelectMany(Section => Section.AllFields)))
				{
					IReadOnlyCollection<string> Mappings = Field.Mappings.Select(Map => Map.Key).ToList();
					FieldMappings.Add(new KeyValuePair<string, IReadOnlyCollection<string>>(Field.Id, Mappings));
				}
			}

			// A phone number or email address the server could not confirm gets codes, not a change in the form, so it never
			// holds Send back.
			ApplicationReview? Review = Reference.ApplicationReview;
			IEnumerable<KycReviewIssueItem> ToFix = this.ReviewIssues.Where(Item => !KycContactRules.IsContactRejectionOf(Review, Item.Mapping));

			return KycFixProgress.Left(ToFix, FieldMappings, Changed);
		}

		/// <summary>
		/// Lists what the reviewer asked the user to change: one item per detail or photo, or the reviewer's message on its own
		/// when the review names no detail.
		/// </summary>
		/// <param name="Review">The review.</param>
		private void ApplyNeedsChanges(ApplicationReview Review)
		{
			KycNeedsChangesList List = KycNeedsChanges.Build(
				Review,
				this.FindDetailLabel,
				Mapping => this.process?.IsMappingEditable(Mapping) == true,
				Reason => ServiceRef.Localizer[nameof(AppResources.KycQuotedReason), false, Reason]);

			this.InvalidatedItems.Clear();
			this.ReviewIssues.Clear();
			foreach (KycReviewIssueItem Item in List.Items)
			{
				this.InvalidatedItems.Add(Item.Title);
				this.ReviewIssues.Add(Item);
			}

			this.NeedsChangesMessage = List.ShowsMessageOnly ? List.Message : null;
		}

		/// <summary>
		/// Finds the name the summary or the form uses for a detail.
		/// </summary>
		/// <param name="Mapping">The detail's mapping, such as <c>ADDR</c>, <c>BDATE</c> or a photo's tag.</param>
		/// <returns>The name, or null when neither the summary nor the form has the detail.</returns>
		private string? FindDetailLabel(string Mapping)
		{
			string? FromSummary = this.FindLabelByMapping(Mapping);
			if (!string.IsNullOrWhiteSpace(FromSummary))
				return FromSummary;

			if (this.process is null)
				return null;

			foreach (KycPage Page in this.process.Pages)
			{
				IEnumerable<ObservableKycField> Fields = Page.AllFields.Concat(Page.AllSections.SelectMany(Section => Section.AllFields));
				ObservableKycField? Field = Fields.FirstOrDefault(Candidate => FieldMatches(Candidate, Mapping));
				if (Field?.Label?.Text is string Label && !string.IsNullOrWhiteSpace(Label))
					return Label;
			}

			return null;
		}

		private string? FindLabelByMapping(string mappingKey)
		{
			foreach ((DisplayQuad Item, bool PreferValue) entry in this.IterateSummaryItems())
			{
				if (!string.IsNullOrWhiteSpace(entry.Item.Mapping) && entry.Item.Mapping.Equals(mappingKey, StringComparison.OrdinalIgnoreCase))
					return this.GetDisplayLabel(entry.Item, entry.PreferValue);
			}

			return null;
		}

		private IEnumerable<(DisplayQuad Item, bool PreferValue)> IterateSummaryItems()
		{
			IEnumerable<(ObservableCollection<DisplayQuad>? Collection, bool PreferValue)> collections = new (ObservableCollection<DisplayQuad>?, bool)[]
			{
				(this.PersonalInformationSummary, false),
				(this.AddressInformationSummary, false),
				(this.AttachmentInformationSummary, true),
				(this.CompanyInformationSummary, false),
				(this.CompanyAddressSummary, false),
				(this.CompanyRepresentativeSummary, false)
			};

			foreach ((ObservableCollection<DisplayQuad>? Collection, bool PreferValue) entry in collections)
			{
				if (entry.Collection is null)
					continue;

				foreach (DisplayQuad item in entry.Collection)
					yield return (item, entry.PreferValue);
			}
		}

		private string GetDisplayLabel(DisplayQuad item, bool preferValue)
		{
			if (item is null)
				return string.Empty;

			if (preferValue && !string.IsNullOrWhiteSpace(item.Value))
				return item.Value;

			if (!string.IsNullOrWhiteSpace(item.Label))
				return item.Label;

			return item.Value ?? string.Empty;
		}
	}
}
