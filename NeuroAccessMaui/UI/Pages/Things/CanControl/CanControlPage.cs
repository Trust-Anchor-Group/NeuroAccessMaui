using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Pages.Things.ThingAccess;

namespace NeuroAccessMaui.UI.Pages.Things.CanControl
{
	/// <summary>
	/// Opens a request to control a thing that the app kept the way it did before the notification records, on the access
	/// request page.
	/// </summary>
	public class CanControlPage : ThingAccessPage
	{
		/// <summary>
		/// Creates the page for the request in the latest navigation arguments.
		/// </summary>
		public CanControlPage()
			: base(new ThingAccessViewModel(ThingAccessNavigationArgs.FromLegacy(ServiceRef.NavigationService.PopLatestArgs<CanControlNavigationArgs>())))
		{
		}
	}
}
