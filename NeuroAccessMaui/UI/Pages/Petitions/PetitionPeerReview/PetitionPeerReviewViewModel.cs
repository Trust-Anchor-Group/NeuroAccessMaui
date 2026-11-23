using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Data;
using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.Services.UI.Photos;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Contracts;
using Waher.Persistence;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionPeerReview
{
	/// <summary>
	/// View model for the page where the user confirms the details of someone who applies for an ID. The user is asked about
	/// one detail at a time; then gives three acknowledgements and signs once. The signature covers the whole application,
	/// so a detail that is wrong or unsure can only be answered with no.
	/// </summary>
	public partial class PetitionPeerReviewViewModel : BaseViewModel
	{
		private readonly IAuthenticationService authenticationService = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();
		private readonly PhotosLoader photosLoader;
		private readonly Dictionary<ReviewStep, string> values = [];
		private readonly PeerReviewChecklist checklist;
		private readonly string? requestorFullJid;
		private readonly string? requestedIdentityId;
		private readonly string? petitionId;
		private readonly byte[]? contentToSign;

		/// <summary>
		/// Creates the view model for a request to confirm someone's details.
		/// </summary>
		/// <param name="Args">Navigation arguments.</param>
		public PetitionPeerReviewViewModel(PetitionPeerReviewNavigationArgs? Args)
		{
			this.photosLoader = new PhotosLoader(this.Photos);

			if (Args is not null)
			{
				this.RequestorIdentity = Args.RequestorIdentity;
				this.requestorFullJid = Args.RequestorFullJid;
				this.requestedIdentityId = Args.RequestedIdentityId;
				this.petitionId = Args.PetitionId;
				this.contentToSign = Args.ContentToSign;
			}

			this.ReadDetails();

			List<ReviewStep> Present = [.. this.values.Keys];
			if (HasPhoto(this.RequestorIdentity))
				Present.Add(ReviewStep.Photo);

			this.checklist = new PeerReviewChecklist(Present);
			this.RequestorName = this.FullName();
			this.CanBeReviewed = PeerReviewPolicy.CanBeReviewed(
				this.RequestorIdentity?.Properties?.Select(Property => new KeyValuePair<string?, string?>(Property.Name, Property.Value)) ?? [],
				this.RequestorIdentity?.Attachments?.Select(Attachment => Attachment.ContentType) ?? [],
				Present);
			this.AlsoInApplication = this.OtherDetails();

			for (int i = 0; i < this.checklist.Details.Count; i++)
			{
				ReviewStep Step = this.checklist.Details[i];
				this.Items.Add(new PeerReviewItem(Step, TitleOf(Step), i > 0));
			}

			this.Items.Add(new PeerReviewItem(ReviewStep.Consent, ServiceRef.Localizer[nameof(AppResources.PeerReviewSignStep)], this.Items.Count > 0));
			this.Refresh();
		}

		/// <summary>
		/// The photos of the one who applies.
		/// </summary>
		public ObservableCollection<Photo> Photos { get; } = [];

		/// <summary>
		/// The application: the ID the one who applies wants approved.
		/// </summary>
		public LegalIdentity? RequestorIdentity { get; }

		/// <summary>
		/// The checklist: each detail, then the signature.
		/// </summary>
		public ObservableCollection<PeerReviewItem> Items { get; } = [];

		/// <summary>
		/// The name of the one who applies.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(Heading))]
		[NotifyPropertyChangedFor(nameof(Intro))]
		[NotifyPropertyChangedFor(nameof(ConfirmCorrectText))]
		[NotifyPropertyChangedFor(nameof(DoneText))]
		[NotifyPropertyChangedFor(nameof(DeclineText))]
		[NotifyPropertyChangedFor(nameof(QuestionText))]
		private string requestorName = string.Empty;

		/// <summary>
		/// A stable key that picks the colour of their avatar.
		/// </summary>
		[ObservableProperty]
		private string? requestorColorKey;

		/// <summary>
		/// Their photo, once loaded.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsPhotoLoading))]
		[NotifyCanExecuteChangedFor(nameof(YesCommand))]
		private ImageSource? requestorPhoto;

		/// <summary>
		/// The step the user is at.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsAsking))]
		[NotifyPropertyChangedFor(nameof(IsConsent))]
		[NotifyPropertyChangedFor(nameof(IsDone))]
		[NotifyPropertyChangedFor(nameof(IsPhotoStep))]
		[NotifyPropertyChangedFor(nameof(IsPhotoLoading))]
		[NotifyPropertyChangedFor(nameof(QuestionText))]
		[NotifyPropertyChangedFor(nameof(CurrentValue))]
		[NotifyPropertyChangedFor(nameof(HasCurrentValue))]
		[NotifyPropertyChangedFor(nameof(CanStepBack))]
		[NotifyPropertyChangedFor(nameof(IsNotDone))]
		[NotifyCanExecuteChangedFor(nameof(YesCommand))]
		private ReviewStep currentStep;

		/// <summary>
		/// The progress, from 0 to 1, as the bar at the top shows it.
		/// </summary>
		[ObservableProperty]
		private double progress;

		/// <summary>
		/// The progress in words: "3 of 6 details checked".
		/// </summary>
		[ObservableProperty]
		private string progressText = string.Empty;

		/// <summary>
		/// If the user acknowledges they are responsible for what they confirm.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(SignCommand))]
		private bool acknowledgeResponsibility;

		/// <summary>
		/// If the user consents to their ID being linked to the reviewed one as its reviewer.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(SignCommand))]
		private bool consentProcessing;

		/// <summary>
		/// If the user confirms that the details are correct.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(SignCommand))]
		private bool confirmCorrect;

		/// <summary>
		/// If an answer is being sent.
		/// </summary>
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(SignCommand))]
		[NotifyCanExecuteChangedFor(nameof(DeclineCommand))]
		private bool isAnswering;

		/// <summary>
		/// The page's heading: "Confirm the details of Johan Ek".
		/// </summary>
		public string Heading => ServiceRef.Localizer[nameof(AppResources.PeerReviewHeading), this.RequestorName];

		/// <summary>
		/// The line under the heading, which says why the user is asked.
		/// </summary>
		public string Intro => ServiceRef.Localizer[nameof(AppResources.PeerReviewIntro), this.RequestorName];

		/// <summary>
		/// The quiet "No" at the end: "I don't know Johan Ek, say no".
		/// </summary>
		public string DeclineText => ServiceRef.Localizer[nameof(AppResources.PeerReviewDontKnow), this.RequestorName];

		/// <summary>
		/// If the page can show everything the application holds, and there is a detail to confirm. If not, the user can only
		/// say no, see <see cref="PeerReviewPolicy"/>.
		/// </summary>
		public bool CanBeReviewed { get; }

		/// <summary>
		/// If the user can only say no, because the page cannot show the whole application or there is nothing to confirm.
		/// </summary>
		public bool CannotBeReviewed => !this.CanBeReviewed && !this.IsDone;

		/// <summary>
		/// The details the application holds besides those confirmed one at a time, such as the phone number and email address,
		/// one per line. They are part of what the user signs, so the page shows them before the signature.
		/// </summary>
		public string AlsoInApplication { get; }

		/// <summary>
		/// If the application holds other details to show before the signature.
		/// </summary>
		public bool HasAlsoInApplication => this.AlsoInApplication.Length > 0;

		/// <summary>
		/// If the user is asked about a detail now.
		/// </summary>
		public bool IsAsking => this.CanBeReviewed && this.CurrentStep < ReviewStep.Consent;

		/// <summary>
		/// If the user is at the acknowledgements and the signature.
		/// </summary>
		public bool IsConsent => this.CanBeReviewed && this.CurrentStep == ReviewStep.Consent;

		/// <summary>
		/// If the review has been signed and sent.
		/// </summary>
		public bool IsDone => this.CurrentStep == ReviewStep.Approved;

		/// <summary>
		/// If the review has not been sent yet.
		/// </summary>
		public bool IsNotDone => !this.IsDone;

		/// <summary>
		/// If the user is asked about the photo now.
		/// </summary>
		public bool IsPhotoStep => this.CurrentStep == ReviewStep.Photo;

		/// <summary>
		/// If the photo is asked about, but not loaded yet.
		/// </summary>
		public bool IsPhotoLoading => this.IsPhotoStep && this.RequestorPhoto is null;

		/// <summary>
		/// The question about the current detail, such as "Is this the right address for Johan Ek?".
		/// </summary>
		public string QuestionText => this.CurrentStep switch
		{
			ReviewStep.Photo => ServiceRef.Localizer[nameof(AppResources.PeerReviewQuestionPhoto), this.RequestorName],
			ReviewStep.Name => ServiceRef.Localizer[nameof(AppResources.PeerReviewQuestionName), this.RequestorName],
			ReviewStep.Pnr => ServiceRef.Localizer[nameof(AppResources.PeerReviewQuestionPnr), this.RequestorName],
			ReviewStep.Nationality => ServiceRef.Localizer[nameof(AppResources.PeerReviewQuestionNationality), this.RequestorName],
			ReviewStep.BirthDate => ServiceRef.Localizer[nameof(AppResources.PeerReviewQuestionBirthDate), this.RequestorName],
			ReviewStep.Gender => ServiceRef.Localizer[nameof(AppResources.PeerReviewQuestionGender), this.RequestorName],
			ReviewStep.PersonalAddressInfo => ServiceRef.Localizer[nameof(AppResources.PeerReviewQuestionAddress), this.RequestorName],
			ReviewStep.OrganizationalInfo => ServiceRef.Localizer[nameof(AppResources.PeerReviewQuestionOrganization), this.RequestorName],
			_ => string.Empty
		};

		/// <summary>
		/// The current detail as the application states it, or null for the photo.
		/// </summary>
		public string? CurrentValue => this.values.TryGetValue(this.CurrentStep, out string? Value) ? Value : null;

		/// <summary>
		/// If the current detail is a text.
		/// </summary>
		public bool HasCurrentValue => !string.IsNullOrEmpty(this.CurrentValue);

		/// <summary>
		/// The first acknowledgement.
		/// </summary>
		public string AcknowledgeText => ServiceRef.Localizer[nameof(AppResources.PeerReviewAcknowledgeResponsibilityText)];

		/// <summary>
		/// The second acknowledgement.
		/// </summary>
		public string ConsentText => ServiceRef.Localizer[nameof(AppResources.PeerReviewConsentProcessingText)];

		/// <summary>
		/// The third acknowledgement.
		/// </summary>
		public string ConfirmCorrectText => ServiceRef.Localizer[nameof(AppResources.PeerReviewConfirmCorrectText), this.RequestorName];

		/// <summary>
		/// What the page says once the review is sent.
		/// </summary>
		public string DoneText => ServiceRef.Localizer[nameof(AppResources.ReviewApproved), this.RequestorName];

		/// <summary>
		/// If a confirmed detail can be asked again.
		/// </summary>
		public bool CanStepBack => !this.IsDone && this.checklist.ConfirmedCount > 0;

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			try
			{
				await this.UpdateStoredIdentityAsync();

				RequestorInfo Requestor = await RequestorInfo.ResolveAsync(this.RequestorIdentity, this.requestorFullJid);
				MainThread.BeginInvokeOnMainThread(() =>
				{
					this.RequestorColorKey = Requestor.ColorKey;
					if (string.IsNullOrWhiteSpace(this.RequestorName))
						this.RequestorName = Requestor.Name;
				});

				LegalIdentity? RequestorId = this.RequestorIdentity;
				if (RequestorId?.Attachments is not null)
				{
					Photo? First = await this.photosLoader.LoadPhotos(RequestorId, SignWith.LatestApprovedId);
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
		/// Goes back one detail, or closes the page when there is none. The request stays under Needs you until answered.
		/// </summary>
		public override async Task GoBack()
		{
			if (this.CanStepBack && this.checklist.StepBack())
			{
				this.Refresh();
				return;
			}

			await base.GoBack();
		}

		/// <summary>
		/// Closes the page. The user can finish later: the request stays under Needs you until it is answered.
		/// </summary>
		[RelayCommand]
		private Task CloseAsync()
		{
			return ServiceRef.NavigationService.GoBackAsync();
		}

		/// <summary>
		/// If the current detail can be confirmed: it is shown, so a photo must have loaded.
		/// </summary>
		public bool CanConfirm => this.IsAsking && !this.IsPhotoLoading;

		/// <summary>
		/// Confirms the current detail, and asks about the next.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanConfirm))]
		private void Yes()
		{
			if (this.checklist.Confirm(this.CurrentStep))
				this.Refresh();
		}

		/// <summary>
		/// If the user can sign: every detail confirmed and all three acknowledgements given.
		/// </summary>
		public bool CanSign => !this.IsAnswering && this.contentToSign is not null && this.IsConsent &&
			this.AcknowledgeResponsibility && this.ConsentProcessing && this.ConfirmCorrect;

		/// <summary>
		/// Signs the whole application and sends the review, once the user has confirmed with the PIN or a strong fingerprint
		/// or face check.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanSign))]
		private async Task SignAsync()
		{
			this.checklist.AcknowledgeResponsibility = this.AcknowledgeResponsibility;
			this.checklist.ConsentProcessing = this.ConsentProcessing;
			this.checklist.ConfirmCorrect = this.ConfirmCorrect;

			if (!this.checklist.CanSign)
				return;

			string Details = ServiceRef.Localizer[nameof(AppResources.PeerReviewHeading), this.RequestorName];
			if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.AcceptPeerReview, true, Details))
				return;

			if (await this.SendAnswerAsync(true) && this.checklist.MarkSigned())
				this.Refresh();
		}

		/// <summary>
		/// If the user can say no.
		/// </summary>
		public bool CanDecline => !this.IsAnswering && !this.IsDone && this.contentToSign is not null;

		/// <summary>
		/// Says no: a detail is wrong, the user is not sure, or does not know the one who applies. Nothing is signed, because
		/// the server reads the signature only on a yes, so no PIN is asked for, as with the other requests.
		/// </summary>
		[RelayCommand(CanExecute = nameof(CanDecline))]
		private async Task DeclineAsync()
		{
			if (await this.SendAnswerAsync(false))
				await ServiceRef.NavigationService.GoBackAsync();
		}

		/// <summary>
		/// Sends the answer, with the application signed when the user confirms it, and marks the request answered so it leaves
		/// Needs you everywhere.
		/// </summary>
		/// <param name="Approve">If the user confirms the details.</param>
		/// <returns>If the answer was sent.</returns>
		private async Task<bool> SendAnswerAsync(bool Approve)
		{
			byte[]? Content = this.contentToSign;
			string PetitionId = this.petitionId ?? string.Empty;
			string RequestorFullJid = this.requestorFullJid ?? string.Empty;
			string RequestedIdentityId = this.requestedIdentityId ?? string.Empty;

			if (Content is null || PetitionId.Length == 0 || RequestorFullJid.Length == 0)
				return false;

			this.IsAnswering = true;
			try
			{
				bool Succeeded = await ServiceRef.NetworkService.TryRequest(async () =>
				{
					byte[] Signature = Approve ? await ServiceRef.XmppService.Sign(Content, SignWith.LatestApprovedId) : [];

					await ServiceRef.XmppService.SendPetitionSignatureResponse(RequestedIdentityId, Content, Signature, PetitionId,
						RequestorFullJid, Approve);
				});

				if (Succeeded)
				{
					try
					{
						await ServiceRef.Provider.GetRequiredService<INotificationServiceV2>().MarkAnsweredAsync(NotificationRequestKind.PeerReview,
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

		/// <summary>
		/// Shows the step the user is at, the progress, and the state of each line of the checklist.
		/// </summary>
		private void Refresh()
		{
			ReviewStep Current = this.checklist.Current;

			foreach (PeerReviewItem Item in this.Items)
			{
				Item.IsDone = Item.Step == ReviewStep.Consent ? this.checklist.IsSigned : this.checklist.IsConfirmed(Item.Step);
				Item.IsCurrent = Item.Step == Current;
			}

			this.CurrentStep = Current;
			this.Progress = this.checklist.Total == 0 ? 1 : (double)this.checklist.ConfirmedCount / this.checklist.Total;
			this.ProgressText = ServiceRef.Localizer[nameof(AppResources.PeerReviewProgress), this.checklist.ConfirmedCount, this.checklist.Total];
			this.OnPropertyChanged(nameof(this.CanStepBack));
			this.SignCommand.NotifyCanExecuteChanged();
			this.DeclineCommand.NotifyCanExecuteChanged();
		}

		/// <summary>
		/// Reads the details the application holds, as the page shows them.
		/// </summary>
		private void ReadDetails()
		{
			LegalIdentity? Identity = this.RequestorIdentity;
			if (Identity is null)
				return;

			string Name = this.FullName();
			if (Name.Length > 0)
				this.values[ReviewStep.Name] = Name;

			string PersonalNumber = Identity[Constants.XmppProperties.PersonalNumber]?.Trim() ?? string.Empty;
			if (PersonalNumber.Length > 0)
				this.values[ReviewStep.Pnr] = PersonalNumber;

			string Nationality = Identity[Constants.XmppProperties.Nationality]?.Trim() ?? string.Empty;
			if (Nationality.Length > 0)
				this.values[ReviewStep.Nationality] = CountryName(Nationality);

			DateTime? BirthDate = BirthDateOf(Identity);
			if (BirthDate.HasValue)
				this.values[ReviewStep.BirthDate] = BirthDate.Value.ToString("D", CultureInfo.CurrentCulture);

			string Gender = Identity[Constants.XmppProperties.Gender]?.Trim() ?? string.Empty;
			if (Gender.Length > 0)
			{
				this.values[ReviewStep.Gender] = ISO_5218.LetterToGender(Gender, out ISO_5218_Gender? Iso) && Iso is not null
					? ServiceRef.Localizer[Iso.LocalizedNameId]
					: Gender;
			}

			string Address = Lines(Identity, Constants.XmppProperties.Address, Constants.XmppProperties.Address2,
				Constants.XmppProperties.Area);
			string Place = Join(" ", Identity[Constants.XmppProperties.ZipCode], Identity[Constants.XmppProperties.City]);
			string Country = Identity[Constants.XmppProperties.Country]?.Trim() ?? string.Empty;
			string FullAddress = Join("\n", Address, Place, Identity[Constants.XmppProperties.Region],
				Country.Length > 0 ? CountryName(Country) : null);
			if (FullAddress.Length > 0)
				this.values[ReviewStep.PersonalAddressInfo] = FullAddress;

			string Organization = Lines(Identity, Constants.XmppProperties.OrgName, Constants.XmppProperties.OrgNumber,
				Constants.XmppProperties.OrgRole, Constants.XmppProperties.OrgDepartment, Constants.XmppProperties.OrgAddress,
				Constants.XmppProperties.OrgAddress2, Constants.XmppProperties.OrgArea);
			string OrgPlace = Join(" ", Identity[Constants.XmppProperties.OrgZipCode], Identity[Constants.XmppProperties.OrgCity]);
			string OrgCountry = Identity[Constants.XmppProperties.OrgCountry]?.Trim() ?? string.Empty;
			string FullOrganization = Join("\n", Organization, OrgPlace, Identity[Constants.XmppProperties.OrgRegion],
				OrgCountry.Length > 0 ? CountryName(OrgCountry) : null);
			if (FullOrganization.Length > 0)
				this.values[ReviewStep.OrganizationalInfo] = FullOrganization;
		}

		/// <summary>
		/// Gets the full name on the application, as the finished ID will show it: its full name when it has one, else its
		/// first, middle and last names. <see cref="PeerReviewPolicy"/> makes sure the two agree.
		/// </summary>
		/// <returns>The name, or an empty text.</returns>
		private string FullName()
		{
			if (this.RequestorIdentity is null)
				return string.Empty;

			string? Full = this.RequestorIdentity[Constants.XmppProperties.FullName]?.Trim();
			return string.IsNullOrEmpty(Full) ? ContactInfo.GetFullName(this.RequestorIdentity).Trim() : Full;
		}

		/// <summary>
		/// Gets the title of a line of the checklist.
		/// </summary>
		/// <param name="Step">The detail.</param>
		/// <returns>The title.</returns>
		private static string TitleOf(ReviewStep Step)
		{
			return Step switch
			{
				ReviewStep.Photo => ServiceRef.Localizer[nameof(AppResources.Photo)],
				ReviewStep.Name => ServiceRef.Localizer[nameof(AppResources.Name)],
				ReviewStep.Pnr => ServiceRef.Localizer[nameof(AppResources.PersonalNumber)],
				ReviewStep.Nationality => ServiceRef.Localizer[nameof(AppResources.Nationality)],
				ReviewStep.BirthDate => ServiceRef.Localizer[nameof(AppResources.PetitionSharedBirthDate)],
				ReviewStep.Gender => ServiceRef.Localizer[nameof(AppResources.Gender)],
				ReviewStep.PersonalAddressInfo => ServiceRef.Localizer[nameof(AppResources.Address)],
				ReviewStep.OrganizationalInfo => ServiceRef.Localizer[nameof(AppResources.PetitionSharedOrganization)],
				_ => string.Empty
			};
		}

		/// <summary>
		/// Gets the details the application holds besides those confirmed one at a time: the phone number, email address,
		/// chat address and device, each on its own line with its label.
		/// </summary>
		/// <returns>The details, or an empty text.</returns>
		private string OtherDetails()
		{
			LegalIdentity? Identity = this.RequestorIdentity;
			if (Identity is null)
				return string.Empty;

			List<string> Result = [];
			AddLine(Result, ServiceRef.Localizer[nameof(AppResources.PhoneNr)], Identity[Constants.XmppProperties.Phone]);
			AddLine(Result, ServiceRef.Localizer[nameof(AppResources.PeerReviewEmailAddress)], Identity[Constants.XmppProperties.EMail]);
			AddLine(Result, ServiceRef.Localizer[nameof(AppResources.ContactChatAddress)], Identity[Constants.XmppProperties.Jid]);
			AddLine(Result, ServiceRef.Localizer[nameof(AppResources.DeviceID)], Identity[Constants.XmppProperties.DeviceId]);

			return string.Join("\n", Result);
		}

		/// <summary>
		/// Adds a labelled line, unless the value is empty.
		/// </summary>
		/// <param name="Result">The lines.</param>
		/// <param name="Label">The label.</param>
		/// <param name="Value">The value.</param>
		private static void AddLine(List<string> Result, string Label, string? Value)
		{
			if (!string.IsNullOrWhiteSpace(Value))
				Result.Add(Label + ": " + Value.Trim());
		}

		/// <summary>
		/// Gets if an application has a photo.
		/// </summary>
		/// <param name="Identity">The application.</param>
		/// <returns>If it has an image attachment.</returns>
		private static bool HasPhoto(LegalIdentity? Identity)
		{
			return Identity?.Attachments?.Any(Attachment => Attachment.ContentType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ?? false) ?? false;
		}

		/// <summary>
		/// Gets the date of birth on an application.
		/// </summary>
		/// <param name="Identity">The application.</param>
		/// <returns>The date, or null if it is missing or not a date.</returns>
		private static DateTime? BirthDateOf(LegalIdentity Identity)
		{
			if (!int.TryParse(Identity[Constants.XmppProperties.BirthDay], out int Day) ||
				!int.TryParse(Identity[Constants.XmppProperties.BirthMonth], out int Month) ||
				!int.TryParse(Identity[Constants.XmppProperties.BirthYear], out int Year))
			{
				return null;
			}

			try
			{
				return new DateTime(Year, Month, Day);
			}
			catch (ArgumentOutOfRangeException)
			{
				return null;
			}
		}

		/// <summary>
		/// Gets a country's name from its code.
		/// </summary>
		/// <param name="Code">The ISO 3166-1 code.</param>
		/// <returns>The name, or the code if it is not known.</returns>
		private static string CountryName(string Code)
		{
			return ISO_3166_1.TryGetCountryByCode(Code, out ISO_3166_Country? Country) && Country is not null ? Country.Name : Code;
		}

		/// <summary>
		/// Puts the values of some properties of an application on lines of their own, leaving out those it does not hold.
		/// </summary>
		/// <param name="Identity">The application.</param>
		/// <param name="Names">The properties' names, in order.</param>
		/// <returns>The lines, or an empty text.</returns>
		private static string Lines(LegalIdentity Identity, params string[] Names)
		{
			return Join("\n", [.. Names.Select(Name => Identity[Name])]);
		}

		/// <summary>
		/// Joins the texts that are not blank.
		/// </summary>
		/// <param name="Separator">What goes between them.</param>
		/// <param name="Parts">The texts.</param>
		/// <returns>The joined texts, or an empty text.</returns>
		private static string Join(string Separator, params string?[] Parts)
		{
			return string.Join(Separator, Parts.Where(Part => !string.IsNullOrWhiteSpace(Part)).Select(Part => Part!.Trim()));
		}

		/// <summary>
		/// Keeps a stored contact's ID up to date with a newer approved ID that came with the request.
		/// </summary>
		private async Task UpdateStoredIdentityAsync()
		{
			if (this.RequestorIdentity is null || string.IsNullOrEmpty(this.requestorFullJid))
				return;

			ContactInfo Info = await ContactInfo.FindByBareJid(XmppClient.GetBareJID(this.requestorFullJid));

			if (Info is not null &&
				(Info.LegalIdentity is null || (
				Info.LegalId != this.RequestorIdentity.Id &&
				Info.LegalIdentity.Created < this.RequestorIdentity.Created &&
				this.RequestorIdentity.State == IdentityState.Approved)))
			{
				Info.LegalId = this.RequestorIdentity.Id;
				Info.LegalIdentity = this.RequestorIdentity;
				Info.FriendlyName = ContactInfo.GetFriendlyName(this.RequestorIdentity);

				await Database.Update(Info);
				await Database.Provider.Flush();
			}
		}
	}
}
