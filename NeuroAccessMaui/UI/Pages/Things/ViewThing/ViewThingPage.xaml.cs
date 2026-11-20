using Microsoft.Maui.Layouts;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Controls.Tabs;

namespace NeuroAccessMaui.UI.Pages.Things.ViewThing
{
	/// <summary>
	/// A thing's page: what it is and where, whether it is online, its latest readings, and what the user can do with it.
	/// </summary>
	[XamlCompilation(XamlCompilationOptions.Compile)]
	public partial class ViewThingPage
	{
		/// <summary>
		/// Creates the page for the thing in the latest navigation arguments.
		/// </summary>
		public ViewThingPage()
		{
			this.ContentPageModel = new ViewThingViewModel(ServiceRef.NavigationService.PopLatestArgs<ViewThingNavigationArgs>());
			this.InitializeComponent();
			this.ArrangeTiles(TabTextScale.SystemScale());
		}

		/// <summary>
		/// Puts the action tiles two in a row when the phone's text is large, so their words fit. The phone's text size is read
		/// when the page is made.
		/// </summary>
		/// <param name="TextScale">The phone's text size, as a multiple of the normal size.</param>
		private void ArrangeTiles(double TextScale)
		{
			if (ThingTileLayout.PerRowFor(TextScale) == 4)
				return;

			this.Tiles.Wrap = FlexWrap.Wrap;

			foreach (IView Tile in this.Tiles.Children)
			{
				if (Tile is BindableObject Bindable)
					FlexLayout.SetBasis(Bindable, new FlexBasis(0.4f, true));
			}
		}
	}
}
