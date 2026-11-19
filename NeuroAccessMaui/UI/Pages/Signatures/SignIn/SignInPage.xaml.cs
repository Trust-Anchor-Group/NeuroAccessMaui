using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// The page that asks before the app starts signing in to a website from a scanned code.
	/// </summary>
	public partial class SignInPage
	{
		/// <summary>
		/// Creates the page, with the code it was opened for.
		/// </summary>
		public SignInPage()
		{
			this.InitializeComponent();
			this.ContentPageModel = new SignInViewModel(ServiceRef.NavigationService.PopLatestArgs<SignInNavigationArgs>());
		}
	}
}
