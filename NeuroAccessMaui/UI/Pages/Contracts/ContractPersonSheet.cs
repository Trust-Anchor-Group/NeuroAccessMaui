using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.UI.Toasts;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Pages.Contacts.Chat;
using NeuroAccessMaui.UI.Pages.Contracts.ObjectModel;
using NeuroAccessMaui.UI.Pages.Identity;
using NeuroAccessMaui.UI.Pages.Identity.ViewIdentity;
using NeuroAccessMaui.UI.Popups;
using Waher.Networking.XMPP.Contracts;
using Waher.Security;

namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// A sheet about a person in a contract, opened from their row in the contract's list of people. It shows their name, role,
	/// what the role is for, and whether and when they signed. It offers what can be done with them, as
	/// <see cref="ContractPersonRules"/> decides: view their ID or ask to see it, see their signature or send them the
	/// contract again, message them, and copy their legal ID.
	/// </summary>
	/// <remarks>
	/// The user's own row doesn't open this sheet. It opens Your ID, through <see cref="OpenAsync"/>.
	/// </remarks>
	public sealed class ContractPersonSheet : BottomSheetPopup
	{
		private readonly ObservablePart part;
		private readonly string? chatAddress;
		private readonly IAsyncRelayCommand<ObservablePart?>? sendAgain;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Part">The person.</param>
		/// <param name="RoleDescription">What the person's role is for, if the contract says.</param>
		/// <param name="ChatAddress">The address to chat with the person at, if known.</param>
		/// <param name="Actions">What the sheet offers, in order.</param>
		/// <param name="SendAgain">Sends the contract to the person again, if the page can.</param>
		private ContractPersonSheet(ObservablePart Part, string? RoleDescription, string? ChatAddress,
			IReadOnlyList<ContractPersonAction> Actions, IAsyncRelayCommand<ObservablePart?>? SendAgain)
		{
			this.part = Part;
			this.chatAddress = ChatAddress;
			this.sendAgain = SendAgain;
			this.AutomationId = AutomationIds.PopupContractsPerson;

			this.Add(this.CreatePersonHeader());

			if (!string.IsNullOrWhiteSpace(RoleDescription))
				this.Add(CreateText(RoleDescription, "FontSizeMd", true));

			this.Add(this.CreateStatus());

			if (Actions.Count > 0)
				this.Add(CreateCard(Actions.Select(this.CreateActionRow).ToArray()));
		}

		/// <summary>
		/// Opens what tapping a person in a contract opens: Your ID for the user's own row, else the sheet about the person.
		/// </summary>
		/// <param name="Part">The person.</param>
		/// <param name="RoleDescription">What the person's role is for, if the contract says.</param>
		/// <param name="CanManageParts">If the user manages who is in the contract, so the contract can be sent again.</param>
		/// <param name="SendAgain">Sends the contract to the person again, if the page can.</param>
		/// <returns>A task that completes when the page or sheet has been opened.</returns>
		public static async Task OpenAsync(ObservablePart Part, string? RoleDescription, bool CanManageParts,
			IAsyncRelayCommand<ObservablePart?>? SendAgain)
		{
			try
			{
				if (Part.IsMe)
				{
					await OwnIdActions.OpenYourIdAsync();
					return;
				}

				string? ChatAddress = await Part.GetChatAddressAsync();

				ContractPersonFacts Facts = new(
					IsMe: Part.IsMe,
					HasIdentity: Part.HasIdentity,
					IsIdentityRequested: Part.IsIdentityRequested,
					CanRequestIdentity: Part.CanRequestIdentity,
					CanViewSignature: Part.CanViewSignature,
					CanSendProposal: Part.CanSendProposal && SendAgain is not null,
					CanManageParts: CanManageParts,
					HasChatAddress: !string.IsNullOrWhiteSpace(ChatAddress),
					HasLegalId: !string.IsNullOrWhiteSpace(Part.LegalId));

				IReadOnlyList<ContractPersonAction> Actions = ContractPersonRules.ActionsFor(Facts);

				await MainThread.InvokeOnMainThreadAsync(() =>
					ShowSheetAsync(new ContractPersonSheet(Part, RoleDescription, ChatAddress, Actions, SendAgain)));
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				await ServiceRef.AlertService.ShowExceptionAsync(Ex,
					ServiceRef.Localizer[nameof(AppResources.AlertContractPersonNotShownTitle)]);
			}
		}

		/// <summary>
		/// The person's initials in a round mark, their name with their role under it, and a close button.
		/// </summary>
		/// <returns>The header.</returns>
		private Grid CreatePersonHeader()
		{
			Avatar Mark = new()
			{
				Name = this.part.DisplayName,
				Initials = this.part.Initials,
				Size = AvatarSize.Large,
				VerticalOptions = LayoutOptions.Center
			};
			AutomationProperties.SetIsInAccessibleTree(Mark, false);

			Label Name = new()
			{
				Text = this.part.DisplayName,
				FontFamily = "SpaceGroteskBold",
				LineBreakMode = LineBreakMode.WordWrap
			};
			Name.SetDynamicResource(Label.FontSizeProperty, "FontSize2xl");
			Name.SetDynamicResource(Label.TextColorProperty, "ContentPrimaryWL");
			SemanticProperties.SetHeadingLevel(Name, SemanticHeadingLevel.Level1);

			VerticalStackLayout Texts = new()
			{
				Spacing = 2,
				VerticalOptions = LayoutOptions.Center,
				Children = { Name, CreateText(this.part.Role, "FontSizeMd", true) }
			};

			Grid Header = new()
			{
				ColumnDefinitions =
				{
					new ColumnDefinition(GridLength.Auto),
					new ColumnDefinition(GridLength.Star),
					new ColumnDefinition(GridLength.Auto)
				},
				ColumnSpacing = 12
			};
			Header.Add(Mark, 0, 0);
			Header.Add(Texts, 1, 0);
			Header.Add(this.CreateCloseButton(), 2, 0);

			return Header;
		}

		/// <summary>
		/// Whether the person has signed, and when, or that the user has asked to see their ID or was refused.
		/// </summary>
		/// <returns>The status line.</returns>
		private FlexLayout CreateStatus()
		{
			StatusChip Chip = new()
			{
				Text = this.part.HasSigned
					? ServiceRef.Localizer[nameof(AppResources.ContractPersonSigned)]
					: ServiceRef.Localizer[nameof(AppResources.ContractPartNotSigned)],
				Tint = this.part.HasSigned ? Tint.Teal : Tint.Orange,
				VerticalOptions = LayoutOptions.Center,
				Margin = new Thickness(0, 0, 8, 0)
			};

			FlexLayout Status = new()
			{
				Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap,
				AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Center,
				Children = { Chip }
			};

			string? Note = this.StatusNote();
			if (!string.IsNullOrEmpty(Note))
				Status.Children.Add(CreateText(Note, "FontSizeMd", true));

			return Status;
		}

		/// <summary>
		/// The line next to the status chip: when the person signed, else whether the user's request to see their ID is
		/// waiting or was declined.
		/// </summary>
		/// <returns>The line, or null.</returns>
		private string? StatusNote()
		{
			if (this.part.Signature is ClientSignature Signature)
			{
				DateTime Local = Signature.Timestamp.ToLocalTime();
				return ServiceRef.Localizer[nameof(AppResources.ContractPersonSignedTime),
					Local.ToString("D", System.Globalization.CultureInfo.CurrentCulture),
					Local.ToString("t", System.Globalization.CultureInfo.CurrentCulture)];
			}

			if (this.part.IsIdentityRequested)
				return ServiceRef.Localizer[nameof(AppResources.IDRequestSent)];

			if (this.part.IsIdentityDeclined)
				return ServiceRef.Localizer[nameof(AppResources.IdentityDeclined)];

			return null;
		}

		/// <summary>
		/// Makes the row for an action.
		/// </summary>
		/// <param name="Action">The action.</param>
		/// <returns>The row.</returns>
		private View CreateActionRow(ContractPersonAction Action)
		{
			View Row;

			switch (Action)
			{
				case ContractPersonAction.ViewId:
					Row = this.CreateRow(KitIcons.IdCard, ServiceRef.Localizer[nameof(AppResources.ContractPersonViewId)],
						this.VerifiedByText(), false, () => this.part.OpenIdentityCommand.ExecuteAsync(null));
					Row.AutomationId = AutomationIds.ButtonContractsPersonViewId;
					break;

				case ContractPersonAction.AskForId:
					Row = this.CreateRow(KitIcons.IdCard, ServiceRef.Localizer[nameof(AppResources.ContractPersonAskForId)],
						ServiceRef.Localizer[nameof(AppResources.ContractPersonAskForIdHint)], false,
						() => this.part.RequestIdentityCommand.ExecuteAsync(null));
					Row.AutomationId = AutomationIds.ButtonContractsPersonAskId;
					break;

				case ContractPersonAction.SignatureDetails:
					Row = this.CreateRow(KitIcons.Sign, ServiceRef.Localizer[nameof(AppResources.ContractPersonSignatureDetails)],
						ServiceRef.Localizer[nameof(AppResources.ContractPersonSignatureDetailsHint)], false,
						() => this.part.OpenSignatureCommand.ExecuteAsync(null));
					Row.AutomationId = AutomationIds.ButtonContractsPersonSignature;
					break;

				case ContractPersonAction.SendAgain:
					Row = this.CreateRow(KitIcons.Share, ServiceRef.Localizer[nameof(AppResources.ContractPersonSendAgain)], null, false,
						this.SendAgainAsync);
					Row.AutomationId = AutomationIds.ButtonContractsPersonSendAgain;
					break;

				case ContractPersonAction.Message:
					Row = this.CreateRow(KitIcons.Chats, ServiceRef.Localizer[nameof(AppResources.ContractPersonMessage)], null, false,
						this.MessageAsync);
					Row.AutomationId = AutomationIds.ButtonContractsPersonMessage;
					break;

				default:
					Row = this.CreateRow(KitIcons.Copy, ServiceRef.Localizer[nameof(AppResources.ContractPersonCopyLegalId)], null, false,
						this.CopyLegalIdAsync);
					Row.AutomationId = AutomationIds.ButtonContractsPersonCopy;
					break;
			}

			return Row;
		}

		/// <summary>
		/// "Verified by" and the provider that checked the person's ID, when the ID is approved and names one.
		/// </summary>
		/// <returns>The line, or null.</returns>
		private string? VerifiedByText()
		{
			LegalIdentity? Identity = this.part.Identity;
			if (Identity is null || Identity.State != IdentityState.Approved)
				return null;

			string? Provider = IdentityViewRules.ProviderNameOf(Identity.Provider);
			return string.IsNullOrWhiteSpace(Provider) ? null : ServiceRef.Localizer[nameof(AppResources.IdVerifiedBy), Provider];
		}

		/// <summary>
		/// Sends the contract to the person again, the way the contract page does.
		/// </summary>
		/// <returns>A task that completes when the contract has been sent, or the user cancelled.</returns>
		private Task SendAgainAsync()
		{
			return this.sendAgain?.ExecuteAsync(this.part) ?? Task.CompletedTask;
		}

		/// <summary>
		/// Opens a chat with the person.
		/// </summary>
		/// <returns>A task that completes when the chat has opened.</returns>
		private Task MessageAsync()
		{
			if (string.IsNullOrWhiteSpace(this.chatAddress))
				return Task.CompletedTask;

			return ServiceRef.NavigationService.GoToAsync(nameof(ChatPage),
				new ChatNavigationArgs(this.part.LegalId, this.chatAddress, this.part.FriendlyName), Services.UI.BackMethod.Pop);
		}

		/// <summary>
		/// Copies the person's legal ID, and says so.
		/// </summary>
		/// <returns>A task that completes when the legal ID is copied.</returns>
		private async Task CopyLegalIdAsync()
		{
			try
			{
				await Clipboard.Default.SetTextAsync(this.part.LegalId);
				await ServiceRef.ToastService.ShowTextAsync(ServiceRef.Localizer[nameof(AppResources.MarkdownCopied)]);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}
	}
}
