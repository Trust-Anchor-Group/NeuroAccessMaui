namespace NeuroAccessMaui.UI.Pages.Main.Settings
{
	/// <summary>
	/// Profile, opened from the user's picture on Home: the user's ID, how the app looks, how it is unlocked, the ID on this
	/// phone, and more.
	/// </summary>
	public partial class SettingsPage
	{
		/// <summary>
		/// Creates a new instance of the <see cref="SettingsPage"/> class.
		/// </summary>
		/// <param name="ViewModel">View model.</param>
		public SettingsPage(SettingsViewModel ViewModel)
		{
			this.InitializeComponent();
			this.ContentPageModel = ViewModel;
		}
	}
}
