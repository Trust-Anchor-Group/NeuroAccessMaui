using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Data;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.Photos;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature
{
	/// <summary>
	/// View model for the page where someone, or a website, asks the user to sign something with their ID. It is the one place
	/// where a signature request is decided, a website's sign-in included, and signing asks for the PIN or a strong
	/// fingerprint or face check once. One warning near the top says to sign only when the user trusts who asks or started
	/// it. When the one who asks has a website's ID, the page names them by the ID's domain only, never by the name, photo or
	/// other personal details that ID holds; see <see cref="RequestorDomain"/>. Anyone else is named without any domain their
	/// ID claims. "They will get" lists what the request gets; see <see cref="SharedRows"/>.
	/// </summary>
	public partial class PetitionSignatureViewModel : BaseViewModel
	{
		private readonly IAuthenticationService authenticationService = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
		private readonly PhotosLoader photosLoader;
		private readonly string? requestorFullJid;
		private readonly string? signatoryIdentityId;
		private readonly string? petitionId;
		private readonly byte[]? contentToSign;
		private readonly string[]? requestedProperties;
		private readonly string[]? requestedAttachments;
		private readonly RequestorDomain requestorDomain;
		private readonly LegalIdentity? nameSource;
		private readonly bool hasDomainClaim;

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
				this.requestedProperties = Args.RequestedProperties;
				this.requestedAttachments = Args.RequestedAttachments;
			}

			LegalIdentity? Requestor = this.RequestorIdentity;

			IEnumerable<(string? Name, string? Value)>? Properties = Requestor?.Properties?.Select(Item => ((string?)Item.Name, (string?)Item.Value));

			this.requestorDomain = RequestorDomain.Of(Properties);
			this.hasDomainClaim = RequestorDomain.HasDomainClaim(Properties);
			this.State = Requestor?.State ?? IdentityState.Compromised;

			// A website's ID is named by its domain, never by a name from the ID. Anyone else is named from their ID without
			// any property that claims a domain, so the name never reads as a website's.
			this.nameSource = Requestor is not null && !this.IsDomainId ? WithoutDomainClaims(Requestor) : null;

			if (this.requestorDomain.ShownDomain is not null)
				this.RequestorName = this.requestorDomain.ShownDomain;
			else if (this.nameSource is not null)
				this.RequestorName = ContactInfo.GetFriendlyName(this.nameSource);
			else
				this.RequestorName = ServiceRef.Localizer[nameof(AppResources.PetitionSomeone)].Value;
		}

		/// <summary>
		/// The photos of the one who asks. Never loaded for a website's ID.
		/// </summary>
		public ObservableCollection<Photo> Photos { get; } = [];

		/// <summary>
		/// The ID of the one who asks.
		/// </summary>
		public LegalIdentity? RequestorIdentity { get; }

		/// <summary>
		/// What signing gives the one who asks, see <see cref="SharedRows"/>.
		/// </summary>
		public ObservableCollection<IdDetail> SharedDetails { get; } = [];

		/// <summary>
		/// If the one who asks has a website's ID, so the page shows a domain only, see <see cref="RequestorDomain"/>.
		/// </summary>
		public bool IsDomainId => this.requestorDomain.IsDomainId;

		/// <summary>
		/// If the one who asks is shown as a person or an organization, with their name and photo: unless their ID is a
		/// website's.
		/// </summary>
		public bool IsPersonView => !this.IsDomainId;

		/// <summary>
		/// The name of the one who asks: the domain for a website's ID, else the name the user knows them by, without any domain
		/// their ID claims.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(Heading))]
		[NotifyPropertyChangedFor(nameof(WhyHeading))]
		[NotifyPropertyChangedFor(nameof(WarningText))]
		private string requestorName = string.Empty;

		/// <summary>
		/// A stable key that picks the colour of their avatar.
		/// </summary>
		[ObservableProperty]
		private string? requestorColorKey;

		/// <summary>
		/// Their photo, if their ID has one. Never loaded for a website's ID.
		/// </summary>
		[ObservableProperty]
		private ImageSource? requestorPhoto;

		/// <summary>
		/// The state of their ID. Its name is shown, so status is not told by colour alone.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(StateTint))]
		[NotifyPropertyChangedFor(nameof(ShowsState))]
		private IdentityState state;

		/// <summary>
		/// Why they ask, as they wrote it.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasPurpose))]
		private string? purpose;

		/// <summary>
		/// If they are in the user's contacts. Only looked up for one who asks without a website's ID.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(WarningText))]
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
		/// The one warning on the page: sign only when the user trusts who asks or started it, and, for someone without a
		/// website's ID who is not in the user's contacts, that they are not.
		/// </summary>
		public string WarningText => this.IsPersonView && !this.ThirdPartyInContacts
			? ServiceRef.Localizer[nameof(AppResources.PetitionSignNotInContacts), this.RequestorName]
			: ServiceRef.Localizer[nameof(AppResources.PetitionSignTrustWarning)];

		/// <summary>
		/// If they gave a reason.
		/// </summary>
		public bool HasPurpose => !string.IsNullOrWhiteSpace(this.Purpose);

		/// <summary>
		/// The colour of the chip with the state of their ID: teal when approved, else orange.
		/// </summary>
		public Tint StateTint => this.State == IdentityState.Approved ? Tint.Teal : Tint.Orange;

		/// <summary>
		/// If the request carried their ID, so it can be opened.
		/// </summary>
		public bool HasRequestorIdentity => this.RequestorIdentity is not null;

		/// <summary>
		/// If the state of their ID shows: always for one who asks without a website's ID, and for a website's ID when it is
		/// not approved. Only when the request carried the ID.
		/// </summary>
		public bool ShowsState => this.HasRequestorIdentity && (this.IsPersonView || this.State != IdentityState.Approved);

		/// <summary>
		/// The text of the link that opens their ID: "See who is asking" for a website's ID, else "See their ID first".
		/// </summary>
		public string SeeTheirIdText => this.IsDomainId
			? ServiceRef.Localizer[nameof(AppResources.PetitionSeeWhoIsAsking)]
			: ServiceRef.Localizer[nameof(AppResources.PetitionSeeTheirId)];

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			try
			{
				LegalIdentity? Requestor = this.RequestorIdentity;

				// A website's ID is never looked up among the contacts, whose name for it may hold personal details.
				RequestorInfo? Info = this.IsPersonView ? await RequestorInfo.ResolveAsync(this.nameSource, this.requestorFullJid) : null;

				MainThread.BeginInvokeOnMainThread(() =>
				{
					if (Info is not null)
					{
						// A contact's name may have been made from the whole ID, a claimed domain included, so an ID that claims
						// one keeps the name made without it.
						if (!this.hasDomainClaim)
							this.RequestorName = Info.Name;

						this.RequestorColorKey = Info.ColorKey;
						this.ThirdPartyInContacts = Info.IsInContacts;
					}

					this.ShowSharedDetails();
				});

				if (this.IsPersonView && Requestor?.Attachments is not null)
				{
					Photo? First = await this.photosLoader.LoadPhotos(Requestor, SignWith.LatestApprovedIdOrCurrentKeys);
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
		/// Opens the ID of the one who asks, so the user can check who they are before answering. For a website's ID, this is
		/// the one place its personal details show, and only when the user asks for them.
		/// </summary>
		[RelayCommand]
		private async Task SeeTheirIdAsync()
		{
			if (this.RequestorIdentity is null)
				return;

			try
			{
				// Back from the ID returns to this page, also when this page took the place of the page that waited for it.
				await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage), new ViewIdentityNavigationArgs(this.RequestorIdentity),
					BackMethod.Pop);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertPetitionIdNotOpenedTitle)]);
			}
		}

		/// <summary>
		/// Fills "They will get" from the user's ID and the names the request gives, see <see cref="SharedRows"/>.
		/// </summary>
		private void ShowSharedDetails()
		{
			LegalIdentity? Own = ServiceRef.TagProfile.LegalIdentity;

			IReadOnlyList<SharedRow> Rows = SharedRows.Of(
				(Own?.Properties ?? []).Select(Item => ((string?)Item.Name, (string?)Item.Value)),
				(Own?.Attachments ?? []).Select(Item => ((string?)Item.FileName, (string?)Item.ContentType)),
				this.requestedProperties, this.requestedAttachments, this.petitionId, this.contentToSign, this.requestorDomain);

			this.SharedDetails.Clear();

			for (int i = 0; i < Rows.Count; i++)
			{
				(string Title, string? Value) = Describe(Rows[i], Own);
				this.SharedDetails.Add(new IdDetail(Title, Value, i > 0));
			}

			this.HasSharedDetails = this.SharedDetails.Count > 0;
		}

		/// <summary>
		/// Puts a line of "They will get" in words, with the names the other request pages use.
		/// </summary>
		/// <param name="Row">The line.</param>
		/// <param name="Own">The user's ID, for the values of the address and the organization.</param>
		/// <returns>The line's title, and the value shown under it, or null.</returns>
		private static (string Title, string? Value) Describe(SharedRow Row, LegalIdentity? Own)
		{
			string FirstName = Row.Names.Count > 0 ? Row.Names[0] : string.Empty;

			return Row.Kind switch
			{
				SharedRowKind.Name => (Text(nameof(AppResources.Name)), null),
				SharedRowKind.BirthDate => (Text(nameof(AppResources.PetitionSharedBirthDate)), null),
				SharedRowKind.PersonalNumber => (Text(nameof(AppResources.PersonalNumber)), null),
				SharedRowKind.Address => (Text(nameof(AppResources.Address)), JoinValues(Own, Row.Names)),
				SharedRowKind.Nationality => (Text(nameof(AppResources.Nationality)), null),
				SharedRowKind.Gender => (Text(nameof(AppResources.Gender)), null),
				SharedRowKind.Organization => (Text(nameof(AppResources.PetitionSharedOrganization)), JoinValues(Own, Row.Names)),
				SharedRowKind.PhoneAndEmail => (Text(nameof(AppResources.PetitionSharedPhoneAndEmail)), null),
				SharedRowKind.OtherDetails => (Text(nameof(AppResources.IdSharedOtherDetails)), null),
				SharedRowKind.AsRequested => (FirstName, null),
				SharedRowKind.Photo => (Text(nameof(AppResources.Photo)), Text(nameof(AppResources.IdSharedPhotoForAnHour))),
				SharedRowKind.AttachedFiles => (Text(nameof(AppResources.IdSharedAttachedFiles)),
					Text(nameof(AppResources.IdSharedFilesOnlyForAnHour))),
				SharedRowKind.PhotoAndFiles => (Text(nameof(AppResources.PetitionSharedPhotoAndFiles)),
					Text(nameof(AppResources.IdSharedFilesForAnHour))),
				_ => (ServiceRef.Localizer[nameof(AppResources.PetitionServerGetsWholeId), FirstName].Value, null)
			};
		}

		/// <summary>
		/// Gets a copy of an ID's identifier and properties without the ones whose names read as DOMAIN in any spelling, see
		/// <see cref="RequestorDomain.ReadsAsDomain"/>, so its holder is named without a domain the ID claims.
		/// </summary>
		/// <param name="Identity">The ID.</param>
		/// <returns>The copy, used only to name the holder and find them among the contacts.</returns>
		private static LegalIdentity WithoutDomainClaims(LegalIdentity Identity)
		{
			Property[] Properties = Identity.Properties ?? [];

			return new LegalIdentity()
			{
				Id = Identity.Id,
				Properties = [.. RequestorDomain.WithoutDomainClaims(Properties, Item => Item.Name)]
			};
		}

		/// <summary>
		/// Gets a text in the app's language.
		/// </summary>
		/// <param name="Key">The text's key.</param>
		/// <returns>The text.</returns>
		private static string Text(string Key)
		{
			return ServiceRef.Localizer[Key].Value;
		}

		/// <summary>
		/// Joins the values of some properties of the user's ID with commas, leaving out those it does not hold. A country is
		/// written by its name, not its code.
		/// </summary>
		/// <param name="Own">The user's ID.</param>
		/// <param name="Names">The properties' names, in order.</param>
		/// <returns>The joined values, or null when there are none.</returns>
		private static string? JoinValues(LegalIdentity? Own, IReadOnlyList<string> Names)
		{
			if (Own is null)
				return null;

			List<string> Parts = [];

			foreach (string Name in Names)
			{
				string Value = Own[Name]?.Trim() ?? string.Empty;
				if (Value.Length == 0)
					continue;

				if (Name is Constants.XmppProperties.Country or Constants.XmppProperties.OrgCountry)
					Value = ISO_3166_1.ToName(Value) ?? Value;

				Parts.Add(Value);
			}

			return Parts.Count > 0 ? string.Join(", ", Parts) : null;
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
	}
}
