using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Groups;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Popups.Groups
{
	/// <summary>
	/// The groups the user is in together with a contact, shown from the contact's card. Tapping one picks it.
	/// </summary>
	public sealed class SharedGroupsPopup : BottomSheetPopup
	{
		private readonly TaskCompletionSource<ChatGroup?> result = new();

		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="ContactName">The contact's name.</param>
		/// <param name="Groups">The groups.</param>
		public SharedGroupsPopup(string ContactName, IReadOnlyList<ChatGroup> Groups)
		{
			this.AutomationId = AutomationIds.PopupGroupsShared;

			this.Add(this.CreateHeader(ServiceRef.Localizer[nameof(AppResources.GroupsSharedTitle), ContactName].Value, null));

			List<View> Rows = [];

			foreach (ChatGroup Group in Groups)
			{
				string Subtitle = Group.MemberCount == 1 ?
					ServiceRef.Localizer[nameof(AppResources.GroupsOneMember)].Value :
					ServiceRef.Localizer[nameof(AppResources.GroupsMemberCount), Group.MemberCount].Value;

				View Row = this.CreateRow(KitIcons.Group, Group.Name, Subtitle, false, null, () => this.result.TrySetResult(Group));
				if (!string.IsNullOrEmpty(Group.Address.Value))
					Row.AutomationId = AutomationIds.ForKey(AutomationIds.ItemGroupsSharedGroup, Group.Address.Value);

				Rows.Add(Row);
			}

			if (Rows.Count > 0)
				this.Add(CreateCard([.. Rows]));
		}

		/// <summary>
		/// Shows the sheet, and waits for the user to pick a group.
		/// </summary>
		/// <param name="ContactName">The contact's name.</param>
		/// <param name="Groups">The groups.</param>
		/// <returns>The group picked, or null if the sheet was closed.</returns>
		public static async Task<ChatGroup?> ShowAsync(string ContactName, IReadOnlyList<ChatGroup> Groups)
		{
			SharedGroupsPopup Sheet = new(ContactName, Groups);
			await ShowSheetAsync(Sheet);
			return await Sheet.result.Task;
		}

		/// <inheritdoc/>
		public override Task OnDisappearingAsync()
		{
			this.result.TrySetResult(null);
			return base.OnDisappearingAsync();
		}
	}
}
