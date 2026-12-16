using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionIdentity
{
	/// <summary>
	/// The page where someone asks to see the user's ID.
	/// </summary>
	public partial class PetitionIdentityPage
	{
		/// <summary>
		/// Creates the page, with the request it was opened for.
		/// </summary>
		public PetitionIdentityPage()
		{
			this.InitializeComponent();
			this.ContentPageModel = new PetitionIdentityViewModel(ServiceRef.NavigationService.PopLatestArgs<PetitionIdentityNavigationArgs>());
		}
	}
}
