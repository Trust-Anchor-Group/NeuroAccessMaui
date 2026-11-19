using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Popups.Chats
{
	/// <summary>
	/// What the New button in Chats starts: a chat with one person, or a new group.
	/// </summary>
	public sealed class NewChatPopup : BottomSheetPopup
	{
		private readonly TaskCompletionSource<NewChatChoice?> result = new();

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		public NewChatPopup()
		{
			this.AutomationId = AutomationIds.PopupChatsNew;

			this.Add(this.CreateHeader(ServiceRef.Localizer[nameof(AppResources.ChatsNew)], null));

			View Chat = this.CreateChoice(KitIcons.Person, nameof(AppResources.GroupsNewChat), NewChatChoice.Chat);
			Chat.AutomationId = AutomationIds.ButtonChatsNewChat;

			View Group = this.CreateChoice(KitIcons.Group, nameof(AppResources.GroupsNewGroup), NewChatChoice.Group);
			Group.AutomationId = AutomationIds.ButtonChatsNewGroup;

			this.Add(CreateCard(Chat, Group));
		}

		/// <summary>
		/// Shows the sheet, and waits for the user's choice.
		/// </summary>
		/// <returns>What the user chose, or null if the sheet was closed.</returns>
		public static async Task<NewChatChoice?> ShowAsync()
		{
			NewChatPopup Sheet = new();
			await ShowSheetAsync(Sheet);
			return await Sheet.result.Task;
		}

		/// <inheritdoc/>
		public override Task OnDisappearingAsync()
		{
			this.result.TrySetResult(null);
			return base.OnDisappearingAsync();
		}

		private View CreateChoice(Geometry Icon, string TitleKey, NewChatChoice Choice)
		{
			return this.CreateRow(Icon, ServiceRef.Localizer[TitleKey], null, false, null, () => this.result.TrySetResult(Choice));
		}
	}
}
