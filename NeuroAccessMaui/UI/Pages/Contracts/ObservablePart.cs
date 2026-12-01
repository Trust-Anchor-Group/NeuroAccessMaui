using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Models;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.UI.Pages.Identity;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using NeuroAccessMaui.UI.Pages.Signatures.ClientSignature;
using Waher.Networking.XMPP.Contracts;
using Waher.Persistence;
using Waher.Persistence.Filters;

namespace NeuroAccessMaui.UI.Pages.Contracts.ObjectModel
{
	public partial class ObservablePart : ObservableObject, IDisposable
	{
		public ObservablePart(Part part)
		{
			this.Part = part;
		}

		public ObservablePart(Part part, ClientSignature signature)
		{
			this.Part = part;
			this.Signature = signature;
		}

		/// <summary>
		/// Initializes the part, setting properties which needs to be set asynchronosly. No identity petition is sent. When the
		/// identity is protected, the user can request it with <see cref="RequestIdentityCommand"/>.
		/// </summary>
		/// <param name="PreparedIdentity">The identity already looked up by the scanner, or <c>null</c> to look it up here.</param>
		/// <returns>A task representing part initialization.</returns>
		public async Task InitializeAsync(IdentityReference? PreparedIdentity = null)
		{
			// Set Friendly name before anything can go wrong
			await this.ShowFriendlyNameAsync();
			await this.LoadIdentityAsync(PreparedIdentity);
		}

		/// <summary>
		/// Shows the name the phone knows for the part, without asking the server. The identity can be looked up afterwards
		/// with <see cref="LoadIdentityAsync"/>.
		/// </summary>
		/// <returns>A task that completes when the name is shown.</returns>
		public async Task ShowFriendlyNameAsync()
		{
			string FriendlyName = await this.GetFriendlyNameAsync();
			await MainThread.InvokeOnMainThreadAsync(() => this.FriendlyName = FriendlyName);
		}

		/// <summary>
		/// Looks up the part's identity, and shows its name and whether it can be seen. No identity petition is sent.
		/// </summary>
		/// <param name="PreparedIdentity">The identity already looked up by the scanner, or <c>null</c> to look it up here.</param>
		/// <returns>A task that completes when the identity has been looked up.</returns>
		public async Task LoadIdentityAsync(IdentityReference? PreparedIdentity = null)
		{
			try
			{
				LegalIdentity? Identity = this.identity;

				if (Identity is null)
				{
					if (this.IsMe)
						Identity = ServiceRef.TagProfile.LegalIdentity;
					else
					{
						// The ID read, here or by the scanner, may be a copy kept with the contacts, so it names the part only
						// when it has the part's number and is found authentic.
						LegalIdentity? Read = PreparedIdentity is not null
							? PreparedIdentity.Identity
							: await ServiceRef.ContractOrchestratorService.TryGetLegalIdentity(this.LegalId, string.Empty);

						Identity = await this.CheckedIdentityAsync(Read);
					}
				}

				// A protected identity may still be known from the contact list, or at least the contact's address. A kept ID is
				// checked too, as an older version of the app kept IDs from chat messages without checking them.
				bool HasContactAddress = false;
				if (Identity is null)
				{
					ContactInfo? Info = await ContactInfo.FindByLegalId(this.LegalId);
					Identity = await this.CheckedIdentityAsync(Info?.LegalIdentity);
					HasContactAddress = !string.IsNullOrWhiteSpace(Info?.BareJid);
				}

				this.identity = Identity;
				string FriendlyName = await this.GetFriendlyNameAsync();

				// A request sent from another page, such as the one that created the contract, is still shown as sent.
				bool Requested = Identity is null && this.IsThirdParty &&
					ServiceRef.ContractOrchestratorService.IsIdentityRequestPending(this.LegalId);

				MainThread.BeginInvokeOnMainThread(() =>
				{
					this.FriendlyName = FriendlyName;
					this.hasContactAddress = HasContactAddress;

					if (this.identity is not null)
						this.IdentityState = PartIdentityState.Visible;
					else if (Requested)
						this.IdentityState = PartIdentityState.Requested;
					else if (this.IdentityState == PartIdentityState.Visible)
						this.IdentityState = PartIdentityState.NotVisible;
					else
						this.NotifyIdentityChanged();
				});
			}
			catch (Exception E)
			{
				ServiceRef.LogService.LogException(E);
			}
		}

		/// <summary>
		/// Shows the answer to an identity request on this part.
		/// </summary>
		/// <param name="e">The answer.</param>
		/// <returns>If the answer was for this part.</returns>
		public async Task<bool> ApplyIdentityAnswerAsync(IdentityPetitionAnsweredEventArgs e)
		{
			if (!string.Equals(e.LegalId, this.LegalId, StringComparison.OrdinalIgnoreCase))
				return false;

			// The answer counts only with the ID that was asked for, and only once that ID is found authentic, so a part is
			// never named by an ID that is not its own. Its state is shown wherever the ID is opened.
			LegalIdentity? Answered = await this.CheckedIdentityAsync(e.Accepted ? e.Identity : null);
			if (Answered is not null)
				this.identity = Answered;

			string FriendlyName = await this.GetFriendlyNameAsync();

			MainThread.BeginInvokeOnMainThread(() =>
			{
				this.FriendlyName = FriendlyName;

				if (this.identity is not null)
					this.IdentityState = PartIdentityState.Visible;
				else
					this.IdentityState = e.Accepted ? PartIdentityState.NotVisible : PartIdentityState.Declined;
			});

			return true;
		}

		/// <summary>
		/// Gets an ID for the part only when it has the part's number and is found authentic, now or before.
		/// </summary>
		/// <param name="Candidate">The ID, if any.</param>
		/// <returns>The ID, or null.</returns>
		private async Task<LegalIdentity?> CheckedIdentityAsync(LegalIdentity? Candidate)
		{
			if (Candidate is null || !string.Equals(Candidate.Id, this.LegalId, StringComparison.OrdinalIgnoreCase))
				return null;

			(IdCheck Check, DateTime _) = await ReceivedIdCheck.CheckAsync(Candidate);
			return IdCheckRules.ShowsDetails(Check) ? Candidate : null;
		}

		private void NotifyIdentityChanged()
		{
			this.OnPropertyChanged(nameof(this.HasIdentity));
			this.OnPropertyChanged(nameof(this.HasSentPetition));
			this.OnPropertyChanged(nameof(this.IsIdentityRequested));
			this.OnPropertyChanged(nameof(this.IsIdentityDeclined));
			this.OnPropertyChanged(nameof(this.CanRequestIdentity));
			this.OnPropertyChanged(nameof(this.CanRequestIdentityToInvite));
			this.OnPropertyChanged(nameof(this.CanSendProposal));
		}

		private async Task<string> GetFriendlyNameAsync()
		{
			try
			{
				if (this.IsMe)
					return ServiceRef.Localizer[nameof(AppResources.Me)];

				if (this.Part.LegalId == ServiceRef.TagProfile.TrustProviderId && !string.IsNullOrEmpty(ServiceRef.TagProfile.Domain))
					return ServiceRef.TagProfile.Domain;

				ContactInfo Info = await Database.FindFirstIgnoreRest<ContactInfo>(new FilterFieldEqualTo("LegalId", this.Part.LegalId));
				if (Info is not null && !string.IsNullOrEmpty(Info.FriendlyName))
					return Info.FriendlyName;

				if (this.identity is not null)
					return ContactInfo.GetFriendlyName(this.identity);

				if (Info is not null && !string.IsNullOrEmpty(Info.BareJid))
					return Info.BareJid;

				if (this.Signature is not null)
					return this.Signature.BareJid;
			}
			catch (Exception E)
			{
				ServiceRef.LogService.LogException(E);
				//log and use fallback
			}

			return this.LegalId;
		}
		#region Properties
		private LegalIdentity? identity;
		private bool hasContactAddress;

		/// <summary>
		/// The wrapped Part object
		/// </summary>
		public Part Part { get; }

		private ClientSignature? signature = null;
		public ClientSignature? Signature
		{
			get => this.signature;
			set
			{
				this.SetProperty(ref this.signature, value);
				this.OnPropertyChanged(nameof(this.HasSigned));
				this.OnPropertyChanged(nameof(this.CanViewSignature));
				this.OnPropertyChanged(nameof(this.CanSendProposal));
				this.OnPropertyChanged(nameof(this.CanRequestIdentityToInvite));
				this.OnPropertyChanged(nameof(this.SignedText));
				this.OnPropertyChanged(nameof(this.RowSpokenText));
				this.OpenSignatureCommand.NotifyCanExecuteChanged();
			}
		}

		public string LegalId => this.Part.LegalId;


		public string Role => this.Part.Role;

		/// <summary>
		/// The friendly name for the part
		/// Has to be initialized with <see cref="InitializeAsync"/>
		/// </summary>
		public string? FriendlyName
		{
			get => this.friendlyName;
			private set
			{
				if (this.SetProperty(ref this.friendlyName, value))
				{
					this.OnPropertyChanged(nameof(this.DisplayName));
					this.OnPropertyChanged(nameof(this.Initials));
					this.OnPropertyChanged(nameof(this.RowSpokenText));
				}
			}
		}
		private string? friendlyName = string.Empty;

		/// <summary>
		/// The name shown for the part in a list of people: "You" for the user, else the part's name.
		/// </summary>
		public string DisplayName => this.IsMe ? ServiceRef.Localizer[nameof(AppResources.ContractYou)] : this.FriendlyName ?? string.Empty;

		/// <summary>
		/// What the round mark next to the part's name shows: "You" for the user, else up to two initials of the name.
		/// </summary>
		public string Initials
		{
			get
			{
				if (this.IsMe)
					return ServiceRef.Localizer[nameof(AppResources.ContractYou)];

				string Letters = string.Concat((this.FriendlyName ?? string.Empty)
					.Split(' ', StringSplitOptions.RemoveEmptyEntries)
					.Where(Word => char.IsLetter(Word[0]))
					.Take(2)
					.Select(Word => char.ToUpper(Word[0], System.Globalization.CultureInfo.CurrentCulture)));

				return Letters.Length > 0 ? Letters : "?";
			}
		}

		/// <summary>
		/// When the part signed, such as "Signed 14 Nov", or that they haven't signed.
		/// </summary>
		public string SignedText => this.Signature is null
			? ServiceRef.Localizer[nameof(AppResources.ContractPartNotSigned)]
			: ServiceRef.Localizer[nameof(AppResources.ContractPartSignedOn), this.Signature.Timestamp.ToLocalTime().ToString("M", System.Globalization.CultureInfo.CurrentCulture)];

		/// <summary>
		/// If the user can see the part's identity, has asked to see it, or was refused.
		/// </summary>
		public PartIdentityState IdentityState
		{
			get => this.identityState;
			private set
			{
				if (this.SetProperty(ref this.identityState, value))
					this.NotifyIdentityChanged();
			}
		}
		private PartIdentityState identityState = PartIdentityState.NotVisible;

		/// <summary>
		/// The name of the contract, used in the purpose of an identity request.
		/// </summary>
		public string? ContractName { get; set; }

		/// <summary>
		/// If an identity request has been sent and not yet answered.
		/// </summary>
		public bool HasSentPetition => this.IsIdentityRequested;

		/// <summary>
		/// If an identity request has been sent and not yet answered.
		/// </summary>
		public bool IsIdentityRequested => this.IdentityState == PartIdentityState.Requested && !this.HasIdentity;

		/// <summary>
		/// If the owner declined to show their identity.
		/// </summary>
		public bool IsIdentityDeclined => this.IdentityState == PartIdentityState.Declined && !this.HasIdentity;

		/// <summary>
		/// If "Request identity" is offered for this part.
		/// </summary>
		public bool CanRequestIdentity => this.IsThirdParty && !this.HasIdentity && this.IdentityState != PartIdentityState.Requested;

		public bool IsMe => this.Part.LegalId == ServiceRef.TagProfile.LegalIdentity?.Id;
		public bool IsThirdParty => !this.IsMe;

		public bool HasIdentity => this.identity is not null;

		public bool HasSigned => this.Signature is not null;

		/// <summary>
		/// If "View signature" is offered for this part. Follows <see cref="ContractActionRules.CanViewSignature"/>.
		/// </summary>
		public bool CanViewSignature => ContractActionRules.CanViewSignature(this.Signature);

		public bool CanSendProposal => this.IsThirdParty && this.HasIdentity && !this.HasSigned && this.Role != "TrustProvider";

		/// <summary>
		/// If the user is offered to request the identity, since the part can't be invited without it. Contacts can be invited
		/// at their address, and parts set by the caller and the trust provider aren't invited this way.
		/// </summary>
		public bool CanRequestIdentityToInvite => this.CanRequestIdentity && !this.hasContactAddress && !this.HasSigned &&
			!this.IsPresetFromArgs && this.Role != "TrustProvider";

		/// <summary>
		/// True if this part was preselected via navigation args. It can be removed like any other part, but isn't offered an
		/// identity request for inviting.
		/// </summary>
		public bool IsPresetFromArgs
		{
			get => this.isPresetFromArgs;
			set
			{
				if (this.SetProperty(ref this.isPresetFromArgs, value))
				{
					this.OnPropertyChanged(nameof(this.CanRequestIdentityToInvite));
				}
			}
		}
		private bool isPresetFromArgs = false;

		/// <summary>
		/// Helper property for XAML: show the remove cross for "me" parts.
		/// </summary>
		public bool ShowRemoveAsMe => this.IsMe;

		/// <summary>
		/// Helper property for XAML: show the remove cross for third-party parts.
		/// </summary>
		public bool ShowRemoveAsThirdParty => this.IsThirdParty;

		#endregion

		/// <summary>
		/// Gets the messaging address from the participant's loaded legal identity.
		/// </summary>
		/// <returns>The identity's JID, or an empty string if it is unavailable.</returns>
		public string GetJid()
		{
			return this.identity?.GetJid() ?? string.Empty;
		}

		/// <summary>
		/// The part's ID, when the user can see it and it was found authentic, or null.
		/// </summary>
		public LegalIdentity? Identity => this.identity;

		/// <summary>
		/// What screen readers say for the part's row in a list of people: the name, the role, whether and when they signed,
		/// and what a tap does, such as "Anna Berg, Guarantor, Not signed. Show options".
		/// </summary>
		public string RowSpokenText => ServiceRef.Localizer[this.IsMe
			? nameof(AppResources.ContractPersonRowSpokenYou)
			: nameof(AppResources.ContractPersonRowSpoken), this.DisplayName, this.Role, this.SignedText];

		/// <summary>
		/// Gets the address to chat with the part at: from their ID, else from the contact list, else from their signature.
		/// </summary>
		/// <returns>The bare chat address, or null when none is known.</returns>
		public async Task<string?> GetChatAddressAsync()
		{
			string Jid = this.GetJid();
			if (!string.IsNullOrWhiteSpace(Jid))
				return Jid;

			try
			{
				ContactInfo? Info = await ContactInfo.FindByLegalId(this.LegalId);
				if (!string.IsNullOrWhiteSpace(Info?.BareJid))
					return Info.BareJid;
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}

			string? Signed = this.Signature?.BareJid;
			return string.IsNullOrWhiteSpace(Signed) ? null : Signed;
		}


		#region Commands
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task OpenIdentityAsync()
		{
			if (this.identity is not null)
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage), new ViewIdentityNavigationArgs(this.identity), Services.UI.BackMethod.Pop);
				return;
			}

			if (!this.CanRequestIdentity)
				return;

			// The request sheet says what asking sends, and asks.
			await this.RequestIdentityAsync();
		}

		/// <summary>
		/// Asks the owner of the part's identity to show it, and tells the user it was sent. The answer updates the part when it arrives.
		/// </summary>
		[RelayCommand(AllowConcurrentExecutions = false)]
		private async Task RequestIdentityAsync()
		{
			if (!await this.SendIdentityRequestAsync())
				return;

			await ServiceRef.UiService.DisplayAlert(
				ServiceRef.Localizer[nameof(AppResources.Petition)],
				ServiceRef.Localizer[nameof(AppResources.PetitionIdentitySent)],
				ServiceRef.Localizer[nameof(AppResources.Ok)]);
		}

		/// <summary>
		/// Asks the owner of the part's identity to show it. The answer updates the part when it arrives.
		/// </summary>
		/// <returns>If the request was sent. If not, the user has been told why.</returns>
		public async Task<bool> SendIdentityRequestAsync()
		{
			if (!this.CanRequestIdentity)
				return false;

			string? PetitionId = await ServiceRef.ContractOrchestratorService.RequestIdentityAsync(this.LegalId, this.IdentityRequestPurpose);
			if (PetitionId is null)
				return false;

			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				this.IdentityState = PartIdentityState.Requested;
			});

			return true;
		}

		/// <summary>
		/// The purpose sent with a request to see the part's identity.
		/// </summary>
		public string IdentityRequestPurpose => string.IsNullOrEmpty(this.ContractName)
			? ServiceRef.Localizer[nameof(AppResources.ForInclusionInContract)]
			: ServiceRef.Localizer[nameof(AppResources.IdentityRequestPurpose), this.ContractName];

		/// <summary>
		/// Shows that the part's identity has been asked for, after a request sent together with other parts' requests.
		/// </summary>
		public void ShowIdentityRequested()
		{
			MainThread.BeginInvokeOnMainThread(() => this.IdentityState = PartIdentityState.Requested);
		}

		[RelayCommand(AllowConcurrentExecutions = false, CanExecute = nameof(HasSigned))]
		private async Task OpenSignatureAsync()
		{
			if (this.Signature is not null)
			{
				await ServiceRef.NavigationService.GoToAsync(nameof(ClientSignaturePage),
					new ClientSignatureNavigationArgs(this.Signature, this.identity),
					Services.UI.BackMethod.Pop);
			}
		}
		#endregion

		private bool disposed = false;

		#region IDisposable Support
		public void Dispose()
		{
			this.Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing)
		{
			if (this.disposed)
				return;

			this.disposed = true;
		}
		#endregion
	}
}
