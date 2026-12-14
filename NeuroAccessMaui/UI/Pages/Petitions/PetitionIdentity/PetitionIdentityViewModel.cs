using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.UI.Alerts;
using NeuroAccessMaui.Services.UI.Photos;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Identity;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Contracts;
using Waher.Persistence;
using Waher.Security;
using Contact = NeuroAccessMaui.Services.Contacts.Contact;

namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionIdentity
{
	/// <summary>
	/// View model for the page where someone asks to see the user's ID. Sharing gives them the whole ID, never a part of it,
	/// so the page says so, and "See what you share" lists all that the ID holds. A reason shows only when someone gave
	/// one, not one their app filled in (<see cref="PetitionPurposeRules"/>). Sharing asks for the PIN or a strong
	/// fingerprint or face check once, through <see cref="OwnIdActions.ShareAsync"/>, as every way of showing or sending the
	/// user's ID does. When they also ask to add the user as a contact, sharing says yes to that too, so their contact
	/// request is accepted without asking.
	/// </summary>
	public partial class PetitionIdentityViewModel : BaseViewModel
	{
		private readonly PhotosLoader photosLoader;
		private readonly string? requestorFullJid;
		private readonly string? requestedIdentityId;
		private readonly string? petitionId;
		private string? bareJid;
		private LegalIdentity? sharedIdentity;

		/// <summary>
		/// If the user added the one who asks as a contact on this page, which says yes to their contact request once the
		/// user has shared their ID.
		/// </summary>
		private bool addedHere;

		/// <summary>
		/// Creates the view model for a request to see the user's ID.
		/// </summary>
		/// <param name="Args">Navigation arguments.</param>
		public PetitionIdentityViewModel(PetitionIdentityNavigationArgs? Args)
		{
			this.photosLoader = new PhotosLoader(this.Photos);

			if (Args is not null)
			{
				this.RequestorIdentity = Args.RequestorIdentity;
				this.requestorFullJid = Args.RequestorFullJid;
				this.requestedIdentityId = Args.RequestedIdentityId;
				this.petitionId = Args.PetitionId;
				this.Purpose = PetitionPurposeRules.ShownPurpose(Args.Purpose, FilledInPurposes());
			}

			this.State = this.RequestorIdentity?.State ?? IdentityState.Compromised;
			this.RequestorName = this.RequestorIdentity is null ? string.Empty : ContactInfo.GetFriendlyName(this.RequestorIdentity);
		}

		/// <summary>
		/// The photos of the one who asks.
		/// </summary>
		public ObservableCollection<Photo> Photos { get; } = [];

		/// <summary>
		/// The ID of the one who asks, if the request carried it.
		/// </summary>
		public LegalIdentity? RequestorIdentity { get; }

		/// <summary>
		/// The name of the one who asks.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(Heading))]
		[NotifyPropertyChangedFor(nameof(NotInContactsText))]
		[NotifyPropertyChangedFor(nameof(WhyHeading))]
		[NotifyPropertyChangedFor(nameof(SharedHeading))]
		private string requestorName = string.Empty;

		/// <summary>
		/// A stable key that picks the colour of the avatar of the one who asks.
		/// </summary>
		[ObservableProperty]
		private string? requestorColorKey;

		/// <summary>
		/// The photo of the one who asks, if their ID has one.
		/// </summary>
		[ObservableProperty]
		private ImageSource? requestorPhoto;

		/// <summary>
		/// The state of the ID of the one who asks. Its name is shown, so status is not told by colour alone.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsRequestorApproved))]
		[NotifyPropertyChangedFor(nameof(StateTint))]
		private IdentityState state;

		/// <summary>
		/// Why the one who asks says they ask, if they said, and not a reason their app filled in.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasPurpose))]
		private string? purpose;

		/// <summary>
		/// If the one who asks is in the user's contacts.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsNotInContacts))]
		[NotifyCanExecuteChangedFor(nameof(RemoveContactCommand))]
		private bool thirdPartyInContacts = true;

		/// <summary>
		/// If what the user's ID holds can be listed, so "See what you share" shows.
		/// </summary>
		[ObservableProperty]
		private bool hasSharedDetails;

		/// <summary>
		/// If the ID the user is asked to share could be read. Share stays off until it is, so the page never shares an ID it
		/// has not described.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(AcceptCommand))]
		private bool hasSharedIdentity;

		/// <summary>
		/// If an answer is being sent.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(AcceptCommand))]
		[NotifyCanExecuteChangedFor(nameof(DeclineCommand))]
		private bool isAnswering;

		/// <summary>
		/// If they also ask to add the user as a contact, as when they scanned the user's code to add the user.
		/// </summary>
		public bool AddsContact => this.RequestorIdentity is not null && ContactPairingRules.AsksToAddContact(this.petitionId);

		/// <summary>
		/// The page's heading: "Erik asks to see your ID", and "and add you as a contact" when they ask that too.
		/// </summary>
		public string Heading => this.AddsContact
			? ServiceRef.Localizer[nameof(AppResources.PetitionIdentityAsksAddContact), this.RequestorName]
			: ServiceRef.Localizer[nameof(AppResources.PetitionIdentityAsks), this.RequestorName];

		/// <summary>
		/// The text of the button that shares the user's ID: "Share my ID and add" when they also ask to add the user.
		/// </summary>
		public string AcceptText => this.AddsContact
			? ServiceRef.Localizer[nameof(AppResources.PetitionShareMyIdAndAdd)]
			: ServiceRef.Localizer[nameof(AppResources.PetitionShareMyId)];

		/// <summary>
		/// The warning shown while the one who asks is not in the user's contacts.
		/// </summary>
		public string NotInContactsText => ServiceRef.Localizer[nameof(AppResources.PetitionIdentityNotInContacts), this.RequestorName];

		/// <summary>
		/// The heading over why they ask.
		/// </summary>
		public string WhyHeading => ServiceRef.Localizer[nameof(AppResources.PetitionWhyAsks), this.RequestorName];

		/// <summary>
		/// The heading over what sharing gives them.
		/// </summary>
		public string SharedHeading => ServiceRef.Localizer[nameof(AppResources.PetitionIdentityWhatTheySee), this.RequestorName];

		/// <summary>
		/// If the one who asks is not in the user's contacts, so the page warns.
		/// </summary>
		public bool IsNotInContacts => !this.ThirdPartyInContacts;

		/// <summary>
		/// If the one who asks gave a reason of their own.
		/// </summary>
		public bool HasPurpose => !string.IsNullOrWhiteSpace(this.Purpose);

		/// <summary>
		/// If the ID of the one who asks is approved.
		/// </summary>
		public bool IsRequestorApproved => this.State == IdentityState.Approved;

		/// <summary>
		/// The colour of the chip with the state of their ID: teal when approved, else orange.
		/// </summary>
		public Tint StateTint => this.IsRequestorApproved ? Tint.Teal : Tint.Orange;

		/// <summary>
		/// If the ID of the one who asks can be opened.
		/// </summary>
		public bool HasRequestorIdentity => this.RequestorIdentity is not null;

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			try
			{
				await this.UpdateStoredIdentityAsync();

				RequestorInfo Requestor = await RequestorInfo.ResolveAsync(this.RequestorIdentity, this.requestorFullJid);
				this.bareJid = Requestor.BareJid;

				LegalIdentity? Shared = await this.GetSharedIdentityAsync();

				MainThread.BeginInvokeOnMainThread(() =>
				{
					this.RequestorName = Requestor.Name;
					this.RequestorColorKey = Requestor.ColorKey;
					this.ThirdPartyInContacts = Requestor.IsInContacts;

					this.sharedIdentity = Shared;
					this.HasSharedDetails = IdDetail.SharedBy(Shared).Count > 0;
					this.HasSharedIdentity = Shared is not null;
				});

				await this.LoadPhotoAsync();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			this.photosLoader.CancelLoadPhotos();

			await base.OnDisposeAsync();
		}

		/// <summary>
		/// If the user can answer.
		/// </summary>
		public bool CanAnswer => !this.IsAnswering && !string.IsNullOrEmpty(this.petitionId) && !string.IsNullOrEmpty(this.requestorFullJid);

		/// <summary>
		/// If the user can share: they can answer, and the ID to share could be read.
		/// </summary>
		public bool CanShare => this.CanAnswer && this.HasSharedIdentity;

		/// <summary>
		/// Shares the user's ID, once the user has confirmed with the PIN or a strong fingerprint or face check. The check, and
		/// the line on the PIN sheet that names the one who asked, come from <see cref="OwnIdActions.ShareAsync"/>.
		/// </summary>
		/// <remarks>
		/// When they also ask to add the user as a contact, they are added, and their contact request, which their app sends
		/// once the ID arrives, is accepted without asking. Otherwise the user is offered to add them, and when the user adds
		/// them on this page, their contact request is accepted without asking too. Their request may come before or after the
		/// yes is noted; either way it is accepted.
		/// </remarks>
		[RelayCommand(CanExecute = nameof(CanShare))]
		private async Task AcceptAsync()
		{
			if (!await OwnIdActions.ShareAsync(OwnIdShareAct.AnswerRequest, this.RequestorName, () => this.SendAnswerAsync(true)))
				return;

			if (this.AddsContact)
			{
				if (!this.ThirdPartyInContacts)
					await this.AddContactAsync();

				await this.PairAsync();

				if (this.ThirdPartyInContacts)
				{
					await ServiceRef.ToastService.ShowTextAsync(
						ServiceRef.Localizer[nameof(AppResources.ContactRequestAccepted), this.RequestorName]);
				}
			}
			else
			{
				if (!this.ThirdPartyInContacts && this.RequestorIdentity is not null)
				{
					bool Add = await ServiceRef.AlertService.AskAsync(
						ServiceRef.Localizer[nameof(AppResources.AlertPetitionAddContactTitle), this.RequestorName],
						ServiceRef.Localizer[nameof(AppResources.AlertPetitionAddContactBody)],
						ServiceRef.Localizer[nameof(AppResources.AlertPetitionAddContactAction)],
						ServiceRef.Localizer[nameof(AppResources.AlertNotNowAction)]);

					if (Add)
						await this.AddContactAsync();
				}

				if (this.addedHere && this.ThirdPartyInContacts)
					await this.PairAsync();
			}

			await ServiceRef.NavigationService.GoBackAsync();
		}

		/// <summary>
		/// Notes the user's yes to becoming contacts with the one who asks, as the user shares their ID with them, so their
		/// contact request is accepted without asking (<see cref="ContactRequests.PairAsync"/>). A failure is only logged, as
		/// their request then waits for the user as any other.
		/// </summary>
		/// <returns>A task that completes when the yes is noted.</returns>
		private async Task PairAsync()
		{
			if (this.RequestorIdentity is null || string.IsNullOrEmpty(this.requestorFullJid) || string.IsNullOrEmpty(this.requestedIdentityId))
				return;

			try
			{
				await ContactRequests.PairAsync(XmppClient.GetBareJID(this.requestorFullJid), this.RequestorIdentity.Id, this.requestedIdentityId);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Says no. Nothing is shared and the user's keys are not used, so no PIN is asked for.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanAnswer))]
		private async Task DeclineAsync()
		{
			if (await this.SendAnswerAsync(false))
				await ServiceRef.NavigationService.GoBackAsync();
		}

		/// <summary>
		/// Opens the ID of the one who asks, so the user can check who they are before answering.
		/// </summary>
		[RelayCommand]
		private async Task SeeTheirIdAsync()
		{
			if (this.RequestorIdentity is null)
				return;

			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage), new ViewIdentityNavigationArgs(this.RequestorIdentity));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertPetitionIdNotOpenedTitle)]);
			}
		}

		/// <summary>
		/// Opens the sheet that lists what the user's ID holds: all that sharing gives the one who asks.
		/// </summary>
		/// <returns>A task that completes when the sheet has closed.</returns>
		[RelayCommand]
		private Task SeeWhatYouShareAsync()
		{
			return OwnIdDetailsSheet.ShowAsync(this.sharedIdentity);
		}

		/// <summary>
		/// Saves the one who asks as a contact on this phone, when the user shares the ID with them and adds them. Nothing is
		/// sent to them, so this neither answers the request nor shares anything about the user: the ID is shared only by
		/// <see cref="AcceptCommand"/>, after the PIN.
		/// </summary>
		/// <returns>A task that completes when they have been saved.</returns>
		private async Task AddContactAsync()
		{
			if (this.RequestorIdentity is null || string.IsNullOrEmpty(this.requestorFullJid))
				return;

			try
			{
				string FriendlyName = ContactInfo.GetFriendlyName(this.RequestorIdentity);
				string BareJid = XmppClient.GetBareJID(this.requestorFullJid);

				RosterItem? Item = ServiceRef.XmppService.GetRosterItem(BareJid);
				if (Item is null)
					ServiceRef.XmppService.AddRosterItem(new RosterItem(BareJid, FriendlyName));

				ContactInfo Info = await ContactInfo.FindByBareJid(BareJid);
				if (Info is null)
				{
					Info = new ContactInfo()
					{
						OwnerBareJid = ContactStore.Owner,
						BareJid = BareJid,
						LegalId = this.RequestorIdentity.Id,
						LegalIdentity = this.RequestorIdentity,
						FriendlyName = FriendlyName,
						IsThing = false
					};

					await Database.Insert(Info);
				}
				else
				{
					Info.LegalId = this.RequestorIdentity.Id;
					Info.LegalIdentity = this.RequestorIdentity;
					Info.FriendlyName = FriendlyName;

					await Database.Update(Info);
				}

				await ServiceRef.AttachmentCacheService.MakePermanent(this.RequestorIdentity.Id);
				await Database.Provider.Flush();

				// The contact gets a card. A contact request would send the user's ID with it, so none is sent from here.
				await ContactStore.AddOrUpdateAsync(BareJid, this.RequestorIdentity, FriendlyName);

				this.ThirdPartyInContacts = true;
				this.addedHere = true;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertPetitionContactNotAddedTitle), this.RequestorName]);
			}
		}

		/// <summary>
		/// If <see cref="RemoveContactCommand"/> can be executed.
		/// </summary>
		public bool CanRemoveContact => this.ThirdPartyInContacts && !string.IsNullOrEmpty(this.requestorFullJid);

		/// <summary>
		/// Removes the one who asks from the contacts, once the user agrees.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanRemoveContact))]
		private async Task RemoveContactAsync()
		{
			try
			{
				if (!await ServiceRef.AlertService.ConfirmAsync(
					ServiceRef.Localizer[nameof(AppResources.AlertPetitionRemoveContactTitle), this.RequestorName],
					ServiceRef.Localizer[nameof(AppResources.AlertPetitionRemoveContactBody)],
					ServiceRef.Localizer[nameof(AppResources.ContactRemove)],
					Mark: AlertMark.Delete))
				{
					return;
				}

				string BareJid = XmppClient.GetBareJID(this.requestorFullJid);

				Contact? Card = await ContactStore.FindAsync(BareJid, this.RequestorIdentity?.Id);
				if (Card is not null)
					await ContactStore.DeleteAsync(Card);

				ContactInfo Info = await ContactInfo.FindByBareJid(BareJid);
				if (Info is not null)
				{
					await Database.Delete(Info);
					await ServiceRef.AttachmentCacheService.MakeTemporary(Info.LegalId);
					await Database.Provider.Flush();
				}

				RosterItem? Item = ServiceRef.XmppService.GetRosterItem(BareJid);
				if (Card is null && Item is not null)
					ServiceRef.XmppService.RemoveRosterItem(BareJid);

				this.ThirdPartyInContacts = false;
				this.addedHere = false;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertPetitionContactNotRemovedTitle), this.RequestorName]);
			}
		}

		/// <summary>
		/// Sends the answer, and marks the request answered so it leaves Needs you everywhere.
		/// </summary>
		/// <param name="Share">If the ID is shared.</param>
		/// <returns>If the answer was sent.</returns>
		private async Task<bool> SendAnswerAsync(bool Share)
		{
			string PetitionId = this.petitionId ?? string.Empty;
			string RequestorFullJid = this.requestorFullJid ?? string.Empty;
			string RequestedIdentityId = this.requestedIdentityId ?? string.Empty;

			if (PetitionId.Length == 0 || RequestorFullJid.Length == 0)
				return false;

			this.IsAnswering = true;
			try
			{
				bool Succeeded = await ServiceRef.NetworkService.TryRequest(() =>
					ServiceRef.XmppService.SendPetitionIdentityResponse(RequestedIdentityId, PetitionId, RequestorFullJid, Share));

				if (Succeeded)
					await MarkAnsweredAsync(PetitionId, RequestorFullJid);

				return Succeeded;
			}
			finally
			{
				this.IsAnswering = false;
			}
		}

		/// <summary>
		/// Marks the request's notification answered.
		/// </summary>
		/// <param name="PetitionId">The petition ID.</param>
		/// <param name="RequestorFullJid">The address of the one who asked.</param>
		private static async Task MarkAnsweredAsync(string PetitionId, string RequestorFullJid)
		{
			try
			{
				await ServiceRef.Provider.GetRequiredService<INotificationServiceV2>().MarkAnsweredAsync(NotificationRequestKind.IdRequest,
					RequestorFullJid, PetitionId, CancellationToken.None);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Gets the ID the user is asked to share: the one in use, or else the one asked for, from the server. When the one
		/// asked for can't be read, none is returned, so the page never describes another ID than the one shared.
		/// </summary>
		/// <returns>The ID, or null if it can't be read.</returns>
		private async Task<LegalIdentity?> GetSharedIdentityAsync()
		{
			LegalIdentity? Own = ServiceRef.TagProfile.LegalIdentity;
			string RequestedId = this.requestedIdentityId ?? string.Empty;

			if (RequestedId.Length == 0 || string.Equals(Own?.Id, RequestedId, StringComparison.OrdinalIgnoreCase))
				return Own;

			(bool Succeeded, LegalIdentity? Requested) = await ServiceRef.NetworkService.TryRequest(() =>
				ServiceRef.XmppService.GetLegalIdentity(RequestedId));

			return Succeeded ? Requested : null;
		}

		/// <summary>
		/// Keeps a stored contact's ID up to date with a newer approved ID that came with the request. The request opens this
		/// page with no tap, and only Waher has checked the ID, so it is stored only when the app's own check finds it authentic
		/// now, it is valid now, and it is the sender's own ID (<see cref="IdCheckRules.MayStoreOnContact"/>). Otherwise nothing
		/// is stored, and the page still shows the request.
		/// </summary>
		private async Task UpdateStoredIdentityAsync()
		{
			LegalIdentity? Requestor = this.RequestorIdentity;
			if (Requestor is null || string.IsNullOrEmpty(this.requestorFullJid))
				return;

			string BareJid = XmppClient.GetBareJID(this.requestorFullJid);
			ContactInfo Info = await ContactInfo.FindByBareJid(BareJid);

			if (Info is not null &&
				(Info.LegalIdentity is null || (
				Info.LegalId != Requestor.Id &&
				Info.LegalIdentity.Created < Requestor.Created &&
				Requestor.State == IdentityState.Approved)))
			{
				(IdCheck Check, DateTime _) = await ReceivedIdCheck.CheckAsync(Requestor);

				if (!IdCheckRules.MayStoreOnContact(Check, ReceivedIdCheck.IsCurrent(Requestor), Requestor[Constants.XmppProperties.Jid],
					BareJid))
				{
					return;
				}

				Info.LegalId = Requestor.Id;
				Info.LegalIdentity = Requestor;
				Info.FriendlyName = ContactInfo.GetFriendlyName(Requestor);

				await Database.Update(Info);
				await Database.Provider.Flush();
			}
		}

		/// <summary>
		/// Loads the first photo of the one who asks, for their avatar.
		/// </summary>
		private async Task LoadPhotoAsync()
		{
			LegalIdentity? Requestor = this.RequestorIdentity;
			if (Requestor?.Attachments is null)
				return;

			Photo? First = await this.photosLoader.LoadPhotos(Requestor, SignWith.LatestApprovedId);
			if (First?.Source is not null)
				MainThread.BeginInvokeOnMainThread(() => this.RequestorPhoto = First.Source);
		}

		/// <summary>
		/// Gets the reason an app fills in when the one who asks scanned the user's code and gave none, in every language of
		/// the app, since their app sends it in its own language.
		/// </summary>
		/// <returns>The texts.</returns>
		private static IEnumerable<string?> FilledInPurposes()
		{
			yield return AppResources.ResourceManager.GetString(nameof(AppResources.ScannedQrCode), CultureInfo.InvariantCulture);

			foreach (CultureInfo Language in App.SupportedLanguages)
				yield return AppResources.ResourceManager.GetString(nameof(AppResources.ScannedQrCode), Language);
		}
	}
}
