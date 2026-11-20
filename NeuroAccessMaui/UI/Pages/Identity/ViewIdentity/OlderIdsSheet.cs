using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Automation;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Popups;

namespace NeuroAccessMaui.UI.Pages.Identity.ViewIdentity
{
	/// <summary>
	/// A sheet, opened from "Older IDs" on Your ID, that lists the user's older IDs, each with when it was made and its state
	/// in words. Tapping one opens it on the ID page, headed as another ID of the user's, without actions.
	/// </summary>
	public sealed class OlderIdsSheet : BottomSheetPopup
	{
		/// <summary>
		/// Creates the sheet.
		/// </summary>
		/// <param name="Items">The older IDs, newest first.</param>
		private OlderIdsSheet(IReadOnlyList<OlderIdItem> Items)
		{
			this.AutomationId = AutomationIds.PopupIdentityOlderids;

			this.Add(this.CreateHeader(ServiceRef.Localizer[nameof(AppResources.IdOlderIds)], null));

			List<View> Rows = [];

			foreach (OlderIdItem Item in Items)
			{
				OlderIdItem Opened = Item;
				View Row = this.CreateRow(KitIcons.IdCard, Item.Title, Item.Subtitle, false, () => OpenAsync(Opened));
				Row.AutomationId = AutomationIds.ForKey(AutomationIds.ItemIdentityOlderids, Item.Identity.Id);
				Rows.Add(Row);
			}

			this.Add(CreateCard(Rows.ToArray()));
		}

		/// <summary>
		/// Shows the sheet.
		/// </summary>
		/// <param name="Items">The older IDs, newest first.</param>
		/// <returns>A task that completes when the sheet has closed.</returns>
		public static Task ShowAsync(IReadOnlyList<OlderIdItem> Items)
		{
			ArgumentNullException.ThrowIfNull(Items);
			return ShowSheetAsync(new OlderIdsSheet(Items));
		}

		/// <summary>
		/// Opens an older ID on the ID page.
		/// </summary>
		/// <param name="Item">The older ID.</param>
		/// <returns>A task that completes when the page has opened.</returns>
		private static Task OpenAsync(OlderIdItem Item)
		{
			return ServiceRef.NavigationService.GoToAsync(nameof(ViewIdentityPage), new ViewIdentityNavigationArgs(Item.Identity));
		}
	}
}
