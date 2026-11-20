using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Pages.Petitions;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// A sheet that asks before the user's ID is sent to someone with a contact request or in a chat, or to a group: it says
	/// plainly that they get the whole ID and can keep a copy, and in a group that every member gets it, and lists everything
	/// the ID holds. Continue is the one main action, and the
	/// caller then asks the user to confirm who they are. Nothing is sent from here.
	/// </summary>
	public sealed class IdSendSheet : OwnIdSheet
	{
		private bool confirmed;

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Act">How the ID is sent: with a contact request, or in a chat.</param>
		/// <param name="Name">The cleaned name or whole address of the one who gets it, or null when neither is known.</param>
		/// <param name="Identity">The user's ID.</param>
		private IdSendSheet(OwnIdShareAct Act, string? Name, LegalIdentity? Identity)
		{
			this.AutomationId = AutomationIds.PopupIdentitySend;

			this.Add(this.CreateHeader(TitleOf(Name), null));

			Label BodyLabel = CreateText(BodyOf(Act, Name), "FontSizeMd", false);
			BodyLabel.Padding = new Thickness(4, 0);
			this.Add(BodyLabel);

			IReadOnlyList<IdDetail> Details = IdDetail.SharedBy(Identity);
			if (Details.Count > 0)
			{
				this.Add(CreateWhatTheyGetHeading());

				Border Shared = CreateWhatTheyGet(Details);
				Shared.AutomationId = AutomationIds.ControlIdentitySendShared;
				this.Add(Shared);
			}

			// Going on is the one main action, and fills the width.
			TextButton Continue = CreateButton(ServiceRef.Localizer[nameof(AppResources.Continue)], "FilledTextButton",
				new AsyncRelayCommand(this.ContinueAsync));
			Continue.AutomationId = AutomationIds.ButtonIdentitySendContinue;
			this.Add(Continue);

			TextButton Cancel = CreateButton(ServiceRef.Localizer[nameof(AppResources.Cancel)], "TransparentTextButton",
				new AsyncRelayCommand(() => this.CloseAsync()));
			Cancel.HorizontalOptions = LayoutOptions.Center;
			Cancel.AutomationId = AutomationIds.ButtonIdentitySendCancel;
			this.Add(Cancel);
		}

		/// <summary>
		/// Shows the sheet, and waits until it has closed.
		/// </summary>
		/// <param name="Act">How the ID is sent: with a contact request, or in a chat.</param>
		/// <param name="Name">The cleaned name or whole address of the one who gets it, or null when neither is known.</param>
		/// <param name="Identity">The user's ID, whose details the sheet lists.</param>
		/// <returns>If the user chose to go on. Cancel, and closing the sheet, give <c>false</c>.</returns>
		public static async Task<bool> AskAsync(OwnIdShareAct Act, string? Name, LegalIdentity? Identity)
		{
			IdSendSheet Sheet = new(Act, Name, Identity);
			await ShowSheetAsync(Sheet);
			return Sheet.confirmed;
		}

		/// <summary>
		/// Gets the sheet's title, which names the one who gets the ID when it is known.
		/// </summary>
		/// <param name="Name">The cleaned name or address, or null.</param>
		/// <returns>The title.</returns>
		private static string TitleOf(string? Name)
		{
			return Name is null
				? ServiceRef.Localizer[nameof(AppResources.IdSendTitleUnnamed)].Value
				: ServiceRef.Localizer[nameof(AppResources.IdSendTitle), Name].Value;
		}

		/// <summary>
		/// Gets what the sheet says happens: the whole ID goes with the contact request, into the chat, or to every member of
		/// the group.
		/// </summary>
		/// <param name="Act">How the ID is sent.</param>
		/// <param name="Name">The cleaned name or address, or null.</param>
		/// <returns>The text.</returns>
		private static string BodyOf(OwnIdShareAct Act, string? Name)
		{
			// In a group, every member gets the ID, also those who join later and read the history.
			if (Act == OwnIdShareAct.GroupMessage)
			{
				return Name is null
					? ServiceRef.Localizer[nameof(AppResources.IdSendGroupBodyUnnamed)].Value
					: ServiceRef.Localizer[nameof(AppResources.IdSendGroupBody), Name].Value;
			}

			bool InChat = Act == OwnIdShareAct.ChatMessage;

			if (Name is null)
			{
				return InChat
					? ServiceRef.Localizer[nameof(AppResources.IdSendChatBodyUnnamed)].Value
					: ServiceRef.Localizer[nameof(AppResources.IdSendContactBodyUnnamed)].Value;
			}

			return InChat
				? ServiceRef.Localizer[nameof(AppResources.IdSendChatBody), Name].Value
				: ServiceRef.Localizer[nameof(AppResources.IdSendContactBody), Name].Value;
		}

		/// <summary>
		/// Notes that the user wants to go on, and closes the sheet. The caller asks for the PIN once the sheet has closed, so
		/// the PIN sheet never opens under this one.
		/// </summary>
		/// <returns>A task that completes when the sheet has closed.</returns>
		private Task ContinueAsync()
		{
			this.confirmed = true;
			return this.CloseAsync();
		}
	}
}
