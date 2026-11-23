using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.UI.Photos;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature
{
	/// <summary>
	/// View model for the page where someone, or a website, asks the user to sign something with their ID. Signing sends the
	/// whole ID with the signature, and asks for the PIN or a strong fingerprint or face check once. When the one who asks has
	/// a website's ID whose DOMAIN is confirmed, the page names them by the domain only. When an ID claims a website that could
	/// not be confirmed, the page shows the one who asks as any other person, without the claimed website in their name, and
	/// warns; see <see cref="RequestorDomain"/>. A website's request that completes a sign-in the user has just confirmed does
	/// not show here: the sign-in page's confirmation signs it.
	/// </summary>
	public partial class PetitionSignatureViewModel : BaseViewModel
	{
		private readonly IAuthenticationService authenticationService = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
		private readonly PhotosLoader photosLoader;
		private readonly string? requestorFullJid;
		private readonly string? signatoryIdentityId;
		private readonly string? petitionId;
		private readonly byte[]? contentToSign;
		private readonly RequestorDomain requestorDomain;
		private readonly LegalIdentity? nameSource;

		/// <summary>
		/// Creates the view model for a signature request.
		/// </summary>
		/// <param name="Args">Navigation arguments.</param>
		public PetitionSignatureViewModel(PetitionSignatureNavigationArgs? Args)
		{
			this.photosLoader = new PhotosLoader(this.Photos);

			if (Args is not null)
			{
				this.RequestorIdentity = Args.RequestorIdentity;
				this.requestorFullJid = Args.RequestorFullJid;
				this.signatoryIdentityId = Args.SignatoryIdentityId;
				this.contentToSign = Args.ContentToSign;
				this.petitionId = Args.PetitionId;
				this.Purpose = Args.Purpose;
			}

			LegalIdentity? Requestor = this.RequestorIdentity;

			this.requestorDomain = RequestorDomain.Of(Requestor?.Properties?.Select(Item => (Item.Name, Item.Value)),
				Requestor?.Id, Requestor?.State == IdentityState.Approved, this.requestorFullJid);
			this.State = Requestor?.State ?? IdentityState.Compromised;

			// An unconfirmed website claim is left out of the name, so it never reads as who asks.
			this.nameSource = Requestor is not null && this.IsDomainUnconfirmed ? WithoutDomain(Requestor) : Requestor;
			this.RequestorName = this.IsDomainConfirmed || this.nameSource is null
				? this.Domain
				: ContactInfo.GetFriendlyName(this.nameSource);
		}

		/// <summary>
		/// The photos of the one who asks.
		/// </summary>
		public ObservableCollection<Photo> Photos { get; } = [];

		/// <summary>
		/// The ID of the one who asks.
		/// </summary>
		public LegalIdentity? RequestorIdentity { get; }

		/// <summary>
		/// What signing gives the one who asks: the user's whole ID, and the signature.
		/// </summary>
		public ObservableCollection<IdDetail> SharedDetails { get; } = [];

		/// <summary>
		/// The domain the request comes from, as the petition message names it, when it is a plain domain; else "Someone". The
		/// trust provider that passed the request on writes that address: the user's own, or the one that issued the requester's
		/// ID.
		/// </summary>
		public string Domain => this.requestorDomain.IsDomainPlain
			? this.requestorDomain.Domain
			: ServiceRef.Localizer[nameof(AppResources.PetitionSomeone)].Value;

		/// <summary>
		/// If the one who asks has a website's ID whose domain is confirmed, see <see cref="RequestorDomain"/>. The page then
		/// names them by the domain only, and shows none of the personal details that ID holds.
		/// </summary>
		public bool IsDomainConfirmed => this.requestorDomain.IsDomainId && this.requestorDomain.IsConfirmed;

		/// <summary>
		/// If the one who asks is shown as a person or an organization, with their name and photo: always, unless their ID is a
		/// website's with a confirmed domain.
		/// </summary>
		public bool IsPersonView => !this.IsDomainConfirmed;

		/// <summary>
		/// If the ID of the one who asks claims a website that could not be confirmed, so the page warns.
		/// </summary>
		public bool IsDomainUnconfirmed => this.requestorDomain.IsDomainId && !this.requestorDomain.IsConfirmed;

		/// <summary>
		/// The warning shown when the website an ID claims could not be confirmed.
		/// </summary>
		public string DomainUnconfirmedText => ServiceRef.Localizer[nameof(AppResources.PetitionDomainNotConfirmed), this.RequestorName];

		/// <summary>
		/// The name of the one who asks: the domain for a website's ID with a confirmed domain.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(Heading))]
		[NotifyPropertyChangedFor(nameof(WhyHeading))]
		[NotifyPropertyChangedFor(nameof(NotInContactsText))]
		[NotifyPropertyChangedFor(nameof(DomainUnconfirmedText))]
		private string requestorName = string.Empty;

		/// <summary>
		/// A stable key that picks the colour of their avatar.
		/// </summary>
		[ObservableProperty]
		private string? requestorColorKey;

		/// <summary>
		/// Their photo, if their ID has one. Never loaded for a website's ID with a confirmed domain.
		/// </summary>
		[ObservableProperty]
		private ImageSource? requestorPhoto;

		/// <summary>
		/// The state of their ID. Its name is shown, so status is not told by colour alone.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(StateTint))]
		private IdentityState state;

		/// <summary>
		/// Why they ask, as they wrote it.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasPurpose))]
		private string? purpose;

		/// <summary>
		/// If they are in the user's contacts.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsNotInContacts))]
		private bool thirdPartyInContacts = true;

		/// <summary>
		/// If the list of what signing gives has anything in it.
		/// </summary>
		[ObservableProperty]
		private bool hasSharedDetails;

		/// <summary>
		/// If an answer is being sent.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(AcceptCommand))]
		[NotifyCanExecuteChangedFor(nameof(DeclineCommand))]
		private bool isAnswering;

		/// <summary>
		/// The page's heading: "Alice asks you to sign", or "example.com asks you to sign".
		/// </summary>
		public string Heading => ServiceRef.Localizer[nameof(AppResources.PetitionSignatureAsks), this.RequestorName];

		/// <summary>
		/// The heading over why they ask.
		/// </summary>
		public string WhyHeading => ServiceRef.Localizer[nameof(AppResources.PetitionWhyAsks), this.RequestorName];

		/// <summary>
		/// The warning shown while the request comes from someone not in the user's contacts.
		/// </summary>
		public string NotInContactsText => ServiceRef.Localizer[nameof(AppResources.PetitionSignatureNotInContacts), this.RequestorName];

		/// <summary>
		/// If they gave a reason.
		/// </summary>
		public bool HasPurpose => !string.IsNullOrWhiteSpace(this.Purpose);

		/// <summary>
		/// If the request comes from someone not in the user's contacts, so the page warns.
		/// </summary>
		public bool IsNotInContacts => !this.ThirdPartyInContacts;

		/// <summary>
		/// The colour of the chip with the state of their ID: teal when approved, else orange.
		/// </summary>
		public Tint StateTint => this.State == IdentityState.Approved ? Tint.Teal : Tint.Orange;

		/// <summary>
		/// If the request carried their ID, so its state can be shown.
		/// </summary>
		public bool HasRequestorIdentity => this.RequestorIdentity is not null;

		/// <summary>
		/// If their ID can be opened. A website's ID with a confirmed domain is not, since it would show the personal details it
		/// holds.
		/// </summary>
		public bool CanSeeTheirId => this.HasRequestorIdentity && !this.IsDomainConfirmed;

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			try
			{
				RequestorInfo Requestor = await RequestorInfo.ResolveAsync(this.nameSource, this.requestorFullJid);

				MainThread.BeginInvokeOnMainThread(() =>
				{
					// A website's ID with a confirmed domain keeps the domain as its name, never a name from the ID or the
					// contact list. An ID whose claimed website could not be confirmed keeps the name made from the ID without
					// that website, never a contact's name, which may have been made from the whole ID, website included.
					if (!this.IsDomainConfirmed)
					{
						if (!this.IsDomainUnconfirmed)
							this.RequestorName = Requestor.Name;

						this.RequestorColorKey = Requestor.ColorKey;
					}

					this.ThirdPartyInContacts = Requestor.IsInContacts;

					this.SharedDetails.Clear();
					foreach (IdDetail Detail in IdDetail.SharedBy(ServiceRef.TagProfile.LegalIdentity))
						this.SharedDetails.Add(Detail);

					this.SharedDetails.Add(new IdDetail(ServiceRef.Localizer[nameof(AppResources.SignInProofOfId)],
						ServiceRef.Localizer[nameof(AppResources.SignInSignedByYou)], this.SharedDetails.Count > 0));

					this.HasSharedDetails = this.SharedDetails.Count > 0;
				});

				LegalIdentity? RequestorId = this.RequestorIdentity;
				if (!this.IsDomainConfirmed && RequestorId?.Attachments is not null)
				{
					Photo? First = await this.photosLoader.LoadPhotos(RequestorId, SignWith.LatestApprovedIdOrCurrentKeys);
					if (First?.Source is not null)
						MainThread.BeginInvokeOnMainThread(() => this.RequestorPhoto = First.Source);
				}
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
		public bool CanAnswer => !this.IsAnswering && this.contentToSign is not null && !string.IsNullOrEmpty(this.petitionId) &&
			!string.IsNullOrEmpty(this.requestorFullJid);

		/// <summary>
		/// Signs, once the user has confirmed with the PIN or a strong fingerprint or face check, and sends the signature with
		/// the user's ID.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanAnswer))]
		private async Task AcceptAsync()
		{
			string Details = ServiceRef.Localizer[nameof(AppResources.PetitionSignDetails), this.RequestorName];

			if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.AcceptPetitionRequest, true, Details))
				return;

			if (await this.SendAnswerAsync(true))
				await ServiceRef.NavigationService.GoBackAsync();
		}

		/// <summary>
		/// Says no. Nothing is signed or shared, so no PIN is asked for.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanAnswer))]
		private async Task DeclineAsync()
		{
			if (await this.SendAnswerAsync(false))
				await ServiceRef.NavigationService.GoBackAsync();
		}

		/// <summary>
		/// Leaves the request for later. It stays under Needs you.
		/// </summary>
		[RelayCommand]
		private Task LaterAsync()
		{
			return ServiceRef.NavigationService.GoBackAsync();
		}

		/// <summary>
		/// Opens the ID of the one who asks, so the user can check who they are before answering. Not for a website's ID with a
		/// confirmed domain.
		/// </summary>
		[RelayCommand]
		private async Task SeeTheirIdAsync()
		{
			if (this.RequestorIdentity is null || this.IsDomainConfirmed)
				return;

			try
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage), new ViewIdentityNavigationArgs(this.RequestorIdentity));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.UiService.DisplayException(Ex);
			}
		}

		/// <summary>
		/// Sends the answer, signed when the user signs, and marks the request answered so it leaves Needs you everywhere.
		/// </summary>
		/// <param name="Sign">If the user signs.</param>
		/// <returns>If the answer was sent.</returns>
		private async Task<bool> SendAnswerAsync(bool Sign)
		{
			byte[]? Content = this.contentToSign;
			string PetitionId = this.petitionId ?? string.Empty;
			string RequestorFullJid = this.requestorFullJid ?? string.Empty;
			string SignatoryIdentityId = this.signatoryIdentityId ?? string.Empty;

			if (Content is null || PetitionId.Length == 0 || RequestorFullJid.Length == 0)
				return false;

			this.IsAnswering = true;
			try
			{
				return await PetitionSignatureAnswer.SendAsync(Sign, SignatoryIdentityId, Content, PetitionId, RequestorFullJid, true);
			}
			finally
			{
				this.IsAnswering = false;
			}
		}

		/// <summary>
		/// Gets a copy of an ID's identifier and properties without the ones that read as DOMAIN, so its holder is named without
		/// a website the ID claims but that could not be confirmed.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>The copy, used only to name the holder and find them among the contacts.</returns>
		private static LegalIdentity WithoutDomain(LegalIdentity Identity)
		{
			return new LegalIdentity()
			{
				Id = Identity.Id,
				Properties = [.. (Identity.Properties ?? []).Where(Item => !RequestorDomain.IsDomainName(Item.Name))]
			};
		}
	}
}
