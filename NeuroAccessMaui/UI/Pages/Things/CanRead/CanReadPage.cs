using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Pages.Things.ThingAccess;

namespace NeuroAccessMaui.UI.Pages.Things.CanRead
{
	/// <summary>
	/// Opens a request to read a thing that the app kept the way it did before the notification records, on the access
	/// request page.
	/// </summary>
	public class CanReadPage : ThingAccessPage
	{
		/// <summary>
		/// Creates the page for the request in the latest navigation arguments.
		/// </summary>
		public CanReadPage()
			: base(new ThingAccessViewModel(ThingAccessNavigationArgs.FromLegacy(ServiceRef.NavigationService.PopLatestArgs<CanReadNavigationArgs>())))
		{
		}
	}
}
