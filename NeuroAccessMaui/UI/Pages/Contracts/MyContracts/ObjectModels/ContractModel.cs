using System.ComponentModel;
using System.Globalization;
using System.Text;
using NeuroAccessMaui.Extensions;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Contacts;
using NeuroAccessMaui.Services.Contracts;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Converters;
using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model;
using Waher.Content.Markdown;
using Waher.Networking.XMPP.Contracts;
using Waher.Networking.XMPP.Contracts.HumanReadable;
using Waher.Networking.XMPP.Contracts.HumanReadable.BlockElements;
using Waher.Networking.XMPP.Contracts.HumanReadable.InlineElements;

namespace NeuroAccessMaui.UI.Pages.Contracts.MyContracts.ObjectModels
{
	/// <summary>
	/// The data model for a row in the list of contracts or templates.
	/// </summary>
	public class ContractModel : IUniqueItem, INotifyPropertyChanged, IListCardItem
	{
		private readonly string contractId;
		private ContractReference contractRef;
		private string? inviterName;
		private string? inviterLookedUp;

		/// <summary>
		/// The data model for a row in the list of contracts or templates.
		/// </summary>
		/// <param name="ContractRef">The stored contract.</param>
		public ContractModel(ContractReference ContractRef)
		{
			this.contractRef = ContractRef;
			this.contractId = ContractRef.ContractId?.Value ?? string.Empty;
			this.LookUpInviter();
		}

		/// <summary>
		/// Gets a displayable name for a contract.
		/// </summary>
		/// <param name="Contract">Contract</param>
		/// <returns>Displayable Name</returns>
		public static async Task<string> GetName(Contract? Contract)
		{
			if (Contract?.Parts is null)
				return string.Empty;

			Dictionary<string, ClientSignature> Signatures = [];
			string? MyLegalId = ServiceRef.TagProfile.LegalIdentity?.Id;
			StringBuilder? StringBuilder = null;

			if (Contract.ClientSignatures is not null)
			{
				foreach (ClientSignature Signature in Contract.ClientSignatures)
					Signatures[Signature.LegalId] = Signature;
			}

			foreach (Part Part in Contract.Parts)
			{
				if (string.Equals(Part.LegalId, MyLegalId, StringComparison.OrdinalIgnoreCase) ||
					 (Signatures.TryGetValue(Part.LegalId, out ClientSignature? PartSignature) &&
					 string.Equals(PartSignature.BareJid, ServiceRef.XmppService.BareJid, StringComparison.OrdinalIgnoreCase)))
				{
					continue;   // Self
				}

				string FriendlyName = await ContactInfo.GetFriendlyName(Part.LegalId);

				if (StringBuilder is null)
					StringBuilder = new StringBuilder(FriendlyName);
				else
				{
					StringBuilder.Append(", ");
					StringBuilder.Append(FriendlyName);
				}
			}

			return StringBuilder?.ToString() ?? string.Empty;
		}

		/// <summary>
		/// Gets the category of a contract
		/// </summary>
		/// <param name="Contract">Contract</param>
		/// <returns>Contract Category</returns>
		public static async Task<string?> GetCategory(Contract Contract)
		{
			HumanReadableText[] Localizations = Contract.ForHumans;
			string Language = Contract.DeviceLanguage();

			foreach (HumanReadableText Localization in Localizations)
			{
				if (!string.Equals(Localization.Language, Language, StringComparison.OrdinalIgnoreCase))
					continue;

				foreach (BlockElement Block in Localization.Body)
				{
					if (Block is Section Section)
					{
						MarkdownOutput Markdown = new();

						foreach (InlineElement Item in Section.Header)
							await Item.GenerateMarkdown(Markdown, 1, 0, new Waher.Networking.XMPP.Contracts.HumanReadable.MarkdownSettings(Contract, MarkdownType.ForRendering));

						MarkdownDocument Doc = await MarkdownDocument.CreateAsync(Markdown.ToString());

						return (await Doc.GeneratePlainText()).Trim();
					}
				}
			}

			return null;
		}

		/// <summary>
		/// The contract id.
		/// </summary>
		public string ContractId => this.contractId;

		/// <inheritdoc/>
		public string UniqueName => this.ContractId;

		/// <summary>
		/// URI string for the contract ID, used for sharing and QR codes.
		/// </summary>
		public string ContractIdUriString => Constants.UriSchemes.IotSc + ":" + this.contractId;

		/// <summary>
		/// The created timestamp of the contract.
		/// </summary>
		public DateTime Timestamp => this.contractRef.Created;

		/// <summary>
		/// A reference to the contract.
		/// </summary>
		public ContractReference ContractRef => this.contractRef;

		/// <summary>
		/// Names of the other parties of the contract.
		/// </summary>
		public string Name => this.contractRef.Name ?? string.Empty;

		/// <summary>
		/// Name, or category if no name.
		/// </summary>
		public string NameOrCategory => string.IsNullOrEmpty(this.Name) ? this.Category : this.Name;

		/// <summary>
		/// Displayable category for the contract. This is the header of its first section, which works as its title.
		/// </summary>
		public string Category => this.contractRef.Category ?? string.Empty;

		/// <summary>
		/// The name shown for the contract: its title, else a text for an invitation that can't be read yet, else its ID.
		/// </summary>
		public string DisplayName
		{
			get
			{
				if (!string.IsNullOrEmpty(this.contractRef.Category))
					return this.contractRef.Category;

				if (!this.contractRef.ContractLoaded && !string.IsNullOrEmpty(this.contractRef.InvitedBy))
					return ServiceRef.Localizer[nameof(AppResources.NotificationInvitationTitleUnnamed)];

				return this.contractId;
			}
		}

		/// <summary>
		/// Names of the other parties. The user's own name is never included.
		/// </summary>
		public string PartyNames => this.contractRef.PartyNames ?? string.Empty;

		/// <summary>
		/// If there are names of other parties to show.
		/// </summary>
		public bool HasPartyNames => !string.IsNullOrEmpty(this.contractRef.PartyNames);

		/// <summary>
		/// The group the contract is listed under.
		/// </summary>
		public ContractListGroup Group => this.contractRef.ListGroup;

		/// <summary>
		/// The localized state of the contract, or an empty string if the contract hasn't been read.
		/// </summary>
		public string StateText
		{
			get
			{
				if (this.contractRef.IsDeletedOnServer)
					return ContractStateToString.GetText(ContractState.Deleted, false);

				if (!this.contractRef.ContractLoaded)
					return string.Empty;

				return ContractStateToString.GetText(this.contractRef.State, this.contractRef.IsTemplate);
			}
		}

		/// <summary>
		/// If there is a state to show.
		/// </summary>
		public bool HasStateText => !string.IsNullOrEmpty(this.StateText);

		/// <summary>
		/// The user's roles in the contract, or the role the user was invited to, as "Your role: X".
		/// </summary>
		public string MyRoleText
		{
			get
			{
				string[]? Roles = this.contractRef.MyRoles;
				string? Text = Roles is not null && Roles.Length > 0 ? string.Join(", ", Roles) : this.contractRef.InvitedRole;

				if (string.IsNullOrEmpty(Text))
					return string.Empty;

				return ServiceRef.Localizer[nameof(AppResources.ContractRowRoleFormat), Text];
			}
		}

		/// <summary>
		/// If the user has, or is invited to, a role.
		/// </summary>
		public bool HasMyRole => !string.IsNullOrEmpty(this.MyRoleText);

		/// <summary>
		/// When the contract last changed, as a short local text: a time today, "Yesterday", or a date.
		/// </summary>
		public string LastChangedText
		{
			get
			{
				DateTime Changed = this.contractRef.LastChanged;
				if (Changed == DateTime.MinValue)
					Changed = this.contractRef.Created;

				if (Changed == DateTime.MinValue)
					return string.Empty;

				DateTime Local = Changed.Kind switch
				{
					DateTimeKind.Local => Changed,
					DateTimeKind.Utc => Changed.ToLocalTime(),
					_ => DateTime.SpecifyKind(Changed, DateTimeKind.Utc).ToLocalTime()
				};

				DateTime Today = DateTime.Today;

				if (Local.Date == Today)
					return Local.ToShortTimeString();

				if (Local.Date == Today.AddDays(-1))
					return ServiceRef.Localizer[nameof(AppResources.Yesterday)];

				return Local.ToShortDateString();
			}
		}

		/// <summary>
		/// If the contract changed since the user last opened it.
		/// </summary>
		public bool IsUnread => this.contractRef.IsUnread;

		/// <summary>
		/// When the contract was created, as a local date and time. It tells contracts with the same name apart.
		/// </summary>
		public string CreatedText
		{
			get
			{
				DateTime Created = this.contractRef.Created;
				if (Created == DateTime.MinValue)
					return string.Empty;

				DateTime Local = Created.Kind switch
				{
					DateTimeKind.Local => Created,
					DateTimeKind.Utc => Created.ToLocalTime(),
					_ => DateTime.SpecifyKind(Created, DateTimeKind.Utc).ToLocalTime()
				};

				return Local.ToString("g", CultureInfo.CurrentCulture);
			}
		}

		/// <summary>
		/// A short marker saying what the user needs to do: "Invitation" or "Needs your signature".
		/// </summary>
		public string MarkerText
		{
			get
			{
				if (this.contractRef.HasOpenInvitation)
					return ServiceRef.Localizer[nameof(AppResources.ContractMarkerInvitation)];

				if (this.contractRef.ListGroup == ContractListGroup.NeedsAction)
					return ServiceRef.Localizer[nameof(AppResources.ContractMarkerNeedsSignature)];

				return string.Empty;
			}
		}

		/// <summary>
		/// If there is a marker to show.
		/// </summary>
		public bool HasMarker => !string.IsNullOrEmpty(this.MarkerText);

		/// <summary>
		/// The pill on the row: what the user needs to do, or how an ended contract ended.
		/// </summary>
		public string PillText => this.HasMarker
			? this.MarkerText
			: this.Group == ContractListGroup.Ended ? this.StateText : string.Empty;

		/// <summary>
		/// If the row has a pill.
		/// </summary>
		public bool HasPill => this.PillText.Length > 0;

		/// <summary>
		/// The key that picks the tint of the row's tile: the contract's title, so contracts of the same kind share a colour.
		/// </summary>
		public string ColorKey => string.IsNullOrEmpty(this.contractRef.Category) ? this.contractId : this.contractRef.Category;

		/// <summary>
		/// What the chip on the row says, see <see cref="ContractListRules.GetChipKind"/>.
		/// </summary>
		public ContractChipKind ChipKind => ContractListRules.GetChipKind(this.Group, this.contractRef.ContractLoaded,
			this.contractRef.HasOpenInvitation, this.contractRef.IsDeletedOnServer, IsClosed(this.contractRef.State));

		/// <summary>
		/// The words on the chip, such as "Sign now", "Invitation", "Signed" or the contract's state.
		/// </summary>
		public string ChipText => this.ChipKind switch
		{
			ContractChipKind.SignNow => ServiceRef.Localizer[nameof(AppResources.ContractChipSignNow)],
			ContractChipKind.Invitation => ServiceRef.Localizer[nameof(AppResources.ContractMarkerInvitation)],
			ContractChipKind.Signed => ServiceRef.Localizer[nameof(AppResources.Signed)],
			ContractChipKind.Expired => ServiceRef.Localizer[nameof(AppResources.Expired)],
			ContractChipKind.State or ContractChipKind.Deleted => this.StateText,
			_ => string.Empty
		};

		/// <summary>
		/// The tint of the chip.
		/// </summary>
		public Tint ChipTint => ContractListRules.GetChipTint(this.ChipKind, this.Group);

		/// <summary>
		/// If the chip says that the user can sign now, drawn in the main button colour.
		/// </summary>
		public bool ShowsActionChip => this.ChipKind == ContractChipKind.SignNow;

		/// <summary>
		/// If the row has a tinted chip that says its status.
		/// </summary>
		public bool ShowsStatusChip => !this.ShowsActionChip && this.ChipText.Length > 0;

		/// <summary>
		/// The line under the title: who sent an invitation, when signing closes, when the contract was signed, or else the
		/// other parties by name or the user's role.
		/// </summary>
		public string Subtitle
		{
			get
			{
				switch (this.Group)
				{
					case ContractListGroup.NeedsAction:
						if (this.contractRef.HasOpenInvitation)
						{
							if (!string.IsNullOrEmpty(this.inviterName))
								return ServiceRef.Localizer[nameof(AppResources.ContractRowFrom), this.inviterName];

							return FirstOf(this.MyRoleText, this.KnownPartyNames);
						}

						if (this.contractRef.SignBefore.HasValue)
							return ServiceRef.Localizer[nameof(AppResources.ContractRowSignBy), FormatDay(this.contractRef.SignBefore.Value)];

						return FirstOf(this.KnownPartyNames, this.MyRoleText);

					case ContractListGroup.Signed:
						DateTime SignedAt = this.contractRef.LastChanged == DateTime.MinValue ? this.contractRef.Created : this.contractRef.LastChanged;
						if (SignedAt == DateTime.MinValue)
							return this.KnownPartyNames;

						return ServiceRef.Localizer[nameof(AppResources.ContractRowSignedOn), FormatDay(SignedAt)];

					default:
						return FirstOf(this.KnownPartyNames, this.MyRoleText);
				}
			}
		}

		/// <summary>
		/// If there is a line under the title.
		/// </summary>
		public bool HasSubtitle => this.Subtitle.Length > 0;

		/// <summary>
		/// What a screen reader says for the row: the name, the chip, the line under it, and if it changed since the user
		/// last opened it.
		/// </summary>
		public string AccessibleDescription
		{
			get
			{
				List<string> Parts = [this.DisplayName];

				if (this.ChipText.Length > 0)
					Parts.Add(this.ChipText);

				if (this.HasSubtitle)
					Parts.Add(this.Subtitle);

				if (this.IsUnread)
					Parts.Add(ServiceRef.Localizer[nameof(AppResources.Updated)]);

				return string.Join(", ", Parts);
			}
		}

		/// <summary>
		/// What a screen reader says for the contract when it is listed under others with the same name: when it was created,
		/// and its chip.
		/// </summary>
		public string MemberDescription => this.ChipText.Length > 0 ? this.CreatedText + ", " + this.ChipText : this.CreatedText;

		/// <summary>
		/// The names of the other parties, leaving out parties known only by their address, since an address says nothing
		/// to the user.
		/// </summary>
		private string KnownPartyNames => string.Join(", ", this.PartyNames
			.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			.Where(Name => !LooksLikeAddress(Name)));

		/// <summary>
		/// The line under the title: the other parties by name, else the user's role, else the state. Parties known only by
		/// their ID are left out, since an ID says nothing to the user.
		/// </summary>
		public string DetailText
		{
			get
			{
				string Names = string.Join(", ", this.PartyNames
					.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
					.Where(Name => !(Name.Contains('@') && !Name.Contains(' '))));

				if (Names.Length > 0)
					return Names;

				if (this.HasMyRole)
					return this.MyRoleText;

				return this.Group == ContractListGroup.Ended ? string.Empty : this.StateText;
			}
		}

		/// <summary>
		/// The first letter of the contract's name, shown on the tile in front of a template.
		/// </summary>
		public string Monogram
		{
			get
			{
				string Name = this.DisplayName.Trim();
				return Name.Length == 0 ? "?" : char.ToUpper(Name[0], CultureInfo.CurrentCulture).ToString();
			}
		}

		/// <inheritdoc/>
		public ListCardPosition CardPosition
		{
			get => this.cardPosition;
			set
			{
				if (this.cardPosition == value)
					return;

				this.cardPosition = value;
				this.OnPropertyChanged(nameof(this.CardPosition));
			}
		}
		private ListCardPosition cardPosition;

		/// <summary>
		/// Replaces the stored contract the row shows, and updates every displayed value.
		/// </summary>
		/// <param name="ContractRef">The updated stored contract.</param>
		public void Update(ContractReference ContractRef)
		{
			this.contractRef = ContractRef;
			this.LookUpInviter();
			this.OnPropertyChanged(string.Empty);
		}

		/// <summary>
		/// Looks up the name of the person who sent an open invitation, once for each sender, so the row can say who it is
		/// from.
		/// </summary>
		private void LookUpInviter()
		{
			string? InvitedBy = this.contractRef.HasOpenInvitation ? this.contractRef.InvitedBy : null;

			if (string.IsNullOrEmpty(InvitedBy) || string.Equals(InvitedBy, this.inviterLookedUp, StringComparison.OrdinalIgnoreCase))
				return;

			this.inviterLookedUp = InvitedBy;
			_ = this.LookUpInviterAsync(InvitedBy);
		}

		/// <summary>
		/// Looks up the name of the person who sent an invitation in the contacts, and shows it on the row. A sender who is
		/// known only by their address isn't named.
		/// </summary>
		/// <param name="BareJid">The sender's address.</param>
		private async Task LookUpInviterAsync(string BareJid)
		{
			try
			{
				ContactInfo? Info = await ContactInfo.FindByBareJid(BareJid);
				string? Name = Info?.FriendlyName;

				if (string.IsNullOrWhiteSpace(Name) || LooksLikeAddress(Name))
					return;

				string Trimmed = Name.Trim();

				MainThread.BeginInvokeOnMainThread(() =>
				{
					this.inviterName = Trimmed;
					this.OnPropertyChanged(nameof(this.Subtitle));
					this.OnPropertyChanged(nameof(this.HasSubtitle));
					this.OnPropertyChanged(nameof(this.AccessibleDescription));
				});
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Checks if a name is only an address, such as a chat address, rather than a name.
		/// </summary>
		/// <param name="Name">The name.</param>
		/// <returns>If it looks like an address.</returns>
		private static bool LooksLikeAddress(string Name)
		{
			return Name.Contains('@') && !Name.Contains(' ');
		}

		/// <summary>
		/// Gets the first text that isn't empty.
		/// </summary>
		/// <param name="First">The text to use first.</param>
		/// <param name="Second">The text to use if the first is empty.</param>
		/// <returns>The text, or an empty string.</returns>
		private static string FirstOf(string First, string Second)
		{
			return First.Length > 0 ? First : Second;
		}

		/// <summary>
		/// Checks if a contract's state ended it: withdrawn, failed, rejected or deleted.
		/// </summary>
		/// <param name="State">The state.</param>
		/// <returns>If the state ended the contract.</returns>
		private static bool IsClosed(ContractState State)
		{
			return State is ContractState.Obsoleted or ContractState.Failed or ContractState.Rejected or ContractState.Deleted;
		}

		/// <summary>
		/// Gets the day a row shows for a date, in local time.
		/// </summary>
		/// <param name="Value">The date, as stored.</param>
		/// <returns>The day and month this year, or else the short date.</returns>
		private static string FormatDay(DateTime Value)
		{
			DateTime Local = Value.Kind switch
			{
				DateTimeKind.Local => Value,
				DateTimeKind.Utc => Value.ToLocalTime(),
				_ => DateTime.SpecifyKind(Value, DateTimeKind.Utc).ToLocalTime()
			};

			return ContractListRules.FormatDay(Local, DateTime.Today, CultureInfo.CurrentCulture);
		}

		/// <summary>
		/// Called when a property has changed.
		/// </summary>
		/// <param name="PropertyName">Name of property</param>
		public void OnPropertyChanged(string PropertyName)
		{
			try
			{
				this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(PropertyName));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		/// <summary>
		/// Occurs when a property value changes.
		/// </summary>
		public event PropertyChangedEventHandler? PropertyChanged;
	}
}
