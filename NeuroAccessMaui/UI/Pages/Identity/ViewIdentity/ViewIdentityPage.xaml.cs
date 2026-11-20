namespace NeuroAccessMaui.UI.Pages.Identity.ViewIdentity
{
	/// <summary>
	/// The ID page: "Your ID" for the user's own ID, or someone else's ID, such as one opened from a request.
	/// </summary>
	public partial class ViewIdentityPage
	{
		/// <summary>
		/// Creates the page.
		/// </summary>
		/// <param name="ViewModel">The view model bound to the page.</param>
		public ViewIdentityPage(ViewIdentityViewModel ViewModel)
		{
			this.InitializeComponent();
			this.ContentPageModel = ViewModel;
		}
	}
}
