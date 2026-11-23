using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Data;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Kyc;
using NeuroAccessMaui.Services.Tag;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Photos;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Applications.Applications;
using NeuroAccessMaui.UI.Pages.Contacts.Chat;
using NeuroAccessMaui.UI.Pages.Identity.ShowId;
using NeuroAccessMaui.UI.Pages.Main.Home;
using NeuroAccessMaui.UI.Popups.Image;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Contracts;
using Waher.Persistence;
using Waher.Security;
using Contact = NeuroAccessMaui.Services.Contacts.Contact;

namespace NeuroAccessMaui.UI.Pages.Identity.ViewIdentity
{
	/// <summary>
	/// View model for the ID page. For the user's own ID it is "Your ID": the ID card in the words Home uses, with Show my ID
	/// and Share, what the ID holds, and the actions on the ID. For someone else's ID, such as one opened from a request, it
	/// names the person, shows what their ID holds, and offers to message them and to add or remove them as a contact.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The user's own ID takes its state, and whether it is a Personal ID or the basic ID, from <see cref="IIdCardService"/>.
	/// The decisions about whose ID it is and what the page offers are made by <see cref="IdentityViewRules"/>. Showing,
	/// sharing and sending the user's ID go through <see cref="OwnIdActions.ShareAsync"/>, and the actions on it through
	/// <see cref="OwnIdActions"/>, as on Profile.
	/// </para>
	/// <para>
	/// Any other ID, such as one sent in a chat message, is checked first with <see cref="ReceivedIdCheck"/>. An ID found
	/// authentic shows what it holds, in whatever state it is, and its state decides what the page offers. An ID found
	/// authentic only before, while the app is offline, shows as it was then, and offers nothing. An ID that can't be found
	/// authentic is an unverified ID: the page shows nothing it says, stores nothing from it, and offers nothing.
	/// </para>
	/// </remarks>
	public partial class ViewIdentityViewModel : QrXmppViewModel
	{
		/// <summary>
		/// The start of the name of a photo that is the ID's own picture.
		/// </summary>
		private const string profilePhotoPrefix = "ProfilePhoto";

		/// <summary>
		/// The key of "Issued by" under "About this ID", which keys its automation ids. It differs from the provider's key on
		/// the technical details sheet, so each id shows once.
		/// </summary>
		private const string aboutIssuedByKey = "ABOUT_ISSUED_BY";

		/// <summary>
		/// The key of "Approved" under "About this ID", which keys its automation ids.
		/// </summary>
		private const string aboutApprovedKey = "ABOUT_APPROVED";

		/// <summary>
		/// The key of the card's state for an ID the app could not check, which keys the card's automation id.
		/// </summary>
		private const string unverifiedStateKey = "unverified";

		private readonly IAuthenticationService authenticationService;
		private readonly IIdCardService idCardService;
		private readonly OwnIdActions ownIdActions;
		private readonly PhotosLoader photosLoader = new();
		private readonly ViewIdentityNavigationArgs? args;

		/// <summary>
		/// The technical details of the ID, which the technical details sheet lists.
		/// </summary>
		private IReadOnlyList<IdentityFieldItem> technicalFields = [];

		/// <summary>
		/// The ID shown.
		/// </summary>
		private LegalIdentity? identity;

		/// <summary>
		/// Counts the readings of the page, so a slow reading never replaces a newer one.
		/// </summary>
		private int loadVersion;

		/// <summary>
		/// The ID whose photos are loaded or being loaded, so they are loaded once for each ID.
		/// </summary>
		private string? photosIdentityId;

		/// <summary>
		/// The version of the ID whose details the page lists: its number, when it was last changed, and its state. The lists
		/// are built again only when this changes.
		/// </summary>
		private string? fieldsVersion;

		/// <summary>
		/// If the app is offline or could not connect, as opposed to connected or still connecting.
		/// </summary>
		private bool isOffline;

		/// <summary>
		/// If the app is still connecting.
		/// </summary>
		private bool isConnecting;

		/// <summary>
		/// The user's older IDs, newest first, which "Older IDs" lists.
		/// </summary>
		private IReadOnlyList<OlderIdItem> olderIds = [];

		/// <summary>
		/// Counts the readings of the older IDs, so a slow reading never replaces a newer one.
		/// </summary>
		private int olderIdsVersion;

		private bool isSubscribed;

		/// <summary>
		/// The ID the page was opened with, by its fingerprint, and the copy of it that was found authentic now: the ID itself,
		/// or its provider's copy. Kept so coming back to the page doesn't check the same copy again.
		/// </summary>
		private Tuple<string, LegalIdentity>? checkedIdentity;

		/// <summary>
		/// What the check of the ID shown found. The user's own ID counts as checked.
		/// </summary>
		private IdCheck shownCheck = IdCheck.Checked;

		/// <summary>
		/// Creates the view model for the ID page. The ID to show comes with the navigation arguments; without one, the page
		/// shows the user's own ID.
		/// </summary>
		public ViewIdentityViewModel()
			: base()
		{
			this.args = ServiceRef.NavigationService.PopLatestArgs<ViewIdentityNavigationArgs>();
			this.authenticationService = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
			this.idCardService = ServiceRef.Provider.GetRequiredService<IIdCardService>();
			this.ownIdActions = new OwnIdActions(this.authenticationService);

			// The user's own ID is headed "Your ID" from the start; anyone else's ID is named once it is read.
			if (this.args?.Identity is null)
				this.Heading = HeadingOf(IdentityViewer.Own, string.Empty);
		}

		#region Lifecycle

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();
			this.Subscribe();
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			this.Unsubscribe();
			this.photosLoader.CancelLoadPhotos();
			await base.OnDisposeAsync();
		}

		/// <inheritdoc/>
		public override async Task OnAppearingAsync()
		{
			await base.OnAppearingAsync();

			// Coming back from another page, the ID, its applications or the contact may have changed.
			await this.LoadAsync();
		}

		/// <inheritdoc/>
		protected override void SetConnectionStateAndText(XmppState State)
		{
			base.SetConnectionStateAndText(State);

			this.isOffline = State is XmppState.Offline or XmppState.Error;
			this.isConnecting = !this.isOffline && State != XmppState.Connected;
			this.OnPropertyChanged(nameof(this.ShowsOffline));
			this.OnPropertyChanged(nameof(this.ShowsConnecting));
			this.NotifyCommandsCanExecuteChanged();

			// An ID that could not be checked now, for example while the app was offline, is checked again once it has connected.
			if (State == XmppState.Connected && this.Viewer != IdentityViewer.Own && this.shownCheck != IdCheck.Checked)
			{
				_ = this.LoadAsync();
				return;
			}

			// The older IDs are read from the server, so they are read again once the app has connected.
			LegalIdentity? Shown = this.identity;
			if (State == XmppState.Connected && Shown is not null && this.Viewer == IdentityViewer.Own && this.OlderIdsCount == 0)
				_ = this.LoadOlderIdsAsync(Shown);
		}

		/// <inheritdoc/>
		public override void SetIsBusy(bool IsBusy)
		{
			base.SetIsBusy(IsBusy);
			this.NotifyCommandsCanExecuteChanged();
		}

		/// <summary>
		/// Tells the commands that need a connection to check again if they can run.
		/// </summary>
		private void NotifyCommandsCanExecuteChanged()
		{
			this.MoveToNewPhoneCommand.NotifyCanExecuteChanged();
			this.ReportMisusedCommand.NotifyCanExecuteChanged();
		}

		/// <summary>
		/// Starts listening for changes to the user's ID and its applications, so the page follows them while it is open.
		/// </summary>
		private void Subscribe()
		{
			if (this.isSubscribed)
				return;

			ServiceRef.TagProfile.Changed += this.TagProfile_Changed;
			ServiceRef.KycService.ApplicationReviewUpdated += this.KycService_ApplicationReviewUpdated;

			this.isSubscribed = true;
		}

		/// <summary>
		/// Stops listening for changes.
		/// </summary>
		private void Unsubscribe()
		{
			if (!this.isSubscribed)
				return;

			ServiceRef.TagProfile.Changed -= this.TagProfile_Changed;
			ServiceRef.KycService.ApplicationReviewUpdated -= this.KycService_ApplicationReviewUpdated;

			this.isSubscribed = false;
		}

		private void TagProfile_Changed(object? Sender, PropertyChangedEventArgs Args)
		{
			if (this.Viewer != IdentityViewer.Own)
				return;

			if (string.IsNullOrEmpty(Args.PropertyName) ||
				Args.PropertyName == nameof(ITagProfile.LegalIdentity) ||
				Args.PropertyName == nameof(ITagProfile.IdentityApplication) ||
				Args.PropertyName == nameof(ITagProfile.NrReviews))
			{
				_ = this.LoadAsync();
			}
		}

		private void KycService_ApplicationReviewUpdated(object? Sender, ApplicationReviewEventArgs Args)
		{
			if (this.Viewer == IdentityViewer.Own)
				_ = this.LoadAsync();
		}

		#endregion

		#region The ID

		/// <summary>
		/// The page's heading: "Your ID", "Your other ID" for another ID of the user's, or for someone else's ID, whose it is.
		/// </summary>
		[ObservableProperty]
		private string heading = string.Empty;

		/// <summary>
		/// Whose ID the page shows.
		/// </summary>
		[ObservableProperty]
		private IdentityViewer viewer = IdentityViewer.Own;

		/// <summary>
		/// If the ID is being read the first time. The page shows a spinner until it is.
		/// </summary>
		[ObservableProperty]
		private bool isLoading = true;

		/// <summary>
		/// If the app has no ID for the user, so the page says so, and offers to apply for one.
		/// </summary>
		[ObservableProperty]
		private bool hasNoId;

		/// <summary>
		/// What the card shows for the ID: its state in words, its chip, when it is valid until, and for the user's own ID,
		/// what the state means. The words are the ones Home uses.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasCard))]
		[NotifyPropertyChangedFor(nameof(StateKey))]
		[NotifyPropertyChangedFor(nameof(ShowsAbout))]
		private HomeIdCard? card;

		/// <summary>
		/// If the ID came from someone else and the app can't find it authentic, so the page shows nothing the ID says and
		/// offers nothing.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsAbout))]
		private bool isUnverified;

		/// <summary>
		/// What the notice above the actions says about the check of the ID, or null when there is nothing to say: that it may
		/// be forged, that it can't be checked now, or when it was last checked while the app is offline.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasNotice))]
		private string? notice;

		/// <summary>
		/// The icon of the notice about the check.
		/// </summary>
		[ObservableProperty]
		private Geometry? noticeIcon;

		/// <summary>
		/// What the user's own ID is called, "Personal ID" or "Basic ID", or null when the card names no ID.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasKind))]
		private string? kindText;

		/// <summary>
		/// The name at the top of the card: the person's or organization's name, or else the phone number or email address
		/// the ID holds.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasDisplayName))]
		private string? displayName;

		/// <summary>
		/// The name the picture's initials are made from, or null to show a person.
		/// </summary>
		[ObservableProperty]
		private string? personName;

		/// <summary>
		/// The stable key that picks the colour of the picture: the chat address in the ID, or the ID's number.
		/// </summary>
		[ObservableProperty]
		private string? colorKey;

		/// <summary>
		/// When the person was born, in words, or null when the ID has no date of birth.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasBornText))]
		private string? bornText;

		/// <summary>
		/// What the state of the user's own ID means and what happens next, or null.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasBody))]
		private string? body;

		/// <summary>
		/// If the card is drawn in the main colour, as an ID that can be used is.
		/// </summary>
		[ObservableProperty]
		private bool usesAccentCard;

		/// <summary>
		/// Which actions the page offers.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsOffline))]
		[NotifyPropertyChangedFor(nameof(ShowsConnecting))]
		[NotifyPropertyChangedFor(nameof(RenewCardPosition))]
		[NotifyPropertyChangedFor(nameof(MoveCardPosition))]
		[NotifyPropertyChangedFor(nameof(OlderIdsCardPosition))]
		[NotifyPropertyChangedFor(nameof(ShowsOlderIds))]
		private IdentityPageActions actions = new();

		/// <summary>
		/// How many older IDs the user has, which "Older IDs" shows.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ShowsOlderIds))]
		[NotifyPropertyChangedFor(nameof(OlderIdsCountText))]
		[NotifyPropertyChangedFor(nameof(RenewCardPosition))]
		[NotifyPropertyChangedFor(nameof(MoveCardPosition))]
		[NotifyPropertyChangedFor(nameof(OlderIdsCardPosition))]
		private int olderIdsCount;

		/// <summary>
		/// The ID's picture, or null to show the initials.
		/// </summary>
		[ObservableProperty]
		private ImageSource? profilePhoto;

		/// <summary>
		/// If the ID holds photos.
		/// </summary>
		[ObservableProperty]
		private bool hasPhotos;

		/// <summary>
		/// If the ID holds personal details.
		/// </summary>
		[ObservableProperty]
		private bool hasPersonalFields;

		/// <summary>
		/// If the ID holds details about an organization.
		/// </summary>
		[ObservableProperty]
		private bool hasOrganizationFields;

		/// <summary>
		/// If the ID holds other details.
		/// </summary>
		[ObservableProperty]
		private bool hasOtherFields;

		/// <summary>
		/// If the ID says when it was issued or when it expires.
		/// </summary>
		[ObservableProperty]
		private bool hasAboutFields;

		/// <summary>
		/// The photos in the ID.
		/// </summary>
		public ObservableCollection<Photo> Photos { get; } = [];

		/// <summary>
		/// The personal details in the ID, such as the name, date of birth and address.
		/// </summary>
		public ObservableCollection<IdentityFieldItem> PersonalFields { get; } = [];

		/// <summary>
		/// The details about an organization in the ID.
		/// </summary>
		public ObservableCollection<IdentityFieldItem> OrganizationFields { get; } = [];

		/// <summary>
		/// The other details in the ID.
		/// </summary>
		public ObservableCollection<IdentityFieldItem> OtherFields { get; } = [];

		/// <summary>
		/// When the ID was issued and when it expires.
		/// </summary>
		public ObservableCollection<IdentityFieldItem> AboutFields { get; } = [];

		/// <summary>
		/// If the card shows.
		/// </summary>
		public bool HasCard => this.Card is not null;

		/// <summary>
		/// If "About this ID" shows: for an ID found authentic.
		/// </summary>
		public bool ShowsAbout => this.HasCard && !this.IsUnverified;

		/// <summary>
		/// If the notice about the check shows.
		/// </summary>
		public bool HasNotice => !string.IsNullOrEmpty(this.Notice);

		/// <summary>
		/// The stable key of the card's state, which keys the card's automation id.
		/// </summary>
		public string? StateKey => this.Card?.StateKey;

		/// <summary>
		/// If the card names the ID.
		/// </summary>
		public bool HasKind => !string.IsNullOrEmpty(this.KindText);

		/// <summary>
		/// If the card shows a name.
		/// </summary>
		public bool HasDisplayName => !string.IsNullOrEmpty(this.DisplayName);

		/// <summary>
		/// If the card says when the person was born.
		/// </summary>
		public bool HasBornText => !string.IsNullOrEmpty(this.BornText);

		/// <summary>
		/// If the card says what the state means.
		/// </summary>
		public bool HasBody => !string.IsNullOrEmpty(this.Body);

		/// <summary>
		/// If the notice shows that the actions on the ID need a connection, while the app is offline.
		/// </summary>
		public bool ShowsOffline => this.isOffline && this.Actions.HasOwnActions;

		/// <summary>
		/// If the notice shows that the actions on the ID wait for the app to connect, while it is still connecting.
		/// </summary>
		public bool ShowsConnecting => this.isConnecting && this.Actions.HasOwnActions;

		/// <summary>
		/// If "Older IDs" shows: on the user's own ID, when the user has older IDs.
		/// </summary>
		public bool ShowsOlderIds => this.Actions.ShowsRenew && this.OlderIdsCount > 0;

		/// <summary>
		/// How many older IDs the user has, in figures.
		/// </summary>
		public string OlderIdsCountText => this.OlderIdsCount.ToString(CultureInfo.CurrentCulture);

		/// <summary>
		/// If the actions that need a connection can run.
		/// </summary>
		public bool CanUseConnection => !this.IsBusy && this.IsConnected;

		/// <summary>
		/// Where "Renew or change details" sits in its card.
		/// </summary>
		public ListCardPosition RenewCardPosition => PositionOf(false, this.Actions.ShowsMove || this.ShowsOlderIds);

		/// <summary>
		/// Where "Move to a new phone" sits in its card.
		/// </summary>
		public ListCardPosition MoveCardPosition => PositionOf(this.Actions.ShowsRenew, this.ShowsOlderIds);

		/// <summary>
		/// Where "Older IDs" sits in its card.
		/// </summary>
		public ListCardPosition OlderIdsCardPosition => PositionOf(this.Actions.ShowsRenew || this.Actions.ShowsMove, false);

		/// <summary>
		/// Reads the ID to show, and for the user's own ID the ID card, and shows them.
		/// </summary>
		private async Task LoadAsync()
		{
			int Version = Interlocked.Increment(ref this.loadVersion);

			try
			{
				LegalIdentity? Own = ServiceRef.TagProfile.LegalIdentity;
				LegalIdentity? Shown = this.args?.Identity;
				IdentityViewer Viewer = ViewerOf(Shown, Own);
				IdCheck Check = IdCheck.Checked;
				DateTime LastCheckedUtc = DateTime.MinValue;

				// The user's own ID is shown as the app has it now, which can be newer than the one the page was opened with.
				if (Viewer == IdentityViewer.Own)
					Shown = Own ?? Shown;
				else if (Shown is not null)
				{
					// Any other ID, such as one in a chat message, is shown only as the app could check it.
					(Shown, Check, LastCheckedUtc) = await this.CheckAsync(Shown);
					Viewer = ViewerOf(Shown, Own);

					if (Viewer == IdentityViewer.Own)
					{
						Shown = Own ?? Shown;
						Check = IdCheck.Checked;
					}
				}

				if (Shown is null)
				{
					await MainThread.InvokeOnMainThreadAsync(() =>
					{
						if (Version != Volatile.Read(ref this.loadVersion))
							return;

						// The page is "Your ID" without an ID: it says so once, and offers to apply for one.
						this.identity = null;
						this.Viewer = IdentityViewer.Own;
						this.shownCheck = IdCheck.Checked;
						this.IsUnverified = false;
						this.Notice = null;
						this.Heading = HeadingOf(IdentityViewer.Own, string.Empty);
						this.Card = null;
						this.Actions = new IdentityPageActions();
						this.fieldsVersion = null;
						this.HasPersonalFields = false;
						this.HasOrganizationFields = false;
						this.HasOtherFields = false;
						this.HasAboutFields = false;
						this.HasPhotos = false;
						this.photosIdentityId = null;
						this.HasNoId = true;
						this.IsLoading = false;
					});
					return;
				}

				// Only an ID checked now is looked up among the contacts, and only one that is also valid now is stored on a contact.
				// One that can't be found authentic shows nothing.
				bool ShowsDetails = IdentityViewRules.ShowsDetails(Viewer, Check);
				IdCard? OwnCard = Viewer == IdentityViewer.Own ? await this.ReadIdCardAsync() : null;
				bool IsContact = Viewer == IdentityViewer.Other && Check == IdCheck.Checked &&
					await UpdateContactAsync(Shown, IdCheckRules.MayStore(Check, ReceivedIdCheck.IsCurrent(Shown)));
				string ShownVersion = FieldsVersionOf(Shown);
				IdentitySummaryFormatter.IdentityGroupsResult? Groups = !ShowsDetails || ShownVersion == this.fieldsVersion
					? null
					: IdentitySummaryFormatter.BuildIdentityGroups(Shown);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (Version != Volatile.Read(ref this.loadVersion))
						return;

					this.identity = Shown;
					this.Viewer = Viewer;
					this.HasNoId = false;
					this.ShowIdentity(Shown, Viewer, OwnCard, IsContact, Check, LastCheckedUtc);

					if (!ShowsDetails)
						this.HideContent();
					else
					{
						// Coming back to the page, the details are listed again only if the ID changed.
						if (Groups is not null)
						{
							this.ShowFields(Shown, Groups);
							this.fieldsVersion = ShownVersion;
						}

						this.LoadPhotos(Shown);
					}

					this.IsLoading = false;
				});

				if (Viewer == IdentityViewer.Own)
					await this.LoadOlderIdsAsync(Shown);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await MainThread.InvokeOnMainThreadAsync(() => { this.IsLoading = false; });
			}
		}

		/// <summary>
		/// Checks an ID that is not the user's own before the page shows it. The user's own application is shown as the profile
		/// has it. Any other ID is checked as it is, and when that doesn't find it authentic now, its provider is asked for its
		/// copy, which it gives the user's own older IDs and IDs the user may see. The copy found authentic is kept for the
		/// fingerprint of the ID the page was opened with, and is checked again each time, so an ID shown while the app is
		/// offline never shows as checked now.
		/// </summary>
		/// <param name="Identity">The ID the page was opened with.</param>
		/// <returns>The copy to show, what the check found, and when the copy was last found authentic.</returns>
		private async Task<(LegalIdentity Shown, IdCheck Check, DateTime LastCheckedUtc)> CheckAsync(LegalIdentity Identity)
		{
			LegalIdentity? Application = ServiceRef.TagProfile.IdentityApplication;
			if (Application is not null && string.Equals(Application.Id, Identity.Id, StringComparison.OrdinalIgnoreCase))
				return (Application, IdCheck.Checked, DateTime.UtcNow);

			string Fingerprint = ReceivedIdCheck.FingerprintOf(Identity);
			Tuple<string, LegalIdentity>? Kept = this.checkedIdentity;
			LegalIdentity Shown = Kept is not null && Kept.Item1 == Fingerprint ? Kept.Item2 : Identity;

			(IdCheck Check, DateTime LastCheckedUtc) = await ReceivedIdCheck.CheckAsync(Shown);

			if (Check != IdCheck.Checked)
			{
				LegalIdentity? ProviderCopy = await ReceivedIdCheck.FromProviderAsync(Identity.Id);
				if (ProviderCopy is not null)
				{
					Shown = ProviderCopy;
					Check = IdCheck.Checked;
					LastCheckedUtc = DateTime.UtcNow;
				}
			}

			if (Check == IdCheck.Checked)
				this.checkedIdentity = new Tuple<string, LegalIdentity>(Fingerprint, Shown);

			return (Shown, Check, LastCheckedUtc);
		}

		/// <summary>
		/// Reads the user's ID card. A card that can't be read leaves the page to show the state from the ID alone.
		/// </summary>
		/// <returns>The card, or null if it could not be read.</returns>
		private async Task<IdCard?> ReadIdCardAsync()
		{
			try
			{
				return await this.idCardService.GetAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return null;
			}
		}

		/// <summary>
		/// Shows the card for an ID: its name and state, and which actions the page offers.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <param name="Viewer">Whose ID it is.</param>
		/// <param name="OwnCard">The user's ID card, for the user's own ID, if it could be read.</param>
		/// <param name="IsContact">If the person whose ID it is, is a contact.</param>
		/// <param name="Check">What the check of an ID that is not the user's own found. One that can't be found authentic is
		/// shown as an unverified ID, without anything it says.</param>
		/// <param name="LastCheckedUtc">When the ID was last found authentic, for an ID found authentic only before.</param>
		private void ShowIdentity(LegalIdentity Identity, IdentityViewer Viewer, IdCard? OwnCard, bool IsContact, IdCheck Check,
			DateTime LastCheckedUtc)
		{
			bool ShowsDetails = IdentityViewRules.ShowsDetails(Viewer, Check);
			IdCardIdentityStatus Status = OwnIdActions.StatusOf(Identity);
			string? FullName = IdentityViewRules.ShownName(OwnCard is null ? FullNameOf(Identity) : OwnCard.FullName, ShowsDetails);
			string? OrgName = IdentityViewRules.ShownName(Identity[Constants.XmppProperties.OrgName], ShowsDetails);

			// As on the ID card, an approved ID is verified only when it has a name; an organization's name counts.
			bool HasName = FullName is not null || !string.IsNullOrWhiteSpace(OrgName);
			IdCard Card = OwnCard ?? CardOf(Identity, Status, Viewer, FullName, HasName);
			HomeIdCard Shown = HomeIdCard.From(Card);
			string? FriendlyName = IdentityViewRules.ShownName(ContactInfo.GetFriendlyName(Identity), ShowsDetails);
			string Address = Identity.GetJid();

			if (!ShowsDetails)
				Shown = UnverifiedCardOf(Shown);
			else if (IdentityViewRules.ShowsLastChecked(Card.State, Check))
				Shown = LastCheckedCardOf(Shown, LastCheckedUtc);

			this.shownCheck = Viewer == IdentityViewer.Own ? IdCheck.Checked : Check;
			this.Card = Shown;
			this.IsUnverified = !ShowsDetails;
			this.ShowNotice(Viewer == IdentityViewer.Own ? IdCheck.Checked : Check, LastCheckedUtc);
			this.UsesAccentCard = IdentityViewRules.UsesAccentCard(Card.State, this.shownCheck);
			this.KindText = KindTextOf(IdentityViewRules.KindOf(Viewer, Card.State, Card.FullName is not null));
			this.Body = Viewer == IdentityViewer.Own ? Shown.Body : null;
			this.PersonName = IdentityViewRules.PersonNameOf(FullName, FriendlyName, Identity.Id);
			this.DisplayName = ShowsDetails
				? IdentityViewRules.DisplayNameOf(FullName, FriendlyName, Identity.Id,
					Identity[Constants.XmppProperties.Phone], Identity[Constants.XmppProperties.EMail])
				: null;
			this.ColorKey = !ShowsDetails || string.IsNullOrEmpty(Address) ? Identity.Id : Address;
			this.BornText = ShowsDetails ? BornTextOf(Identity) : null;
			this.Heading = HeadingOf(Viewer, this.DisplayName ?? Identity.Id, this.shownCheck);
			this.Actions = IdentityViewRules.ActionsFor(Viewer, Status, Card.CanShowId, !string.IsNullOrEmpty(Address), IsContact,
				this.shownCheck, IdentityViewRules.IsCurrent(Card.State));

			// The page links to the ID, for example when an NFC tag is programmed while it is open. An ID that isn't checked
			// now is not passed on that way.
			if (this.shownCheck == IdCheck.Checked)
				this.GenerateQrCode(Constants.UriSchemes.CreateIdUri(Identity.Id));
			else
				this.RemoveQrCode();
		}

		/// <summary>
		/// Shows what the notice says about the check of the ID: that it may be forged, that it can't be checked now, or, while
		/// the app is offline, when it was last checked. Nothing for an ID checked now.
		/// </summary>
		/// <param name="Check">What the check found.</param>
		/// <param name="LastCheckedUtc">When the ID was last found authentic.</param>
		private void ShowNotice(IdCheck Check, DateTime LastCheckedUtc)
		{
			switch (Check)
			{
				case IdCheck.NotAuthentic:
					this.Notice = ServiceRef.Localizer[nameof(AppResources.IdUnverifiedBody)].Value;
					this.NoticeIcon = KitIcons.Warning;
					break;

				case IdCheck.CouldNotCheck:
					this.Notice = ServiceRef.Localizer[nameof(AppResources.IdNotCheckedBody)].Value;
					this.NoticeIcon = KitIcons.Offline;
					break;

				case IdCheck.CheckedEarlier:
					this.Notice = ServiceRef.Localizer[nameof(AppResources.IdCheckedEarlierBody), DateText(LastCheckedUtc)].Value;
					this.NoticeIcon = KitIcons.Offline;
					break;

				default:
					this.Notice = null;
					this.NoticeIcon = null;
					break;
			}
		}

		/// <summary>
		/// Hides what an ID holds, its photos and its technical details, for an ID the app could not check.
		/// </summary>
		private void HideContent()
		{
			this.PersonalFields.Clear();
			this.OrganizationFields.Clear();
			this.OtherFields.Clear();
			this.AboutFields.Clear();
			this.HasPersonalFields = false;
			this.HasOrganizationFields = false;
			this.HasOtherFields = false;
			this.HasAboutFields = false;
			this.technicalFields = [];
			this.fieldsVersion = null;

			this.photosIdentityId = null;
			this.Photos.Clear();
			this.HasPhotos = false;
			this.ProfilePhoto = null;
		}

		/// <summary>
		/// Shows what the ID holds, in the order of the page: personal details, an organization, other details, and who issued
		/// the ID and when it was approved. The technical details are kept for their sheet.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <param name="Groups">The ID's details, grouped.</param>
		private void ShowFields(LegalIdentity Identity, IdentitySummaryFormatter.IdentityGroupsResult Groups)
		{
			// An ID for a service, which names a domain, has no person to describe.
			bool IsForDomain = !string.IsNullOrEmpty(Identity.GetDomain());

			Fill(this.PersonalFields, IsForDomain ? [] : Groups.Personal);
			Fill(this.OrganizationFields, Groups.Organization);
			Fill(this.OtherFields, Groups.Other);
			this.AboutFields.Clear();
			foreach (IdentityFieldItem Item in AboutItemsOf(Identity))
				this.AboutFields.Add(Item);

			this.HasPersonalFields = this.PersonalFields.Count > 0;
			this.HasOrganizationFields = this.OrganizationFields.Count > 0;
			this.HasOtherFields = this.OtherFields.Count > 0;
			this.HasAboutFields = this.AboutFields.Count > 0;

			this.technicalFields = ItemsOf(Groups.Technical.Where(Field => IsTechnicalField(Field.Key)));
		}

		/// <summary>
		/// Gets the version of an ID whose details the page lists: its number, when it was last changed, and its state.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>The version, as text.</returns>
		private static string FieldsVersionOf(LegalIdentity Identity)
		{
			return Identity.Id + "|" + Identity.Updated.Ticks.ToString(CultureInfo.InvariantCulture) + "|" + Identity.State.ToString();
		}

		/// <summary>
		/// Loads the photos in an ID, once for each ID.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		private void LoadPhotos(LegalIdentity Identity)
		{
			if (Identity.Id == this.photosIdentityId)
				return;

			this.photosIdentityId = Identity.Id;
			_ = this.LoadPhotosAsync(Identity);
		}

		/// <summary>
		/// Loads the photos in an ID, and shows them and the ID's picture.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		private async Task LoadPhotosAsync(LegalIdentity Identity)
		{
			try
			{
				List<Photo> Loaded = [];

				foreach (Attachment Attachment in Identity.Attachments ?? [])
				{
					if (!IsPhoto(Attachment))
						continue;

					// The loader checks the ID, where the photo is, and that the photo is the ID's own.
					(byte[]? Binary, string _, int Rotation) = await this.photosLoader.LoadOnePhoto(Identity, Attachment,
						SignWith.LatestApprovedIdOrCurrentKeys);
					if (Binary is not null)
						Loaded.Add(new Photo(Binary, Rotation, Attachment));
				}

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (Identity.Id != this.photosIdentityId)
						return;

					this.Photos.Clear();
					foreach (Photo Photo in Loaded)
						this.Photos.Add(Photo);

					this.HasPhotos = this.Photos.Count > 0;
					this.ProfilePhoto = ProfilePhotoOf(Loaded);
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Reads the user's older IDs from the server, for "Older IDs": those made before the ID the app uses for the user, but
		/// not the application that waits for approval. Without a connection, or when they can't be read, the row stays hidden.
		/// </summary>
		/// <param name="Own">The ID the app uses for the user, which is not an older one.</param>
		private async Task LoadOlderIdsAsync(LegalIdentity Own)
		{
			int Version = Interlocked.Increment(ref this.olderIdsVersion);

			try
			{
				if (!ServiceRef.XmppService.IsOnline)
					return;

				LegalIdentity[] All = await ServiceRef.XmppService.GetLegalIdentities();
				List<OlderIdItem> Items = [];

				string? ApplicationId = ServiceRef.TagProfile.IdentityApplication?.Id;

				string? Address = OwnAddress();

				foreach (LegalIdentity Older in All.Where(Item => IdentityViewRules.IsOlderId(Item.Id, Item.Created, Own.Id, Own.Created, ApplicationId))
					.OrderByDescending(Item => Item.Created))
				{
					// The list comes in an answer that Waher matches by its number alone, so an ID is listed only when it checks out
					// now and holds the user's own address. A check that passes is recorded, so the ID shows as checked before when
					// it is opened while offline; one that doesn't pass is neither listed nor recorded.
					(IdCheck Check, DateTime _) = await ReceivedIdCheck.CheckAsync(Older);

					if (IdCheckRules.ListsAsOlderId(Check, Older.GetJid(), Address))
						Items.Add(OlderItemOf(Older));
				}

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					if (Version != Volatile.Read(ref this.olderIdsVersion))
						return;

					this.olderIds = Items;
					this.OlderIdsCount = Items.Count;
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Keeps the contact of the person whose ID it is up to date with a newer approved ID, and checks if they are a
		/// contact.
		/// </summary>
		/// <param name="Identity">Their ID.</param>
		/// <param name="MayStore">If the ID may be stored on the contact, from <see cref="IdCheckRules.MayStore"/>: checked now
		/// and valid now. Otherwise the contact is only looked up.</param>
		/// <returns>If they are a contact.</returns>
		private static async Task<bool> UpdateContactAsync(LegalIdentity Identity, bool MayStore)
		{
			string Address = Identity.GetJid();
			if (string.IsNullOrEmpty(Address))
				return false;

			try
			{
				ContactInfo? Info = await ContactInfo.FindByBareJid(Address);
				if (MayStore && Info is not null &&
					(Info.LegalIdentity is null ||
					(Info.LegalId != Identity.Id &&
					Info.LegalIdentity.Created < Identity.Created &&
					Identity.State == IdentityState.Approved)))
				{
					Info.LegalId = Identity.Id;
					Info.LegalIdentity = Identity;
					Info.FriendlyName = ContactInfo.GetFriendlyName(Identity);

					await Database.Update(Info);
					await Database.Provider.Flush();
				}

				// The contact card is what makes someone a contact. A newer approved ID refreshes it.
				Contact? Card = await ContactStore.FindAsync(Address, Identity.Id);
				if (MayStore && Card is not null && Identity.State == IdentityState.Approved &&
					(Card.LegalIdentity is null || Card.LegalIdentity.Created < Identity.Created))
				{
					await ContactStore.AddOrUpdateAsync(Address, Identity, null);
				}

				return Card is not null;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return false;
			}
		}

		#endregion

		#region Commands

		/// <summary>
		/// Opens Show my ID, the code of the user's ID for someone else to scan, after the user has confirmed who they are.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ShowMyIdAsync()
		{
			if (this.Viewer != IdentityViewer.Own || !this.Actions.ShowsShowId)
				return;

			try
			{
				await OwnIdActions.ShowMyIdAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Opens the sheet that shares the code of the user's ID. It lists what the other person gets, and its actions ask the
		/// user to confirm who they are, once the user has seen that.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ShareAsync()
		{
			LegalIdentity? Identity = this.identity;
			if (Identity is null || this.Viewer != IdentityViewer.Own || !this.Actions.ShowsShowId)
				return;

			try
			{
				await ShareIdSheet.ShowAsync(Identity);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Opens the user's ID applications, where the ID is renewed or its details changed.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private static async Task RenewAsync()
		{
			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(ApplicationsPage));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Moves the user's ID to a new phone, after asking.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanUseConnection))]
		private Task MoveToNewPhoneAsync()
		{
			return this.ownIdActions.MoveToNewPhoneAsync(this.SetIsBusy);
		}

		/// <summary>
		/// Reports the user's ID as misused, after asking.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanUseConnection))]
		private Task ReportMisusedAsync()
		{
			return this.ownIdActions.ReportMisusedAsync();
		}

		/// <summary>
		/// Opens the list of the user's older IDs.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ShowOlderIdsAsync()
		{
			if (this.olderIds.Count == 0)
				return;

			try
			{
				await OlderIdsSheet.ShowAsync(this.olderIds);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Copies a detail of the ID, when it is tapped, and says so.
		/// </summary>
		/// <param name="Field">The detail.</param>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private static async Task CopyFieldAsync(IdentityFieldItem? Field)
		{
			if (Field is null || string.IsNullOrEmpty(Field.Value))
				return;

			try
			{
				await Clipboard.Default.SetTextAsync(Field.Value);
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.ContactCopied)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Opens the sheet with the ID's technical details, such as its number and chat address, each of which can be copied.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ShowTechnicalAsync()
		{
			if (this.IsUnverified)
				return;

			try
			{
				await IdTechnicalSheet.ShowAsync(this.technicalFields);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Shows a photo in the ID, large.
		/// </summary>
		/// <param name="Attachment">The photo's attachment.</param>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenPhotoAsync(Attachment? Attachment)
		{
			LegalIdentity? Identity = this.identity;
			if (Attachment is null || Identity is null || this.IsUnverified)
				return;

			try
			{
				ImagesPopup Popup = new()
				{
					BindingContext = new ImagesViewModel(Identity, [Attachment])
				};

				await ServiceRef.PopupService.PushAsync(Popup);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Shows the code of someone else's ID, which can be shared through the phone's share menu or its link copied, as the
		/// ID page always could. The code only lets whoever scans it ask that person for their ID, so nothing is asked of the
		/// user.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ShowTheirCodeAsync()
		{
			if (this.Viewer != IdentityViewer.Other || this.identity is null || !this.Actions.ShowsTheirCode)
				return;

			try
			{
				await this.OpenQrPopup(this.Heading);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Opens a chat with the person whose ID it is.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task MessageAsync()
		{
			LegalIdentity? Identity = this.identity;
			if (Identity is null || !this.Actions.ShowsMessage)
				return;

			string Address = Identity.GetJid();
			if (string.IsNullOrEmpty(Address))
				return;

			try
			{
				ChatNavigationArgs ChatArgs = new(Identity.Id, Address, this.DisplayName);
				await ServiceRef.NavigationService.GoToAsync(nameof(ChatPage), ChatArgs, BackMethod.Inherited, Address);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Adds the person whose ID it is as a contact, and asks them to be one, so both can chat and see when the other is
		/// online once they accept. The request carries the user's whole ID, so a sheet first lists what they get, and the
		/// user confirms who they are. Nothing is saved or sent unless the user goes on.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task AddContactAsync()
		{
			// The request carries the user's whole ID, so it goes only to the address of an ID checked now and valid now.
			LegalIdentity? Identity = this.identity;
			if (Identity is null || this.Viewer != IdentityViewer.Other || !this.Actions.ShowsAddContact)
				return;

			string BareJid = Identity.GetJid();
			if (string.IsNullOrEmpty(BareJid))
				return;

			try
			{
				string FriendlyName = ContactInfo.GetFriendlyName(Identity);

				if (!await OwnIdActions.SendContactRequestAsync(BareJid, this.DisplayName ?? FriendlyName,
					() => SaveContactAsync(Identity, BareJid, FriendlyName)))
				{
					return;
				}

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.Actions = this.Actions with { ShowsAddContact = false, ShowsRemoveContact = true };
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Saves the person whose ID it is as a contact on this phone, before the request to them is sent.
		/// </summary>
		/// <param name="Identity">Their ID.</param>
		/// <param name="BareJid">Their chat address.</param>
		/// <param name="FriendlyName">The name the app uses for them.</param>
		private static async Task SaveContactAsync(LegalIdentity Identity, string BareJid, string FriendlyName)
		{
			RosterItem? Item = ServiceRef.XmppService.GetRosterItem(BareJid);
			if (Item is null)
				ServiceRef.XmppService.AddRosterItem(new RosterItem(BareJid, FriendlyName));

			ContactInfo? Info = await ContactInfo.FindByBareJid(BareJid);
			if (Info is null)
			{
				Info = new ContactInfo()
				{
					BareJid = BareJid,
					LegalId = Identity.Id,
					LegalIdentity = Identity,
					FriendlyName = FriendlyName,
					IsThing = false
				};

				await Database.Insert(Info);
			}
			else
			{
				Info.LegalId = Identity.Id;
				Info.LegalIdentity = Identity;
				Info.FriendlyName = FriendlyName;

				await Database.Update(Info);
			}

			await ServiceRef.AttachmentCacheService.MakePermanent(Identity.Id);
			await Database.Provider.Flush();

			await ContactStore.AddOrUpdateAsync(BareJid, Identity, FriendlyName);
		}

		/// <summary>
		/// Removes the person whose ID it is from the contacts, after asking.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task RemoveContactAsync()
		{
			LegalIdentity? Identity = this.identity;
			if (Identity is null || !this.Actions.ShowsRemoveContact)
				return;

			try
			{
				if (!await ServiceRef.UiService.DisplayAlert(
					ServiceRef.Localizer[nameof(AppResources.Confirm)],
					ServiceRef.Localizer[nameof(AppResources.AreYouSureYouWantToRemoveContact)],
					ServiceRef.Localizer[nameof(AppResources.Yes)],
					ServiceRef.Localizer[nameof(AppResources.Cancel)]))
				{
					return;
				}

				string BareJid = Identity.GetJid();

				Contact? Card = await ContactStore.FindAsync(BareJid, Identity.Id);
				if (Card is not null)
					await ContactStore.DeleteAsync(Card);

				ContactInfo? Info = await ContactInfo.FindByBareJid(BareJid);
				if (Info is not null)
				{
					await Database.Delete(Info);
					await ServiceRef.AttachmentCacheService.MakeTemporary(Info.LegalId);
					await Database.Provider.Flush();
				}

				RosterItem? Item = ServiceRef.XmppService.GetRosterItem(BareJid);
				if (Item is not null)
					ServiceRef.XmppService.RemoveRosterItem(BareJid);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.Actions = this.Actions with { ShowsAddContact = true, ShowsRemoveContact = false };
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		#endregion

		#region ILinkableView

		/// <inheritdoc/>
		public override Task<string> Title => Task.FromResult(this.Heading);

		#endregion

		#region Helpers

		/// <summary>
		/// Gets the user's chat address.
		/// </summary>
		/// <returns>The address, or null if it is not known.</returns>
		private static string? OwnAddress()
		{
			string? Account = ServiceRef.TagProfile.Account;
			string? Domain = ServiceRef.TagProfile.Domain;

			return string.IsNullOrEmpty(Account) || string.IsNullOrEmpty(Domain) ? null : Account + "@" + Domain;
		}

		/// <summary>
		/// Gets whose ID the page shows.
		/// </summary>
		/// <param name="Shown">The ID shown, or null for the user's own.</param>
		/// <param name="Own">The ID the app uses for the user, if any.</param>
		/// <returns>Whose ID it is.</returns>
		private static IdentityViewer ViewerOf(LegalIdentity? Shown, LegalIdentity? Own)
		{
			return Shown is null
				? IdentityViewer.Own
				: IdentityViewRules.ViewerOf(Shown.Id, Shown.GetJid(), Own?.Id, OwnAddress());
		}

		/// <summary>
		/// Gets what the card shows for an ID the app could not check: "Unverified" on a grey chip with a warning sign, no
		/// person, and nothing the ID says, such as when it is valid until.
		/// </summary>
		/// <param name="Card">What the card would show for the ID.</param>
		/// <returns>What the card shows instead.</returns>
		private static HomeIdCard UnverifiedCardOf(HomeIdCard Card)
		{
			return Card with
			{
				StateKey = unverifiedStateKey,
				ShowsPerson = false,
				Name = null,
				AvatarTint = Tint.Grey,
				ChipText = ServiceRef.Localizer[nameof(AppResources.IdUnverifiedChip)].Value,
				ChipTint = Tint.Grey,
				ChipIcon = KitIcons.Warning,
				ValidUntilText = null,
				Title = null,
				Body = null,
				ShowsProgress = false,
				ApplicationActionText = null,
				ShowsShowId = false
			};
		}

		/// <summary>
		/// Gets what the card shows for an ID found authentic only before, while the app is offline, in a state that would read
		/// as verified: when it was last checked, on a grey chip, and never "Verified".
		/// </summary>
		/// <param name="Card">What the card would show for the ID.</param>
		/// <param name="LastCheckedUtc">When the ID was last found authentic.</param>
		/// <returns>What the card shows instead.</returns>
		private static HomeIdCard LastCheckedCardOf(HomeIdCard Card, DateTime LastCheckedUtc)
		{
			return Card with
			{
				AvatarTint = Tint.Grey,
				ChipText = ServiceRef.Localizer[nameof(AppResources.IdLastChecked), DateText(LastCheckedUtc)].Value,
				ChipTint = Tint.Grey,
				ChipIcon = KitIcons.Clock,
				ShowsShowId = false
			};
		}

		/// <summary>
		/// Works out the card for an ID that the ID card service does not describe: someone else's, another of the user's,
		/// or the user's own when its card could not be read. The user's own ID gets its state by the service's rules.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <param name="Status">The ID's state.</param>
		/// <param name="Viewer">Whose ID it is.</param>
		/// <param name="FullName">The full name in the ID, if any.</param>
		/// <param name="HasName">If the ID has a person's or an organization's name, which an approved ID needs to be shown
		/// as verified.</param>
		/// <returns>The card.</returns>
		private static IdCard CardOf(LegalIdentity Identity, IdCardIdentityStatus Status, IdentityViewer Viewer, string? FullName,
			bool HasName)
		{
			DateTime Now = DateTime.UtcNow;
			DateTime? ValidTo = Identity.To == DateTime.MinValue || Identity.To == DateTime.MaxValue
				? null
				: IdCardStateMapper.ToUtc(Identity.To);

			IdCardFacts Facts = new()
			{
				IdentityStatus = Status,
				IdentityHasName = FullName is not null,
				IdentityValidTo = ValidTo,
				Now = Now,
				LocalOffset = TimeZoneInfo.Local.GetUtcOffset(Now)
			};

			bool IsOwn = Viewer == IdentityViewer.Own;

			return new IdCard
			{
				State = IsOwn ? IdCardStateMapper.Map(Facts) : IdentityViewRules.StateOf(Status, IdCardStateMapper.IsExpired(Facts), HasName),
				Identity = Identity,
				FullName = FullName,
				ValidTo = ValidTo,
				DaysLeft = IdCardStateMapper.DaysLeft(Facts),
				CanShowId = IsOwn && IdCardStateMapper.IsUsable(Facts)
			};
		}

		/// <summary>
		/// Gets the full name in an ID: its full name, or its first, middle and last names. An ID without both a first and a
		/// last name has none, as the ID card service sees it.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>The name, or null if the ID has none.</returns>
		private static string? FullNameOf(LegalIdentity Identity)
		{
			string? FullName = Identity[Constants.XmppProperties.FullName];
			if (!string.IsNullOrWhiteSpace(FullName))
				return FullName.Trim();

			if (string.IsNullOrWhiteSpace(Identity[Constants.XmppProperties.FirstName]) ||
				string.IsNullOrWhiteSpace(Identity[Constants.XmppProperties.LastNames]))
			{
				return null;
			}

			string Name = ContactInfo.GetFullName(Identity);
			return string.IsNullOrWhiteSpace(Name) ? null : Name;
		}

		/// <summary>
		/// Gets what an ID is called on its card.
		/// </summary>
		/// <param name="Kind">What the ID is.</param>
		/// <returns>The name, or null when the card names no ID.</returns>
		private static string? KindTextOf(IdKind Kind)
		{
			return Kind switch
			{
				IdKind.PersonalId => ServiceRef.Localizer[nameof(AppResources.PersonalId)].Value,
				IdKind.BasicId => ServiceRef.Localizer[nameof(AppResources.IdCardChipBasic)].Value,
				_ => null
			};
		}

		/// <summary>
		/// Gets the page's heading.
		/// </summary>
		/// <param name="Viewer">Whose ID it is.</param>
		/// <param name="Name">The name of the person or organization the ID is for.</param>
		/// <param name="Check">What the check of the ID found. One that can't be found authentic is headed "Unverified ID".</param>
		/// <returns>The heading.</returns>
		private static string HeadingOf(IdentityViewer Viewer, string Name, IdCheck Check = IdCheck.Checked)
		{
			return IdentityViewRules.HeadingOf(Viewer, Check) switch
			{
				IdHeading.Unverified => ServiceRef.Localizer[nameof(AppResources.IdUnverifiedTitle)].Value,
				IdHeading.TheirId => ServiceRef.Localizer[nameof(AppResources.IdTheirIdTitle), Name].Value,
				IdHeading.YourOtherId => ServiceRef.Localizer[nameof(AppResources.IdYourOtherIdTitle)].Value,
				_ => ServiceRef.Localizer[nameof(AppResources.SettingsYourId)].Value
			};
		}

		/// <summary>
		/// Describes an older ID of the user's, for the list of older IDs: when it was made, and its state in the words the ID
		/// card uses.
		/// </summary>
		/// <param name="Identity">The older ID.</param>
		/// <returns>The item.</returns>
		private static OlderIdItem OlderItemOf(LegalIdentity Identity)
		{
			IdCardIdentityStatus Status = OwnIdActions.StatusOf(Identity);
			string? FullName = FullNameOf(Identity);
			bool HasName = FullName is not null || !string.IsNullOrWhiteSpace(Identity[Constants.XmppProperties.OrgName]);
			IdCard Card = CardOf(Identity, Status, IdentityViewer.OwnOther, FullName, HasName);

			string Title = Identity.Created == DateTime.MinValue || Identity.Created == DateTime.MaxValue
				? ServiceRef.Localizer[nameof(AppResources.IdOlderIdUndated)].Value
				: ServiceRef.Localizer[nameof(AppResources.IdOlderIdTitle), DateText(Identity.Created)].Value;

			return new OlderIdItem(Identity, Title, HomeIdCard.From(Card).ChipText);
		}

		/// <summary>
		/// Gets what "About this ID" says: who issued the ID, and when it was approved.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>The details, with a line above each but the first. A detail the ID does not have is left out.</returns>
		private static List<IdentityFieldItem> AboutItemsOf(LegalIdentity Identity)
		{
			List<IdentityFieldItem> Items = [];

			string? Provider = IdentityViewRules.ProviderNameOf(Identity.Provider);
			if (Provider is not null)
			{
				Items.Add(new IdentityFieldItem(aboutIssuedByKey,
					ServiceRef.Localizer[nameof(AppResources.IdIssuedBy)].Value, Provider, false));
			}

			// An approved ID was last changed when it was approved.
			if (Identity.State == IdentityState.Approved && Identity.Updated != DateTime.MinValue && Identity.Updated != DateTime.MaxValue)
			{
				Items.Add(new IdentityFieldItem(aboutApprovedKey,
					ServiceRef.Localizer[nameof(AppResources.Approved)].Value, DateText(Identity.Updated), Items.Count > 0));
			}

			return Items;
		}

		/// <summary>
		/// Writes a date as the ID card shows it, such as "19 Nov 2026", on the phone's calendar.
		/// </summary>
		/// <param name="Moment">The moment, in UTC or without a time zone, as the server sends it.</param>
		/// <returns>The date in words.</returns>
		private static string DateText(DateTime Moment)
		{
			return IdCardStateMapper.ToUtc(Moment).ToLocalTime().ToString("d MMM yyyy", CultureInfo.CurrentCulture);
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
		/// Says when the person was born, from the date of birth in an ID.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>The text, or null when the ID has no valid date of birth.</returns>
		private static string? BornTextOf(LegalIdentity Identity)
		{
			if (!int.TryParse(Identity[Constants.XmppProperties.BirthDay], NumberStyles.Integer, CultureInfo.InvariantCulture, out int Day) ||
				!int.TryParse(Identity[Constants.XmppProperties.BirthMonth], NumberStyles.Integer, CultureInfo.InvariantCulture, out int Month) ||
				!int.TryParse(Identity[Constants.XmppProperties.BirthYear], NumberStyles.Integer, CultureInfo.InvariantCulture, out int Year))
			{
				return null;
			}

			if (Year < 1 || Year > 9999 || Month < 1 || Month > 12 || Day < 1 || Day > DateTime.DaysInMonth(Year, Month))
				return null;

			string Date = new DateTime(Year, Month, Day).ToString("d MMM yyyy", CultureInfo.CurrentCulture);
			return ServiceRef.Localizer[nameof(AppResources.IdBornOn), Date].Value;
		}

		/// <summary>
		/// Gets if a detail of the group of technical details shows on the technical details sheet. Its state shows on the
		/// card, and when it is valid until on the card too.
		/// </summary>
		/// <param name="Key">The detail's schema key.</param>
		/// <returns>If the detail shows on the sheet.</returns>
		private static bool IsTechnicalField(string Key)
		{
			return Key is Constants.CustomXmppProperties.Neuro_Id or
				Constants.XmppProperties.Jid or
				Constants.CustomXmppProperties.Provider or
				Constants.CustomXmppProperties.Created or
				Constants.CustomXmppProperties.Updated or
				Constants.XmppProperties.DeviceId;
		}

		/// <summary>
		/// Puts details in a list the page shows, with a line above each but the first.
		/// </summary>
		/// <param name="Target">The list.</param>
		/// <param name="Fields">The details.</param>
		private static void Fill(ObservableCollection<IdentityFieldItem> Target, IEnumerable<IdentitySummaryFormatter.DisplayField> Fields)
		{
			Target.Clear();

			foreach (IdentityFieldItem Item in ItemsOf(Fields))
				Target.Add(Item);
		}

		/// <summary>
		/// Turns details into the items the page and the technical details sheet show, in plain words.
		/// </summary>
		/// <param name="Fields">The details.</param>
		/// <returns>The items, with a line above each but the first.</returns>
		private static List<IdentityFieldItem> ItemsOf(IEnumerable<IdentitySummaryFormatter.DisplayField> Fields)
		{
			List<IdentityFieldItem> Items = [];

			foreach (IdentitySummaryFormatter.DisplayField Field in Fields)
			{
				if (string.IsNullOrWhiteSpace(Field.Value))
					continue;

				Items.Add(new IdentityFieldItem(Field.Key, LabelOf(Field), ValueOf(Field), Items.Count > 0));
			}

			return Items;
		}

		/// <summary>
		/// Gets what a detail is, in plain words: the chat address and the ID number are named as on contact cards.
		/// </summary>
		/// <param name="Field">The detail.</param>
		/// <returns>The label.</returns>
		private static string LabelOf(IdentitySummaryFormatter.DisplayField Field)
		{
			return Field.Key switch
			{
				Constants.XmppProperties.Jid => ServiceRef.Localizer[nameof(AppResources.ContactChatAddress)].Value,
				Constants.CustomXmppProperties.Neuro_Id => ServiceRef.Localizer[nameof(AppResources.ContactIdNumber)].Value,
				_ => Field.Label
			};
		}

		/// <summary>
		/// Gets a detail's value as it is shown: a country by its name and a gender in words.
		/// </summary>
		/// <param name="Field">The detail.</param>
		/// <returns>The value.</returns>
		private static string ValueOf(IdentitySummaryFormatter.DisplayField Field)
		{
			switch (Field.Key)
			{
				case Constants.XmppProperties.Country:
				case Constants.XmppProperties.Nationality:
				case Constants.XmppProperties.OrgCountry:
					return ISO_3166_1.ToName(Field.Value) ?? Field.Value;

				case Constants.XmppProperties.Gender:
					return GenderOf(Field.Value);

				default:
					return Field.Value;
			}
		}

		/// <summary>
		/// Gets a gender in words, from its letter or its code.
		/// </summary>
		/// <param name="Value">The letter or code.</param>
		/// <returns>The gender in words, or the value if it is not known.</returns>
		private static string GenderOf(string Value)
		{
			ISO_5218_Gender? Gender;

			if (ISO_5218.LetterToGender(Value.ToUpperInvariant(), out Gender) && Gender is not null)
				return ServiceRef.Localizer[Gender.LocalizedNameId].Value;

			if (int.TryParse(Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int Code) &&
				ISO_5218.CodeToGender(Code, out Gender) && Gender is not null)
			{
				return ServiceRef.Localizer[Gender.LocalizedNameId].Value;
			}

			return Value;
		}

		/// <summary>
		/// Gets if an attachment is a photo the page can show.
		/// </summary>
		/// <param name="Attachment">The attachment.</param>
		/// <returns>If it is a PNG or JPEG image.</returns>
		private static bool IsPhoto(Attachment Attachment)
		{
			return Attachment.ContentType == Waher.Content.Images.ImageCodec.ContentTypePng ||
				Attachment.ContentType == Waher.Content.Images.ImageCodec.ContentTypeJpg;
		}

		/// <summary>
		/// Gets the ID's picture: the photo named as the ID's picture, or else the first photo.
		/// </summary>
		/// <param name="Photos">The photos in the ID.</param>
		/// <returns>The picture, or null if the ID has no photos.</returns>
		private static ImageSource? ProfilePhotoOf(List<Photo> Photos)
		{
			Photo? Profile = Photos.FirstOrDefault(Photo =>
				Photo.Attachment?.FileName?.StartsWith(profilePhotoPrefix, StringComparison.OrdinalIgnoreCase) ?? false);

			return (Profile ?? Photos.FirstOrDefault())?.Source;
		}

		#endregion
	}
}
