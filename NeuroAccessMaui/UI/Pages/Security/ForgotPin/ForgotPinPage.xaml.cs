namespace NeuroAccessMaui.UI.Pages.Security.ForgotPin
{
	/// <summary>
	/// The page for a user who forgot the app PIN. It offers a strong fingerprint or face check that turns biometric unlock
	/// on and leads to setting a new PIN, says why the fingerprints or faces on the phone cannot be used when they have changed
	/// or were never bound, or explains how to add a fingerprint or face first.
	/// </summary>
	public partial class ForgotPinPage
	{
		/// <summary>
		/// Creates the page.
		/// </summary>
		/// <param name="ViewModel">The page's view model.</param>
		public ForgotPinPage(ForgotPinViewModel ViewModel)
		{
			this.InitializeComponent();
			this.ContentPageModel = ViewModel;
		}
	}
}
