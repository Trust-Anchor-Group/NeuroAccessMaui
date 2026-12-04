using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Authentication;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.Services.UI.Photos;
using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.ObjectModels;
using Waher.Networking.XMPP;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionContract
{
	/// <summary>
	/// The view model to bind to when displaying petitioning of a contract in a view or page.
	/// </summary>
	public partial class PetitionContractViewModel : BaseViewModel
	{
		private readonly IAuthenticationService authenticationService = ServiceRef.Provider.GetRequiredService<IAuthenticationService>();

		private readonly ContractPetitionRequest? request;
		private readonly PhotosLoader photosLoader;

		/// <summary>
		/// Creates a new instance of the <see cref="PetitionContractViewModel"/> class.
		/// </summary>
		/// <param name="Args">Navigation arguments.</param>
		public PetitionContractViewModel(PetitionContractNavigationArgs? Args)
		{
			this.Photos = [];
			this.photosLoader = new PhotosLoader(this.Photos);

			if (Args?.Request is not null)
			{
				this.request = Args.Request;
				this.RequestorIdentity = Args.Request.RequestorIdentity;
				this.RequestedContract = Args.RequestedContract;
				this.Purpose = Args.Request.Purpose;
			}

			this.HasContract = this.RequestedContract is not null;
			this.IsContractMissing = !this.HasContract;
			this.ContractName = this.request?.ContractId;
		}

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			this.AssignProperties();

			if (this.RequestorIdentity?.Attachments is not null)
				this.LoadPhotos();

			await this.LoadNamesAsync();
		}

		/// <summary>
		/// Shows who sent the request, and which contract it is about, with the names the user knows them by.
		/// </summary>
		private async Task LoadNamesAsync()
		{
			try
			{
				string? RequestorName = null;

				if (this.RequestorIdentity is not null)
					RequestorName = ContactInfo.GetFriendlyName(this.RequestorIdentity);

				if (string.IsNullOrEmpty(RequestorName) && !string.IsNullOrEmpty(this.request?.RequestorFullJid))
					RequestorName = await ContactInfo.GetFriendlyName(XmppClient.GetBareJID(this.request.RequestorFullJid));

				string? ContractName = this.RequestedContract is not null ? await ContractModel.GetCategory(this.RequestedContract) : null;

				MainThread.BeginInvokeOnMainThread(() =>
				{
					this.RequestorName = RequestorName;

					if (!string.IsNullOrEmpty(ContractName))
						this.ContractName = ContractName;
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		private async void LoadPhotos()
		{
			try
			{
				if (this.RequestorIdentity?.Attachments is not null)
				{
					Photo? First = await this.photosLoader.LoadPhotos(this.RequestorIdentity, SignWith.LatestApprovedId);

					this.FirstPhotoSource = First?.Source;
					this.FirstPhotoRotation = First?.Rotation ?? 0;
				}
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex);
			}
		}

		/// <inheritdoc/>
		public override async Task OnDisposeAsync()
		{
			this.photosLoader.CancelLoadPhotos();

			await base.OnDisposeAsync();
		}

		/// <summary>
		/// The list of photos related to the contract being petitioned.
		/// </summary>
		public ObservableCollection<Photo> Photos { get; }

		/// <summary>
		/// The contract to display.
		/// </summary>
		public Contract? RequestedContract { get; private set; }

		/// <summary>
		/// Requestor Identity object
		/// </summary>
		public LegalIdentity? RequestorIdentity { get; private set; }

		/// <summary>
		/// The command to bind to for accepting the petition
		/// </summary>
		[RelayCommand]
		private async Task Accept()
		{
			if (this.request is null)
				return;

			string Details = ServiceRef.Localizer[nameof(AppResources.PetitionContractShareDetails), this.ContractName ?? this.request.ContractId.Value,
				this.RequestorName ?? this.request.RequestorFullJid];

			if (!await this.authenticationService.AuthenticateUserAsync(AuthenticationPurpose.AcceptPetitionRequest, true, Details))
				return;

			ContractPetitionRequest Request = this.request;
			bool Succeeded = await ServiceRef.NetworkService.TryRequest(() =>
				ServiceRef.ContractOrchestratorService.RespondToContractPetitionAsync(Request, true));

			if (Succeeded)
				await this.GoBack();
		}

		/// <summary>
		/// The command to bind to for declining the petition
		/// </summary>
		[RelayCommand]
		private async Task Decline()
		{
			if (this.request is null)
				return;

			ContractPetitionRequest Request = this.request;
			bool Succeeded = await ServiceRef.NetworkService.TryRequest(() =>
				ServiceRef.ContractOrchestratorService.RespondToContractPetitionAsync(Request, false));

			if (Succeeded)
				await this.GoBack();
		}

		/// <summary>
		/// Opens the requested contract, read-only, so the user can see what they are asked to share.
		/// </summary>
		[RelayCommand]
		private async Task ViewContract()
		{
			if (this.RequestedContract is null)
				return;

			await ServiceRef.ContractOrchestratorService.OpenContractAsync(this.RequestedContract, new ContractOpenOptions()
			{
				IsReadOnly = true
			});
		}

		/// <summary>
		/// The command to bind to for ignoring the petition
		/// </summary>
		[RelayCommand]
		private async Task Ignore()
		{
			await this.GoBack();
		}

		// Full name of requesting entity.
		public string FullName => ContactInfo.GetFullName(this.FirstName, this.MiddleNames, this.LastNames);

		#region Properties

		/// <summary>
		/// Created date of the contract
		/// </summary>
		[ObservableProperty]
		private DateTime? created;

		/// <summary>
		/// Updated date of the contract
		/// </summary>
		[ObservableProperty]
		private DateTime? updated;

		/// <summary>
		/// When the identity expires
		/// </summary>
		[ObservableProperty]
		private DateTime? expires;

		/// <summary>
		/// Legal id of the contract
		/// </summary>
		[ObservableProperty]
		private string? legalId;

		/// <summary>
		/// Network ID
		/// </summary>
		[ObservableProperty]
		private string? networkId;

		/// <summary>
		/// Current state of the contract
		/// </summary>
		[ObservableProperty]
		private IdentityState? state;

		/// <summary>
		/// From date (validity range) of the contract
		/// </summary>
		[ObservableProperty]
		private DateTime? from;

		/// <summary>
		/// To date (validity range) of the contract
		/// </summary>
		[ObservableProperty]
		private DateTime? to;

		/// <summary>
		/// First name of the contract
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(FullName))]
		private string? firstName;

		/// <summary>
		/// Middle name(s) of the contract
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(FullName))]
		private string? middleNames;

		/// <summary>
		/// Last name(s) of the contract
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(FullName))]
		private string? lastNames;

		/// <summary>
		/// Personal number of the contract
		/// </summary>
		[ObservableProperty]
		private string? personalNumber;

		/// <summary>
		/// Address of the contract
		/// </summary>
		[ObservableProperty]
		private string? address;

		/// <summary>
		/// Address (line 2) of the contract
		/// </summary>
		[ObservableProperty]
		private string? address2;

		/// <summary>
		/// Zip code of the contract
		/// </summary>
		[ObservableProperty]
		private string? zipCode;

		/// <summary>
		/// Area of the contract
		/// </summary>
		[ObservableProperty]
		private string? area;

		/// <summary>
		/// City of the contract
		/// </summary>
		[ObservableProperty]
		private string? city;

		/// <summary>
		/// Region of the contract
		/// </summary>
		[ObservableProperty]
		private string? region;

		/// <summary>
		/// Country code of the contract
		/// </summary>
		[ObservableProperty]
		private string? countryCode;

		/// <summary>
		/// Nationality (ISO code)
		/// </summary>
		[ObservableProperty]
		private string? nationalityCode;

		/// <summary>
		/// Gender
		/// </summary>
		[ObservableProperty]
		private string? gender;

		/// <summary>
		/// Birth Date
		/// </summary>
		[ObservableProperty]
		private DateTime? birthDate;

		/// <summary>
		/// The legal identity's organization name property
		/// </summary>
		[ObservableProperty]
		private string? orgName;

		/// <summary>
		/// The legal identity's organization number property
		/// </summary>
		[ObservableProperty]
		private string? orgNumber;

		/// <summary>
		/// The legal identity's organization department property
		/// </summary>
		[ObservableProperty]
		private string? orgDepartment;

		/// <summary>
		/// The legal identity's organization role property
		/// </summary>
		[ObservableProperty]
		private string? orgRole;

		/// <summary>
		/// The legal identity's organization address property
		/// </summary>
		[ObservableProperty]
		private string? orgAddress;

		/// <summary>
		/// The legal identity's organization address line 2 property
		/// </summary>
		[ObservableProperty]
		private string? orgAddress2;

		/// <summary>
		/// The legal identity's organization zip code property
		/// </summary>
		[ObservableProperty]
		private string? orgZipCode;

		/// <summary>
		/// The legal identity's organization area property
		/// </summary>
		[ObservableProperty]
		private string? orgArea;

		/// <summary>
		/// The legal identity's organization city property
		/// </summary>
		[ObservableProperty]
		private string? orgCity;

		/// <summary>
		/// The legal identity's organization region property
		/// </summary>
		[ObservableProperty]
		private string? orgRegion;

		/// <summary>
		/// The legal identity's organization country code property
		/// </summary>
		[ObservableProperty]
		private string? orgCountryCode;

		/// <summary>
		/// If organization information is available.
		/// </summary>
		[ObservableProperty]
		private bool hasOrg;

		/// <summary>
		/// If photos are available.
		/// </summary>
		[ObservableProperty]
		private bool hasPhotos;

		/// <summary>
		/// PhoneNr of the contract
		/// </summary>
		[ObservableProperty]
		private string? phoneNr;

		/// <summary>
		/// EMail of the contract
		/// </summary>
		[ObservableProperty]
		private string? eMail;

		/// <summary>
		/// Device-ID of the identity
		/// </summary>
		[ObservableProperty]
		private string? deviceId;

		/// <summary>
		/// Is the contract approved?
		/// </summary>
		[ObservableProperty]
		private bool isApproved;

		/// <summary>
		/// What's the purpose of the petition?
		/// </summary>
		[ObservableProperty]
		private string? purpose;

		/// <summary>
		/// The name of the person who sent the request.
		/// </summary>
		[ObservableProperty]
		private string? requestorName;

		/// <summary>
		/// The name of the requested contract, or its ID until the name is known.
		/// </summary>
		[ObservableProperty]
		private string? contractName;

		/// <summary>
		/// If the requested contract could be read.
		/// </summary>
		[ObservableProperty]
		private bool hasContract;

		/// <summary>
		/// If the requested contract couldn't be read.
		/// </summary>
		[ObservableProperty]
		private bool isContractMissing;

		/// <summary>
		/// Image source of the first photo in the identity of the requestor.
		/// </summary>
		[ObservableProperty]
		private ImageSource? firstPhotoSource;

		/// <summary>
		/// Rotation of the first photo in the identity of the requestor.
		/// </summary>
		[ObservableProperty]
		private int? firstPhotoRotation;

		#endregion

		private void AssignProperties()
		{
			if (this.RequestorIdentity is not null)
			{
				this.Created = this.RequestorIdentity.Created;
				this.Updated = this.RequestorIdentity.Updated.GetDateOrNullIfMinValue();
				this.Expires = this.RequestorIdentity.To.GetDateOrNullIfMinValue();
				this.LegalId = this.RequestorIdentity.Id;
				this.NetworkId = this.RequestorIdentity.GetJid();
				this.State = this.RequestorIdentity.State;
				this.From = this.RequestorIdentity.From.GetDateOrNullIfMinValue();
				this.To = this.RequestorIdentity.To.GetDateOrNullIfMinValue();
				// Shown with capitals where names have them; the ID keeps them as they are.
				this.FirstName = PersonName.Capitalize(this.RequestorIdentity[Constants.XmppProperties.FirstName]);
				this.MiddleNames = PersonName.Capitalize(this.RequestorIdentity[Constants.XmppProperties.MiddleNames], false);
				this.LastNames = PersonName.Capitalize(this.RequestorIdentity[Constants.XmppProperties.LastNames]);
				this.PersonalNumber = this.RequestorIdentity[Constants.XmppProperties.PersonalNumber];
				this.Address = this.RequestorIdentity[Constants.XmppProperties.Address];
				this.Address2 = this.RequestorIdentity[Constants.XmppProperties.Address2];
				this.ZipCode = this.RequestorIdentity[Constants.XmppProperties.ZipCode];
				this.Area = this.RequestorIdentity[Constants.XmppProperties.Area];
				this.City = this.RequestorIdentity[Constants.XmppProperties.City];
				this.Region = this.RequestorIdentity[Constants.XmppProperties.Region];
				this.CountryCode = this.RequestorIdentity[Constants.XmppProperties.Country];
				this.NationalityCode = this.RequestorIdentity[Constants.XmppProperties.Nationality];
				this.Gender = this.RequestorIdentity[Constants.XmppProperties.Gender];

				string BirthDayStr = this.RequestorIdentity[Constants.XmppProperties.BirthDay];
				string BirthMonthStr = this.RequestorIdentity[Constants.XmppProperties.BirthMonth];
				string BirthYearStr = this.RequestorIdentity[Constants.XmppProperties.BirthYear];

				if (!string.IsNullOrEmpty(BirthDayStr) && int.TryParse(BirthDayStr, out int BirthDay) &&
					!string.IsNullOrEmpty(BirthMonthStr) && int.TryParse(BirthMonthStr, out int BirthMonth) &&
					!string.IsNullOrEmpty(BirthYearStr) && int.TryParse(BirthYearStr, out int BirthYear))
				{
					try
					{
						this.BirthDate = new DateTime(BirthYear, BirthMonth, BirthDay);
					}
					catch (Exception ex)
					{
						ServiceRef.LogService.LogException(ex);
						this.BirthDate = null;
					}
				}

				this.OrgName = this.RequestorIdentity[Constants.XmppProperties.OrgName];
				this.OrgNumber = this.RequestorIdentity[Constants.XmppProperties.OrgNumber];
				this.OrgDepartment = this.RequestorIdentity[Constants.XmppProperties.OrgDepartment];
				this.OrgRole = this.RequestorIdentity[Constants.XmppProperties.OrgRole];
				this.OrgAddress = this.RequestorIdentity[Constants.XmppProperties.OrgAddress];
				this.OrgAddress2 = this.RequestorIdentity[Constants.XmppProperties.OrgAddress2];
				this.OrgZipCode = this.RequestorIdentity[Constants.XmppProperties.OrgZipCode];
				this.OrgArea = this.RequestorIdentity[Constants.XmppProperties.OrgArea];
				this.OrgCity = this.RequestorIdentity[Constants.XmppProperties.OrgCity];
				this.OrgRegion = this.RequestorIdentity[Constants.XmppProperties.OrgRegion];
				this.OrgCountryCode = this.RequestorIdentity[Constants.XmppProperties.OrgCountry];
				this.HasOrg =
					!string.IsNullOrEmpty(this.OrgName) ||
					!string.IsNullOrEmpty(this.OrgNumber) ||
					!string.IsNullOrEmpty(this.OrgDepartment) ||
					!string.IsNullOrEmpty(this.OrgRole) ||
					!string.IsNullOrEmpty(this.OrgAddress) ||
					!string.IsNullOrEmpty(this.OrgAddress2) ||
					!string.IsNullOrEmpty(this.OrgZipCode) ||
					!string.IsNullOrEmpty(this.OrgArea) ||
					!string.IsNullOrEmpty(this.OrgCity) ||
					!string.IsNullOrEmpty(this.OrgRegion) ||
					!string.IsNullOrEmpty(this.OrgCountryCode);
				this.HasPhotos = this.Photos.Count > 0;
				this.PhoneNr = this.RequestorIdentity[Constants.XmppProperties.Phone];
				this.EMail = this.RequestorIdentity[Constants.XmppProperties.EMail];
				this.DeviceId = this.RequestorIdentity[Constants.XmppProperties.DeviceId];
				this.IsApproved = this.RequestorIdentity.State == IdentityState.Approved;
			}
			else
			{
				this.Created = DateTime.MinValue;
				this.Updated = DateTime.MinValue;
				this.LegalId = Constants.NotAvailableValue;
				this.State = IdentityState.Compromised;
				this.From = null;
				this.To = null;
				this.FirstName = Constants.NotAvailableValue;
				this.MiddleNames = Constants.NotAvailableValue;
				this.LastNames = Constants.NotAvailableValue;
				this.PersonalNumber = Constants.NotAvailableValue;
				this.Address = Constants.NotAvailableValue;
				this.Address2 = Constants.NotAvailableValue;
				this.ZipCode = Constants.NotAvailableValue;
				this.Area = Constants.NotAvailableValue;
				this.City = Constants.NotAvailableValue;
				this.Region = Constants.NotAvailableValue;
				this.CountryCode = Constants.NotAvailableValue;
				this.NationalityCode = string.Empty;
				this.Gender = string.Empty;
				this.BirthDate = null;
				this.OrgName = Constants.NotAvailableValue;
				this.OrgNumber = Constants.NotAvailableValue;
				this.OrgDepartment = Constants.NotAvailableValue;
				this.OrgRole = Constants.NotAvailableValue;
				this.OrgAddress = Constants.NotAvailableValue;
				this.OrgAddress2 = Constants.NotAvailableValue;
				this.OrgZipCode = Constants.NotAvailableValue;
				this.OrgArea = Constants.NotAvailableValue;
				this.OrgCity = Constants.NotAvailableValue;
				this.OrgRegion = Constants.NotAvailableValue;
				this.OrgCountryCode = Constants.NotAvailableValue;
				this.HasOrg = false;
				this.HasPhotos = false;
				this.PhoneNr = Constants.NotAvailableValue;
				this.EMail = Constants.NotAvailableValue;
				this.DeviceId = Constants.NotAvailableValue;
				this.IsApproved = false;
			}
		}

		/// <summary>
		/// Copies Item to clipboard
		/// </summary>
		[RelayCommand]
		private async Task Copy(object Item)
		{
			try
			{
				if (Item is string Label)
				{
					if (Label == this.LegalId)
					{
						await Clipboard.SetTextAsync(Constants.UriSchemes.IotId + ":" + this.LegalId);
						await ServiceRef.UiService.DisplayAlert(
							ServiceRef.Localizer[nameof(AppResources.SuccessTitle)],
							ServiceRef.Localizer[nameof(AppResources.IdCopiedSuccessfully)]);
					}
					else
					{
						await Clipboard.SetTextAsync(Label);
						await ServiceRef.UiService.DisplayAlert(
							ServiceRef.Localizer[nameof(AppResources.SuccessTitle)],
							ServiceRef.Localizer[nameof(AppResources.TagValueCopiedToClipboard)]);
					}
				}
			}
			catch (Exception ex)
			{
				ServiceRef.LogService.LogException(ex);
				await ServiceRef.UiService.DisplayException(ex);
			}
		}
	}
}
