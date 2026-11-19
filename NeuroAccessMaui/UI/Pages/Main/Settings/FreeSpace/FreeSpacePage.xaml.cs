namespace NeuroAccessMaui.UI.Pages.Main.Settings.FreeSpace
{
	/// <summary>
	/// Free up space, opened from Profile: removes saved pictures and attachments after the user has confirmed, and keeps
	/// the user's unfinished ID application, with the choice to continue or delete it.
	/// </summary>
	public partial class FreeSpacePage
	{
		/// <summary>
		/// Creates the Free up space page.
		/// </summary>
		/// <param name="ViewModel">The view model, from dependency injection.</param>
		public FreeSpacePage(FreeSpaceViewModel ViewModel)
		{
			this.ContentPageModel = ViewModel;
			this.InitializeComponent();
		}
	}
}
