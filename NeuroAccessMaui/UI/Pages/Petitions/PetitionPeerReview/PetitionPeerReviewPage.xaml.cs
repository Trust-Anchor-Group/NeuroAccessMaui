using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionPeerReview
{
	/// <summary>
	/// The page where the user confirms the details of someone who applies for an ID.
	/// </summary>
	public partial class PetitionPeerReviewPage
	{
		/// <summary>
		/// Creates the page, with the request it was opened for.
		/// </summary>
		public PetitionPeerReviewPage()
		{
			this.InitializeComponent();
			this.ContentPageModel = new PetitionPeerReviewViewModel(ServiceRef.NavigationService.PopLatestArgs<PetitionPeerReviewNavigationArgs>());
		}
	}
}
