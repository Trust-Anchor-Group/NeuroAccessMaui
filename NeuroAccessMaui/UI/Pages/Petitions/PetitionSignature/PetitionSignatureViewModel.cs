using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.UI.Photos;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using NeuroAccessMaui.UI.Pages.Signatures.SignIn;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature
{
	/// <summary>
	/// View model for the page where someone, or a website, asks the user to sign something with their ID. Signing sends the
	/// whole ID with the signature, and asks for the PIN or a strong fingerprint or face check once. A signature request that
	/// completes a website sign-in the user started is shown as that sign-in; see <see cref="SignInSessions"/>.
	/// </summary>
	public partial class PetitionSignatureViewModel : BaseViewModel
	{
		private readonly IAuthenticationService authenticationService = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
		private readonly PhotosLoader photosLoader;
		private readonly string? requestorFullJid;
		private readonly string? signatoryIdentityId;
		private readonly string? petitionId;
		private readonly byte[]? contentToSign;
		private readonly SignInRequest? signIn;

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

			this.signIn = SignInSessions.Shared.Find(this.petitionId, this.contentToSign, this.requestorFullJid, DateTime.UtcNow);
			this.IsWebsiteSignIn = this.signIn is not null;
			this.State = this.RequestorIdentity?.State ?? IdentityState.Compromised;
			this.Domain = this.signIn?.ShownAddress ?? SignInRequest.DomainOf(this.requestorFullJid);
			this.RequestorName = this.RequestorIdentity is null ? this.Domain : ContactInfo.GetFriendlyName(this.RequestorIdentity);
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
		/// If the request completes a sign-in to a website the user started by scanning its code.
		/// </summary>
		public bool IsWebsiteSignIn { get; }

		/// <summary>
		/// If the request is an ordinary signature request.
		/// </summary>
		public bool IsSignatureRequest => !this.IsWebsiteSignIn;

		/// <summary>
		/// Who asks, from facts they cannot choose: in a sign-in, the address from the code the user scanned; else the domain
		/// of the address their server gives.
		/// </summary>
		public string Domain { get; }

		/// <summary>
		/// The name of the one who asks.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(Heading))]
		[NotifyPropertyChangedFor(nameof(WhyHeading))]
		[NotifyPropertyChangedFor(nameof(NotInContactsText))]
		private string requestorName = string.Empty;

		/// <summary>
		/// A stable key that picks the colour of their avatar.
		/// </summary>
		[ObservableProperty]
		private string? requestorColorKey;

		/// <summary>
		/// Their photo, if their ID has one.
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
		/// The page's heading: "Sign in to example.com?", or "Alice asks you to sign".
		/// </summary>
		public string Heading => this.IsWebsiteSignIn
			? ServiceRef.Localizer[nameof(AppResources.SignInHeading), this.Domain]
			: ServiceRef.Localizer[nameof(AppResources.PetitionSignatureAsks), this.RequestorName];

		/// <summary>
		/// The page's title in the header.
		/// </summary>
		public string HeaderTitle => this.IsWebsiteSignIn
			? ServiceRef.Localizer[nameof(AppResources.SignInTitle)]
			: ServiceRef.Localizer[nameof(AppResources.Petition)];

		/// <summary>
		/// The heading over why they ask.
		/// </summary>
		public string WhyHeading => ServiceRef.Localizer[nameof(AppResources.PetitionWhyAsks), this.IsWebsiteSignIn ? this.Domain : this.RequestorName];

		/// <summary>
		/// The warning shown while an ordinary request comes from someone not in the user's contacts.
		/// </summary>
		public string NotInContactsText => ServiceRef.Localizer[nameof(AppResources.PetitionSignatureNotInContacts), this.RequestorName];

		/// <summary>
		/// The label of the button that signs.
		/// </summary>
		public string AcceptText => this.IsWebsiteSignIn
			? ServiceRef.Localizer[nameof(AppResources.SignInWithPin)]
			: ServiceRef.Localizer[nameof(AppResources.Sign)];

		/// <summary>
		/// The label of the button that says no.
		/// </summary>
		public string DeclineText => this.IsWebsiteSignIn
			? ServiceRef.Localizer[nameof(AppResources.Cancel)]
			: ServiceRef.Localizer[nameof(AppResources.PetitionSayNo)];

		/// <summary>
		/// If they gave a reason.
		/// </summary>
		public bool HasPurpose => !string.IsNullOrWhiteSpace(this.Purpose);

		/// <summary>
		/// If an ordinary request comes from someone not in the user's contacts, so the page warns.
		/// </summary>
		public bool IsNotInContacts => !this.ThirdPartyInContacts && this.IsSignatureRequest;

		/// <summary>
		/// The colour of the chip with the state of their ID: teal when approved, else orange.
		/// </summary>
		public Tint StateTint => this.State == IdentityState.Approved ? Tint.Teal : Tint.Orange;

		/// <summary>
		/// If their ID can be shown and opened.
		/// </summary>
		public bool HasRequestorIdentity => this.RequestorIdentity is not null;

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			try
			{
				RequestorInfo Requestor = await RequestorInfo.ResolveAsync(this.RequestorIdentity, this.requestorFullJid);

				MainThread.BeginInvokeOnMainThread(() =>
				{
					this.RequestorName = Requestor.Name;
					this.RequestorColorKey = Requestor.ColorKey;
					this.ThirdPartyInContacts = Requestor.IsInContacts;

					this.SharedDetails.Clear();
					foreach (IdDetail Detail in IdDetail.SharedBy(ServiceRef.TagProfile.LegalIdentity))
						this.SharedDetails.Add(Detail);

					this.SharedDetails.Add(new IdDetail(ServiceRef.Localizer[nameof(AppResources.SignInProofOfId)],
						ServiceRef.Localizer[nameof(AppResources.SignInSignedByYou)], this.SharedDetails.Count > 0));

					this.HasSharedDetails = this.SharedDetails.Count > 0;
				});

				LegalIdentity? RequestorId = this.RequestorIdentity;
				if (RequestorId?.Attachments is not null)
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
			AuthenticationPurpose Purpose = this.IsWebsiteSignIn ? AuthenticationPurpose.TagSignature : AuthenticationPurpose.AcceptPetitionRequest;
			string Details = this.IsWebsiteSignIn
				? ServiceRef.Localizer[nameof(AppResources.SignInDetails), this.Domain]
				: ServiceRef.Localizer[nameof(AppResources.PetitionSignDetails), this.RequestorName];

			if (!await this.authenticationService.AuthenticateUserAsync(Purpose, true, Details))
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
				bool Succeeded = await ServiceRef.NetworkService.TryRequest(async () =>
				{
					byte[] Signature = Sign ? await ServiceRef.XmppService.Sign(Content, SignWith.LatestApprovedId) : [];

					await ServiceRef.XmppService.SendPetitionSignatureResponse(SignatoryIdentityId, Content, Signature, PetitionId,
						RequestorFullJid, Sign);
				});

				if (Succeeded)
				{
					if (this.IsWebsiteSignIn)
						SignInSessions.Shared.Forget(PetitionId);

					try
					{
						await ServiceRef.Provider.GetRequiredService<INotificationServiceV2>().MarkAnsweredAsync(NotificationRequestKind.Signature,
							RequestorFullJid, PetitionId, CancellationToken.None);
					}
					catch (Exception Ex)
					{
						ServiceRef.LogService.LogException(Ex);
					}
				}

				return Succeeded;
			}
			finally
			{
				this.IsAnswering = false;
			}
		}
	}
}
