using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls.Kit;
using NeuroAccessMaui.UI.Controls.Tabs;

namespace NeuroAccessMaui.UI.Pages.Things.ViewThing
{
	/// <summary>
	/// A thing's page: what it is and where, whether it is online, its latest readings, and what the user can do with it.
	/// </summary>
	public partial class ViewThingPage
	{
		/// <summary>
		/// Creates the page for the thing in the latest navigation arguments.
		/// </summary>
		public ViewThingPage()
		{
			this.ContentPageModel = new ViewThingViewModel(ServiceRef.NavigationService.PopLatestArgs<ViewThingNavigationArgs>());
			this.InitializeComponent();
			ActionTile.ArrangeGrid(this.Tiles, this.WordProbe, TileLayout.ActionLimit(TabTextScale.SystemScale()));
		}
	}
}
