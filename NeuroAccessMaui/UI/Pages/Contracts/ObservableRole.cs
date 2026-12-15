using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Models;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI;
using NeuroAccessMaui.Services.UI.QR;
using NeuroAccessMaui.UI.Pages.Contacts.MyContacts;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Contracts.ObjectModel
{
	/// <summary>
	/// An observable object that wraps a <see cref="Waher.Networking.XMPP.Contracts.Role"/> object.
	/// This allows for easier binding in the UI.
	/// </summary>
	public partial class ObservableRole : ObservableObject
	{
		#region Constructor
		public ObservableRole(Role role)
		{
			this.Role = role;
			this.parts = new ObservableCollection<ObservablePart>();
		}


		#endregion

		#region Initialization
		/// <summary>
		/// Initializes the role in regards to a contract.
		/// E.g Sets the description of the role, with the contract language.
		/// </summary>
		/// <param name="contract"></param>
		/// <param name="WaitForIdentities">If the parts' identities are looked up before the method returns. When false,
		/// they are looked up in the background, and the parts update when they arrive.</param>
		public async Task InitializeAsync(Contract contract, bool WaitForIdentities = true)
		{
			try
			{
				// Set the description based on the contract language
				string UntrimmedDescription = await contract.ToPlainText(this.Role.Descriptions, contract.DeviceLanguage());
				this.Description = UntrimmedDescription.Trim();

				// Add the parts associated with the role
				if (contract.Parts is null)
					return;
				foreach (Part Part in contract.Parts)
				{
					if (Part.Role == this.Name)
					{
						await this.AddPart(Part.LegalId, WaitForIdentity: WaitForIdentities);
					}
				}
			}
			catch (Exception E)
			{
				ServiceRef.LogService.LogException(E);
			}
		}
		#endregion


		#region Properties
		/// <summary>
		/// The wrapped Role object
		/// </summary>
		public Role Role { get; }

		/// <summary>
		/// The parts associated with the role
		/// </summary>
		public ObservableCollection<ObservablePart> Parts
		{
			get => this.parts;
			private set => this.SetProperty(ref this.parts, value);
		}
		private ObservableCollection<ObservablePart> parts;

		/// <summary>
		/// The name of the role
		/// </summary>
		public string Name => this.Role.Name;

		/// <summary>
		/// The name of the contract, passed to the parts for the purpose of identity requests.
		/// </summary>
		public string? ContractName
		{
			get => this.contractName;
			set
			{
				this.contractName = value;

				foreach (ObservablePart Part in this.Parts)
					Part.ContractName = value;
			}
		}
		private string? contractName;

		/// <summary>
		/// The localized description of the role
		/// Has to be initialized with <see cref="InitializeAsync"/>
		/// </summary>
		public string Description
		{
			get => this.description;
			private set
			{
				if (this.SetProperty(ref this.description, value))
				{
					this.OnPropertyChanged(nameof(this.Label));
					this.OnPropertyChanged(nameof(this.InContract));
				}
			}
		}
		private string description = string.Empty;

		/// <summary>
		/// The role's description from the template, as an "In the contract" block, or null when the template gives none.
		/// </summary>
		public ContractPassage? InContract => ContractPassage.FromText(
			ServiceRef.Localizer[nameof(AppResources.ContractInTheContract)], this.Description);

		/// <summary>
		/// Label to display in the UI, defaults to Name if Description is not set.
		/// </summary>
		public string Label => string.IsNullOrEmpty(this.Description) ? this.Name : this.Description;

		/// <summary>
		/// Largest amount of signatures of this role required for a legally binding contract.
		/// </summary>
		public int MaxCount => this.Role.MaxCount;

		/// <summary>
		/// Smallest amount of signatures of this role required for a legally binding contract.
		/// </summary>
		public int MinCount => this.Role.MinCount;

		/// <summary>
		/// If the role has reached the maximum amount of parts.
		/// </summary>
		public bool HasReachedMaxCount => this.Parts.Count >= this.MaxCount;

		/// <summary>
		/// If the role has reached the minimum amount of parts.
		/// </summary>
		public bool HasReachedMinCount => this.Parts.Count >= this.MinCount;

		/// <summary>
		/// Number of signatures collected for the role.
		/// </summary>
		public int SignatureCount => this.Parts.Count(Part => Part.HasSigned);

		/// <summary>
		/// The signatures collected, out of the number required and allowed, as a localized text.
		/// </summary>
		public string SignaturesText
		{
			get
			{
				if (this.MinCount == this.MaxCount)
					return ServiceRef.Localizer[nameof(AppResources.RoleSignaturesFormat), this.SignatureCount, this.MaxCount];

				return ServiceRef.Localizer[nameof(AppResources.RoleSignaturesRangeFormat), this.SignatureCount, this.MinCount, this.MaxCount];
			}
		}

		/// <summary>
		/// If the role has no parts, neither listed nor signed.
		/// </summary>
		public bool HasNoParts => this.Parts.Count == 0;

		/// <summary>
		/// How many more parts the role needs, at least.
		/// </summary>
		public int MissingCount => Math.Max(0, this.MinCount - this.Parts.Count);

		/// <summary>
		/// If the role has the parts it needs.
		/// </summary>
		public bool IsComplete => this.MissingCount == 0;

		/// <summary>
		/// What the role still needs, such as "Needs 1 person", or "Done".
		/// </summary>
		public string NeedsText => this.MissingCount switch
		{
			0 => ServiceRef.Localizer[nameof(AppResources.ContractRoleDone)],
			1 => ServiceRef.Localizer[nameof(AppResources.ContractRoleNeedsOne)],
			_ => ServiceRef.Localizer[nameof(AppResources.ContractRoleNeedsMany), this.MissingCount]
		};

		/// <summary>
		/// The link that adds a part, such as "Choose who signs as Buyer".
		/// </summary>
		public string ChooseText => ServiceRef.Localizer[nameof(AppResources.ContractChooseWhoSignsAs), this.Name];

		/// <summary>
		/// Whether this role is selected for the next signature. The user can be named in several roles.
		/// </summary>
		[ObservableProperty]
		private bool isSelectedForSigning;

		/// <summary>
		/// If the user is a part in the role.
		/// </summary>
		public bool IsMyRole => this.Parts.Any(Part => Part.IsMe);

		/// <summary>
		/// True if user can select themselves for this role (not at max or already selected).
		/// </summary>
		public bool CanSelectMe
		{
			get
			{
				string? MyId = ServiceRef.TagProfile.LegalIdentity?.Id;
				bool AlreadySelected = !string.IsNullOrEmpty(MyId) && this.Parts.Any(p => p.LegalId == MyId);
				return AlreadySelected || !this.HasReachedMaxCount;
			}
		}

		/// <summary>
		/// If current user has selected to sign as this role. Toggling this will add/remove "Me" as a part,
		/// respecting MaxCount. Does nothing if no current LegalId is available.
		/// </summary>
		public bool IsSelectedByMe
		{
			get
			{
				string? MyId = ServiceRef.TagProfile.LegalIdentity?.Id;
				if (string.IsNullOrEmpty(MyId))
					return false;
				return this.Parts.Any(p => p.LegalId == MyId);
			}
			set
			{
				string? MyId = ServiceRef.TagProfile.LegalIdentity?.Id;
				if (string.IsNullOrEmpty(MyId))
				{
					// No identity selected; ignore.
					return;
				}

				bool CurrentlySelected = this.Parts.Any(p => p.LegalId == MyId);
				if (value == CurrentlySelected)
					return;

				if (value)
				{
					if (this.Parts.Count >= this.MaxCount)
					{
						// Cannot add, would exceed max. Simply ignore.
						return;
					}
					_ = this.AddPart(MyId, false);
				}
				else
				{
					this.RemovePart(MyId, false);
				}

				this.OnPropertyChanged();
			}
		}
		#endregion

		#region Methods
		/// <summary>
		/// Adds a part with a given LegalId to the role.
		/// </summary>
		/// <param name="LegalId">The identity to include in the role.</param>
		/// <param name="Notify">Whether to notify observers that the parts collection changed.</param>
		/// <param name="PresetFromArgs">Whether the participant was preset by navigation arguments.</param>
		/// <param name="PreparedIdentity">The identity already looked up by the scanner, if any.</param>
		/// <param name="WaitForIdentity">If the identity is looked up before the part is added. When false, the part is added
		/// with the name the phone knows, and the identity is looked up in the background.</param>
		/// <returns>A task representing participant initialization. No identity petition is sent.</returns>
		public async Task AddPart(string LegalId, bool Notify = true, bool PresetFromArgs = false,
			IdentityReference? PreparedIdentity = null, bool WaitForIdentity = true)
		{
			//Check if Part Exists
			if (this.Parts.Any(p => string.Equals(p.LegalId, LegalId, StringComparison.OrdinalIgnoreCase)))
				return;

			//Create Part
			Part Part = new() { LegalId = LegalId, Role = this.Name };
			ObservablePart ObservablePart = new ObservablePart(Part)
			{
				IsPresetFromArgs = PresetFromArgs,
				ContractName = this.ContractName
			};
			if (WaitForIdentity)
				await ObservablePart.InitializeAsync(PreparedIdentity);
			else
				await ObservablePart.ShowFriendlyNameAsync();

			//Notify changes
			TaskCompletionSource TaskCompletionSource = new();
			MainThread.BeginInvokeOnMainThread(() =>
			{
				ObservablePart.PropertyChanged += this.Part_PropertyChanged;
				this.Parts.Add(ObservablePart);
				this.OnPropertyChanged(nameof(this.HasReachedMaxCount));
				this.OnPropertyChanged(nameof(this.HasReachedMinCount));
				this.OnPropertyChanged(nameof(this.IsSelectedByMe));
				this.OnPartsChanged();
				if (Notify)
					this.OnPropertyChanged(nameof(this.Parts));
				TaskCompletionSource.SetResult();
			});
			await TaskCompletionSource.Task;

			if (!WaitForIdentity)
				_ = ObservablePart.LoadIdentityAsync(PreparedIdentity);
		}

		/// <summary>
		/// Adds a part object to the role.
		/// </summary>
		/// <param name="part">The part to add.</param>
		/// <param name="WaitForIdentity">If the identity is looked up before the part is added.</param>
		public async Task AddPart(Part part, bool WaitForIdentity = true)
		{
			await this.AddPart(part.LegalId, WaitForIdentity: WaitForIdentity);
		}

		/// <summary>
		/// Add a part from a signature, or mark the part as signed if it already exists.
		/// </summary>
		/// <param name="signature">The signature.</param>
		/// <param name="WaitForIdentity">If the identity is looked up before the method returns. When false, it is looked up
		/// in the background.</param>
		public async Task AddPart(ClientSignature signature, bool WaitForIdentity = true)
		{
			await this.AddPart(signature.LegalId, true, WaitForIdentity: WaitForIdentity);
			ObservablePart? Found = this.Parts.FirstOrDefault(p => p.LegalId == signature.LegalId);
			if (Found is not null)
			{
				await MainThread.InvokeOnMainThreadAsync(() =>
				{
					Found.Signature = signature;
					this.OnPartsChanged();
				});

				// The signature can give the part a name, such as its address.
				if (WaitForIdentity)
					await Found.InitializeAsync();
				else
					await Found.ShowFriendlyNameAsync();
			}
		}

		/// <summary>
		/// Removes a part with a given LegalId from the role.
		/// </summary>
		public void RemovePart(string LegalId, bool Notify = true)
		{
			ObservablePart? Part = this.Parts.FirstOrDefault(p => p.LegalId == LegalId);
			if (Part is not null)
			{
				MainThread.BeginInvokeOnMainThread(() =>
				{
					Part.PropertyChanged -= this.Part_PropertyChanged;
					this.Parts.Remove(Part);
					Part.Dispose();
					this.OnPropertyChanged(nameof(this.HasReachedMaxCount));
					this.OnPropertyChanged(nameof(this.HasReachedMinCount));
					this.OnPropertyChanged(nameof(this.IsSelectedByMe));
					this.OnPartsChanged();
					if (Notify)
						this.OnPropertyChanged(nameof(this.Parts));
				});
			}
		}

		/// <summary>
		/// Removes a part object from the role.
		/// </summary>
		public void RemovePart(Part part)
		{
			this.RemovePart(part.LegalId);
		}

		private void Part_PropertyChanged(object? Sender, PropertyChangedEventArgs e)
		{
			if (e.PropertyName == nameof(ObservablePart.FriendlyName))
				this.OnPropertyChanged(nameof(this.Parts));
		}

		/// <summary>
		/// Notifies the values that depend on the parts and their signatures. Called on the main thread.
		/// </summary>
		private void OnPartsChanged()
		{
			this.OnPropertyChanged(nameof(this.SignatureCount));
			this.OnPropertyChanged(nameof(this.SignaturesText));
			this.OnPropertyChanged(nameof(this.HasNoParts));
			this.OnPropertyChanged(nameof(this.IsMyRole));
			this.OnPropertyChanged(nameof(this.MissingCount));
			this.OnPropertyChanged(nameof(this.IsComplete));
			this.OnPropertyChanged(nameof(this.NeedsText));
		}

		[RelayCommand]
		private void RemovePart(ObservablePart? part)
		{
			if (part is null)
				return;
			this.RemovePart(part.LegalId);

		}
		#endregion

		#region Commands
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task AddPartFromContactsAsync()
		{
			TaskCompletionSource<ContactInfoModel?> Selected = new();
			ContactListNavigationArgs Args = new(this.ChooseText, Selected)
			{
				Subtitle = this.ContractName,
				OnlyDigitalIds = true,
				CanScanQrCode = true
			};

			await ServiceRef.NavigationService.GoToAsync(nameof(MyContactsPage), Args, BackMethod.Pop);

			ContactInfoModel? Contact = await Selected.Task;
			string? LegalId = Contact?.LegalId?.Value;
			if (!string.IsNullOrWhiteSpace(LegalId))
				await this.AddPart(LegalId);
		}

		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task AddPartFromQr()
		{
			IdentityReference? Scan = await QrCode.GetQrService().ScanIdentityAsync(nameof(AppResources.ScanQRCode));
			if (Scan is null)
				return;

			await this.AddPart(Scan.Identifier, PreparedIdentity: Scan);
		}
		#endregion
	}
}
