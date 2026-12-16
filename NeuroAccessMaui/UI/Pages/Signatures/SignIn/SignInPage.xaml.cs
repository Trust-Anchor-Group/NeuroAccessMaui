using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// The page that waits for a website's sign-in request after its code was scanned. The request opens as the signature
	/// request page in this page's place.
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
