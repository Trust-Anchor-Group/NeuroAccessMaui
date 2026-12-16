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
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.Services.UI.Photos;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Applications.Applications;
using NeuroAccessMaui.UI.Pages.Contacts.Chat;
using NeuroAccessMaui.UI.Pages.Identity.IdentityCard;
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
		/// The ID's picture, once loaded, which the card shows.
		/// </summary>
		private ImageSource? profilePhoto;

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
			this.StopPersonalIdCommand.NotifyCanExecuteChanged();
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
		/// The state of the ID, in the words Home uses, as the card shows it.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasCard))]
		[NotifyPropertyChangedFor(nameof(ShowsAbout))]
		private HomeIdCard? card;

		/// <summary>
		/// What the ID card at the top shows, the same card Show my ID shows, or null while there is none.
		/// </summary>
		[ObservableProperty]
		private IdentityCardFace? cardFace;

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
		/// The name at the top of the card: the person's or organization's name, or else the phone number or email address
		/// the ID holds.
		/// </summary>
		[ObservableProperty]
		private string? displayName;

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
		[NotifyPropertyChangedFor(nameof(ShowsEndCard))]
		[NotifyPropertyChangedFor(nameof(StopCardPosition))]
		[NotifyPropertyChangedFor(nameof(ReportCardPosition))]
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
		/// If the card with the actions that can't be undone shows: stopping a Personal ID, and reporting the ID as misused.
		/// Starting over is on Profile.
		/// </summary>
		public bool ShowsEndCard => this.Actions.ShowsStopPersonalId || this.Actions.ShowsReportMisused;

		/// <summary>
		/// Where "Stop using this Personal ID" sits in its card.
		/// </summary>
		public ListCardPosition StopCardPosition => PositionOf(false, this.Actions.ShowsReportMisused);

		/// <summary>
		/// Where "Report it as misused" sits in its card.
		/// </summary>
		public ListCardPosition ReportCardPosition => PositionOf(this.Actions.ShowsStopPersonalId, false);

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
						this.CardFace = null;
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
				string ShownVersion = IdentityDetailGroups.VersionOf(Shown);
				IdentityDetailGroups? Details = !ShowsDetails || ShownVersion == this.fieldsVersion
					? null
					: IdentityDetailGroups.Of(Shown);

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
						if (Details is not null)
						{
							this.ShowFields(Details);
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
			// The card is worked out as Show my ID works it out, so the two always match.
			IdentityCardResult Result = IdentityCardBuilder.Build(Identity, Viewer, OwnCard, Check, LastCheckedUtc);
			string Address = Identity.GetJid();

			this.shownCheck = Result.ShownCheck;
			this.Card = Result.Shown;
			this.IsUnverified = !Result.ShowsDetails;
			this.ShowNotice(Result.ShownCheck, LastCheckedUtc);
			this.DisplayName = Result.DisplayName;
			this.CardFace = Result.Face with { Photo = this.profilePhoto };
			this.Heading = HeadingOf(Viewer, this.DisplayName ?? Identity.Id, this.shownCheck);
			this.Actions = IdentityViewRules.ActionsFor(Viewer, Result.Status, Result.Card.CanShowId, !string.IsNullOrEmpty(Address),
				IsContact, this.shownCheck, IdentityViewRules.IsCurrent(Result.Card.State),
				IdCardStateMapper.IsPersonalId(Result.Card.State));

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
					this.Notice = ServiceRef.Localizer[nameof(AppResources.IdCheckedEarlierBody), IdentityCardBuilder.DateText(LastCheckedUtc)].Value;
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
			this.ShowProfilePhoto(null);
		}

		/// <summary>
		/// Shows what the ID holds, in the order of the page: personal details, an organization, other details, and who issued
		/// the ID and when it was approved. The technical details are kept for their sheet. Show my ID groups and names them
		/// the same way.
		/// </summary>
		/// <param name="Details">The ID's details, grouped.</param>
		private void ShowFields(IdentityDetailGroups Details)
		{
			Fill(this.PersonalFields, Details.Personal);
			Fill(this.OrganizationFields, Details.Organization);
			Fill(this.OtherFields, Details.Other);
			Fill(this.AboutFields, Details.About);

			this.HasPersonalFields = this.PersonalFields.Count > 0;
			this.HasOrganizationFields = this.OrganizationFields.Count > 0;
			this.HasOtherFields = this.OtherFields.Count > 0;
			this.HasAboutFields = this.AboutFields.Count > 0;

			this.technicalFields = Details.Technical;
		}

		/// <summary>
		/// Shows the ID's picture on the card, or the initials when there is none.
		/// </summary>
		/// <param name="Picture">The picture, or null.</param>
		private void ShowProfilePhoto(ImageSource? Picture)
		{
			this.profilePhoto = Picture;

			if (this.CardFace is not null)
				this.CardFace = this.CardFace with { Photo = Picture };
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
					this.ShowProfilePhoto(ProfilePhotoOf(Loaded));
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
		/// Opens Show my ID, the user's ID for a person in front of them, after the user has confirmed who they are. Its "See
		/// all details" comes back here.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task ShowMyIdAsync()
		{
			if (this.Viewer != IdentityViewer.Own || !this.Actions.ShowsShowId)
				return;

			try
			{
				await OwnIdActions.ShowMyIdAsync(true);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertIdShowFailedTitle)]);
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
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertIdShareFailedTitle)]);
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
		/// Stops the user's Personal ID for good and goes back to the basic ID, after asking.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanUseConnection))]
		private Task StopPersonalIdAsync()
		{
			if (this.Viewer != IdentityViewer.Own || !this.Actions.ShowsStopPersonalId)
				return Task.CompletedTask;

			return this.ownIdActions.StopPersonalIdAsync(this.SetIsBusy);
		}

		/// <summary>
		/// Reports the user's ID as misused, after asking.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanUseConnection))]
		private Task ReportMisusedAsync()
		{
			return this.ownIdActions.ReportMisusedAsync(this.SetIsBusy);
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
			if (Field is null || string.IsNullOrEmpty(Field.CopyValue))
				return;

			try
			{
				await Clipboard.Default.SetTextAsync(Field.CopyValue);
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
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertIdChatNotOpenedTitle)]);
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
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertIdContactNotAddedTitle)]);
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
					OwnerBareJid = ContactStore.Owner,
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
				string Name = this.DisplayName ?? ContactInfo.GetFriendlyName(Identity);

				if (!await ServiceRef.AlertService.ConfirmAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertIdRemoveContactTitle), Name],
					ServiceRef.Localizer[nameof(AppResources.AlertIdRemoveContactBody)],
					ServiceRef.Localizer[nameof(AppResources.ContactRemove)],
					Mark: AlertMark.Delete))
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
				if (Card is null && Item is not null)
					ServiceRef.XmppService.RemoveRosterItem(BareJid);

				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					this.Actions = this.Actions with { ShowsAddContact = true, ShowsRemoveContact = false };
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex, ServiceRef.Localizer[nameof(AppResources.AlertIdContactNotRemovedTitle)]);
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
			string? FullName = IdentityCardBuilder.FullNameOf(Identity);
			bool HasName = FullName is not null || !string.IsNullOrWhiteSpace(Identity[Constants.XmppProperties.OrgName]);
			IdCard Card = IdentityCardBuilder.CardOf(Identity, Status, IdentityViewer.OwnOther, FullName, HasName);

			string Title = Identity.Created == DateTime.MinValue || Identity.Created == DateTime.MaxValue
				? ServiceRef.Localizer[nameof(AppResources.IdOlderIdUndated)].Value
				: ServiceRef.Localizer[nameof(AppResources.IdOlderIdTitle), IdentityCardBuilder.DateText(Identity.Created)].Value;

			return new OlderIdItem(Identity, Title, HomeIdCard.From(Card).ChipText);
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
		/// Puts details in a list the page shows.
		/// </summary>
		/// <param name="Target">The list.</param>
		/// <param name="Items">The details, with a line above each but the first.</param>
		private static void Fill(ObservableCollection<IdentityFieldItem> Target, IEnumerable<IdentityFieldItem> Items)
		{
			Target.Clear();

			foreach (IdentityFieldItem Item in Items)
				Target.Add(Item);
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
