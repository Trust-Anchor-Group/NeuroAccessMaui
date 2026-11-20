using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Things.ViewThing
{
	/// <summary>
	/// The menu of a thing: add it to My things or remove it, copy its link, and release it when it is the user's own.
	/// </summary>
	public sealed class ThingMenuPopup : BottomSheetPopup
	{
		private readonly TaskCompletionSource<ThingMenuChoice?> result = new();

		/// <summary>
		/// Creates the menu.
		/// </summary>
		/// <param name="ThingName">The thing's name, as the menu's title.</param>
		/// <param name="CanAdd">If the thing can be added to My things.</param>
		/// <param name="CanRemove">If the thing can be removed from My things.</param>
		/// <param name="CanRelease">If the thing is the user's own, so it can be released.</param>
		public ThingMenuPopup(string ThingName, bool CanAdd, bool CanRemove, bool CanRelease)
		{
			this.AutomationId = AutomationIds.PopupThingsThingMenu;

			this.Add(this.CreateHeader(ThingName, null));

			List<View> Rows = [];

			if (CanAdd)
			{
				View AddRow = this.CreateChoice(KitIcons.Add, nameof(AppResources.ThingMenuAdd), nameof(AppResources.ThingMenuAddHint), false,
					ThingMenuChoice.Add);
				AddRow.AutomationId = AutomationIds.ButtonThingsMenuAdd;
				Rows.Add(AddRow);
			}

			if (CanRemove)
			{
				View RemoveRow = this.CreateChoice(KitIcons.Close, nameof(AppResources.ThingMenuRemove), nameof(AppResources.ThingMenuRemoveHint),
					false, ThingMenuChoice.Remove);
				RemoveRow.AutomationId = AutomationIds.ButtonThingsMenuRemove;
				Rows.Add(RemoveRow);
			}

			View CopyLinkRow = this.CreateChoice(KitIcons.Copy, nameof(AppResources.CopyLink), nameof(AppResources.ThingMenuCopyLinkHint), false,
				ThingMenuChoice.CopyLink);
			CopyLinkRow.AutomationId = AutomationIds.ButtonThingsMenuCopylink;
			Rows.Add(CopyLinkRow);

			if (CanRelease)
			{
				View ReleaseRow = this.CreateChoice(KitIcons.Trash, nameof(AppResources.ThingMenuRelease), nameof(AppResources.ThingMenuReleaseHint),
					true, ThingMenuChoice.Release);
				ReleaseRow.AutomationId = AutomationIds.ButtonThingsMenuRelease;
				Rows.Add(ReleaseRow);
			}

			this.Add(CreateCard([.. Rows]));
		}

		/// <summary>
		/// Shows the menu, and waits for the user's choice.
		/// </summary>
		/// <param name="ThingName">The thing's name, as the menu's title.</param>
		/// <param name="CanAdd">If the thing can be added to My things.</param>
		/// <param name="CanRemove">If the thing can be removed from My things.</param>
		/// <param name="CanRelease">If the thing is the user's own, so it can be released.</param>
		/// <returns>What the user chose, or null if the menu was closed.</returns>
		public static async Task<ThingMenuChoice?> ShowAsync(string ThingName, bool CanAdd, bool CanRemove, bool CanRelease)
		{
			ThingMenuPopup Sheet = new(ThingName, CanAdd, CanRemove, CanRelease);
			await ShowSheetAsync(Sheet);
			return await Sheet.result.Task;
		}

		/// <inheritdoc/>
		public override Task OnDisappearingAsync()
		{
			this.result.TrySetResult(null);
			return base.OnDisappearingAsync();
		}

		/// <summary>
		/// A row of the menu that notes the user's choice when tapped.
		/// </summary>
		/// <param name="Icon">The row's icon.</param>
		/// <param name="TitleKey">The name of the row's localized title.</param>
		/// <param name="SubtitleKey">The name of the localized line under the title.</param>
		/// <param name="Danger">If the choice can't easily be undone.</param>
		/// <param name="Choice">The choice.</param>
		/// <returns>The row.</returns>
		private View CreateChoice(Geometry Icon, string TitleKey, string SubtitleKey, bool Danger, ThingMenuChoice Choice)
		{
			return this.CreateRow(Icon, ServiceRef.Localizer[TitleKey], ServiceRef.Localizer[SubtitleKey], Danger, null,
				() => this.result.TrySetResult(Choice));
		}
	}
}
