using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature
{
	/// <summary>
	/// The page where someone, or a website, asks the user to sign something with their ID.
	/// </summary>
	public partial class PetitionSignaturePage
	{
		/// <summary>
		/// Creates the page, with the request it was opened for.
		/// </summary>
		public PetitionSignaturePage()
		{
			this.InitializeComponent();
			this.ContentPageModel = new PetitionSignatureViewModel(ServiceRef.NavigationService.PopLatestArgs<PetitionSignatureNavigationArgs>());
		}
	}
}
