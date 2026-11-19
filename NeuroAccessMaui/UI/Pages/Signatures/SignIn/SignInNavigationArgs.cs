using NeuroAccessMaui.Services.UI;

namespace NeuroAccessMaui.UI.Pages.Signatures.SignIn
{
	/// <summary>
	/// Holds what the page for signing in to a website was opened for.
	/// </summary>
	public class SignInNavigationArgs : NavigationArgs
	{
		/// <summary>
		/// Creates empty navigation arguments.
		/// </summary>
		public SignInNavigationArgs()
		{
		}

		/// <summary>
		/// Creates the navigation arguments for a scanned sign-in code.
		/// </summary>
		/// <param name="Request">The code's request, after the <c>tagsign:</c> scheme: the URL-encoded address, a comma, and the
		/// website's key.</param>
		public SignInNavigationArgs(string? Request)
		{
			this.Request = Request;
		}

		/// <summary>
		/// The code's request, after the <c>tagsign:</c> scheme.
		/// </summary>
		public string? Request { get; }
	}
}
