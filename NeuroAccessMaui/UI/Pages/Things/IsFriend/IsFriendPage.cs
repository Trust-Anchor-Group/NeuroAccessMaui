using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Pages.Things.ThingAccess;

namespace NeuroAccessMaui.UI.Pages.Things.IsFriend
{
	/// <summary>
	/// Opens a request to connect to a thing that the app kept the way it did before the notification records, on the access
	/// request page.
	/// </summary>
	public class IsFriendPage : ThingAccessPage
	{
		/// <summary>
		/// Creates the page for the request in the latest navigation arguments.
		/// </summary>
		public IsFriendPage()
			: base(new ThingAccessViewModel(ThingAccessNavigationArgs.FromLegacy(ServiceRef.NavigationService.PopLatestArgs<IsFriendNavigationArgs>())))
		{
		}
	}
}
