using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Things.ThingAccess
{
	/// <summary>
	/// The page where the owner of a thing answers someone who asks to connect to it, read it or control it.
	/// </summary>
	[XamlCompilation(XamlCompilationOptions.Compile)]
	public partial class ThingAccessPage
	{
		/// <summary>
		/// Creates the page for the request in the latest navigation arguments.
		/// </summary>
		public ThingAccessPage()
			: this(new ThingAccessViewModel(ServiceRef.NavigationService.PopLatestArgs<ThingAccessNavigationArgs>()))
		{
		}

		/// <summary>
		/// Creates the page with a view model, for the pages that open requests the app kept the way it did before.
		/// </summary>
		/// <param name="ViewModel">The view model.</param>
		protected ThingAccessPage(ThingAccessViewModel ViewModel)
		{
			this.ContentPageModel = ViewModel;
			this.InitializeComponent();
		}
	}
}
