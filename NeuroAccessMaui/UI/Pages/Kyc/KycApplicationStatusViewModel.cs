using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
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
	/// reviewer's message on its own (<see cref="KycNeedsChanges"/>).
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
		private KycReference? reference;
		private KycApplicationStatus? status;
		private ServiceProviderWithLegalId[]? suggestedReviewers;
		private int loadVersion;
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

			// Coming back from the form, the application may have been changed or sent again.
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
		/// Withdraws the application, after the user confirms and enters the PIN.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task WithdrawAsync()
		{
			LegalIdentity? Application = KycApplicationWithdrawal.SentApplicationOf(this.reference);
			if (!this.CanWithdraw || Application is null)
				return;

			if (await KycApplicationWithdrawal.WithdrawAsync(this.reference, Application, true))
				await this.LoadAsync(true);
		}

		/// <summary>
		/// Sends a request to confirm the user's details to someone with a digital ID. The request is signed with the user's
		/// keys, so the user confirms it once with the PIN first.
		/// </summary>
		/// <param name="ReviewerId">The legal ID of the person or service asked.</param>
		/// <param name="ReviewerName">Their name, if known, for the PIN line and the confirmation.</param>
		/// <param name="BeforeSending">Runs after the PIN and before the request is sent, such as choosing the reviewing
		/// service. The request is not sent when it returns false.</param>
		private async Task SendPeerReviewRequestAsync(string? ReviewerId, string? ReviewerName, Func<Task<bool>>? BeforeSending)
		{
			LegalIdentity? ToReview = KycApplicationWithdrawal.SentApplicationOf(this.reference);
			if (ToReview is null || string.IsNullOrEmpty(ReviewerId))
				return;

			bool Named = !string.IsNullOrWhiteSpace(ReviewerName);
			string Details = Named
				? ServiceRef.Localizer[nameof(AppResources.KycAskPeerPinDetails), ReviewerName!]
				: ServiceRef.Localizer[nameof(AppResources.KycAskPeerPinDetailsUnnamed)];

			if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.RequestPeerReview, true, Details))
				return;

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
		/// Opens the form of the application, at a detail when one is given.
		/// </summary>
		/// <param name="Mapping">The mapping of the detail to open, or null to open the form where it resumes.</param>
		private async Task OpenFormAsync(string? Mapping)
		{
			if (this.reference is null)
			{
				await this.ReturnToApplicationsAsync();
				return;
			}

			KycProcessNavigationArgs Args = new KycProcessNavigationArgs(this.reference)
			{
				OpenMapping = Mapping
			};

			await ServiceRef.NavigationService.GoToAsync(nameof(KycProcessPage), Args);
		}

		private async Task OpenApprovedIdentityAsync()
		{
			LegalIdentity? Identity = ServiceRef.TagProfile.LegalIdentity;
			if (Identity?.State == IdentityState.Approved)
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage), new ViewIdentityNavigationArgs(Identity));
				return;
			}

			string? ActiveIdentityId = this.status?.ActiveIdentityId ?? this.reference?.GetActiveApplicationIdentityId();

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
			await MainThread.InvokeOnMainThreadAsync(async () =>
			{
				if (this.reference is not null && this.reference.MatchesIdentityId(E.Identity.Id))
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
		/// Loads the application status from the KYC reference and the profile identities.
		/// </summary>
		/// <param name="ReloadReference">Whether to read the latest saved copy of the reference, so updates received while the
		/// page was open are shown.</param>
		/// <returns>A task representing the asynchronous operation.</returns>
		private async Task LoadAsync(bool ReloadReference)
		{
			int Version = ++this.loadVersion;
			this.SetIsBusy(true);
			try
			{
				IdentityApplicationGateDecision? Decision = null;
				this.reference ??= this.navigationArguments?.Reference;

				if (ReloadReference && this.reference is not null)
					this.reference = await this.ReloadReferenceAsync(this.reference);

				if (this.reference is null)
				{
					Decision = await ServiceRef.IdentityApplicationGateService.EvaluateAsync();
					this.reference = Decision.Reference;
				}

				this.status = KycApplicationStatusResolver.Resolve(
					this.reference,
					ServiceRef.TagProfile.LegalIdentity,
					ServiceRef.TagProfile.IdentityApplication);

				IdCardApplicationStatus ApplicationStatus = IdCardStateMapper.StatusFromName(this.status.Kind.ToString());
				KycStatusState State = Decision?.Route == IdentityApplicationRoute.ShowApprovedIdentity
					? KycStatusState.Approved
					: KycStatusRules.StateOf(ApplicationStatus, this.reference?.ApplicationReview, ServiceRef.TagProfile.NrReviews);

				KycNeedsChangesList NeedsChanges = State is KycStatusState.NeedsChanges or KycStatusState.NotApproved
					? await this.BuildNeedsChangesAsync()
					: KycNeedsChangesList.Empty;

				if (Version != this.loadVersion)
					return;

				this.IsError = false;
				this.ApplyState(State, ApplicationStatus, NeedsChanges);

				if (KycStatusRules.ShowsPeerReview(State, true, 1) && KycApplicationWithdrawal.SentApplicationOf(this.reference) is not null)
					_ = this.LoadPeerReviewAsync(State, Version);
				else
					this.ShowPeers = false;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);

				if (Version == this.loadVersion)
					this.ApplyError();
			}
			finally
			{
				this.IsLoading = false;
				this.SetIsBusy(false);
			}
		}

		private async Task<KycReference> ReloadReferenceAsync(KycReference Current)
		{
			string? IdentityId = Current.GetActiveApplicationIdentityId();
			if (string.IsNullOrWhiteSpace(IdentityId))
				return Current;

			KycReference? Latest = await ServiceRef.KycService.FindReferenceByIdentityIdAsync(IdentityId);
			if (Latest is null || !string.Equals(Latest.ObjectId, Current.ObjectId, StringComparison.Ordinal))
				return Current;

			return Latest;
		}

		/// <summary>
		/// Lists what the reviewer asked the user to change, with the names the form uses for the details.
		/// </summary>
		/// <returns>The details to change, or the reviewer's message.</returns>
		private async Task<KycNeedsChangesList> BuildNeedsChangesAsync()
		{
			ApplicationReview? Review = this.reference?.ApplicationReview;
			if (Review is null || this.reference is null)
				return KycNeedsChangesList.Empty;

			KycProcess? Process = null;
			try
			{
				Process = await this.reference.GetProcess(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			return KycNeedsChanges.Build(
				Review,
				Mapping => Process is null ? null : FindFieldLabel(Process, Mapping),
				Mapping => Process?.IsMappingEditable(Mapping) == true,
				Quote);
		}

		/// <summary>
		/// Finds the label the form uses for a detail.
		/// </summary>
		/// <param name="Process">The form.</param>
		/// <param name="Mapping">The mapping of the detail. A birth date stands for its three parts.</param>
		/// <returns>The label, or null when the form has no such detail.</returns>
		private static string? FindFieldLabel(KycProcess Process, string Mapping)
		{
			bool IsBirthDate = string.Equals(Mapping, KycNeedsChanges.BirthDateMapping, StringComparison.OrdinalIgnoreCase);

			foreach (KycPage Page in Process.Pages)
			{
				IEnumerable<ObservableKycField> Fields = Page.AllFields.Concat(Page.AllSections.SelectMany(Section => Section.AllFields));
				foreach (ObservableKycField Field in Fields)
				{
					bool Matches = Field.Mappings.Any(Map =>
						string.Equals(Map.Key, Mapping, StringComparison.OrdinalIgnoreCase) ||
						(IsBirthDate && KycNeedsChanges.NormalizeClaim(Map.Key) == KycNeedsChanges.BirthDateMapping));

					if (Matches && !string.IsNullOrWhiteSpace(Field.Label?.Text))
						return Field.Label.Text;
				}
			}

			return null;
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
		/// Shows a state: the chip, the heading, the timeline, what to change, and the actions.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <param name="ApplicationStatus">The application's status, which decides if it can be withdrawn.</param>
		/// <param name="NeedsChanges">What the reviewer asked the user to change, if anything.</param>
		private void ApplyState(KycStatusState State, IdCardApplicationStatus ApplicationStatus, KycNeedsChangesList NeedsChanges)
		{
			this.StateKey = KycStatusRules.KeyOf(State);
			this.ChipTint = KycStatusRules.TintOf(State);
			this.PrimaryAction = KycStatusRules.ActionOf(State);
			this.CanWithdraw = KycStatusRules.CanWithdraw(ApplicationStatus, KycApplicationWithdrawal.SentApplicationOf(this.reference) is not null);

			(string Chip, string Title, string Description) = this.TextsOf(State, NeedsChanges);
			this.ChipText = Chip;
			this.TitleText = Title;
			this.DescriptionText = Description;
			this.PrimaryActionText = this.ActionTextOf(State);

			this.Issues.Clear();
			foreach (KycReviewIssueItem Item in NeedsChanges.Items)
				this.Issues.Add(WithAction(Item));
			this.HasIssues = this.Issues.Count > 0;
			this.MessageText = NeedsChanges.ShowsMessageOnly && NeedsChanges.Message is not null ? Quote(NeedsChanges.Message) : null;

			this.BuildTimeline(State);
		}

		/// <summary>
		/// Shows that the status could not be read, with a way to try again, and nothing that depends on the status.
		/// </summary>
		private void ApplyError()
		{
			this.IsError = true;
			this.StateKey = KycStatusRules.KeyOf(KycStatusState.LoadFailed);
			this.ChipTint = KycStatusRules.TintOf(KycStatusState.LoadFailed);
			this.PrimaryAction = KycStatusRules.ActionOf(KycStatusState.LoadFailed);
			this.ChipText = string.Empty;
			this.TitleText = L(nameof(AppResources.KycStatusErrorTitle));
			this.DescriptionText = L(nameof(AppResources.KycStatusErrorBody));
			this.PrimaryActionText = L(nameof(AppResources.TryAgain));
			this.CanWithdraw = false;
			this.ShowPeers = false;
			this.ShowTimeline = false;
			this.HasIssues = false;
			this.MessageText = null;
			this.Issues.Clear();
			this.StatusRows.Clear();
		}

		/// <summary>
		/// Gets the chip, the heading and the line under it for a state. They follow the ID card on Home.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <param name="NeedsChanges">What the reviewer asked the user to change, if anything.</param>
		/// <returns>The texts.</returns>
		private (string Chip, string Title, string Description) TextsOf(KycStatusState State, KycNeedsChangesList NeedsChanges)
		{
			switch (State)
			{
				case KycStatusState.NotSent:
					return (L(nameof(AppResources.IdCardChipNotSent)), L(nameof(AppResources.IdCardNotSentTitle)), L(nameof(AppResources.IdCardNotSentBody)));

				case KycStatusState.WaitingForPeople:
					int Confirmed = ServiceRef.TagProfile.NrReviews;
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
		/// Gets when the application was sent, in local time, from the application the profile holds.
		/// </summary>
		/// <returns>The time, or an empty string when it is not known.</returns>
		private string SentText()
		{
			LegalIdentity? Application = ServiceRef.TagProfile.IdentityApplication;
			string? ActiveIdentityId = this.status?.ActiveIdentityId;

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
		/// <param name="Version">The load that asked, so an answer that comes after a newer load is dropped.</param>
		private async Task LoadPeerReviewAsync(KycStatusState State, int Version)
		{
			try
			{
				IdApplicationAttributesEventArgs Attributes = await ServiceRef.XmppService.GetIdApplicationAttributes();
				int Needed = Attributes.NrReviewers;
				int Confirmed = ServiceRef.TagProfile.NrReviews;
				bool Show = KycStatusRules.ShowsPeerReview(State, Attributes.PeerReview, Needed);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (Version != this.loadVersion)
						return;

					this.ShowPeers = Show && KycApplicationWithdrawal.SentApplicationOf(this.reference) is not null;
					this.PeersCountText = ServiceRef.Localizer[nameof(AppResources.KycPeersCount), Math.Min(Confirmed, Needed), Needed];
					this.PeersDescription = Needed == 1
						? L(nameof(AppResources.KycPeersDescriptionOne))
						: ServiceRef.Localizer[nameof(AppResources.KycPeersDescription), Needed];
				});

				if (Show && Version == this.loadVersion)
					await this.LoadSuggestedReviewersAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (Version == this.loadVersion)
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
