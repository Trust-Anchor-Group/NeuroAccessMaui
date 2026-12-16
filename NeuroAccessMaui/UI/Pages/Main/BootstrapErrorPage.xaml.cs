using System.Diagnostics;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Main
{
	/// <summary>
	/// A page which is displayed when an unexpected exception is encountered during the application startup.
	/// </summary>
	/// <remarks>
	/// The app creates it directly, in place of its shell, so it is not a <see cref="BaseContentPage"/> and gets no lifecycle
	/// calls. Its logic is in <see cref="BootstrapErrorViewModel"/>.
	/// </remarks>
	public partial class BootstrapErrorPage
	{
		/// <summary>
		/// Creates a new instance of the <see cref="BootstrapErrorPage"/> class.
		/// </summary>
		/// <param name="TraceTitle">The error message.</param>
		/// <param name="TraceText">The stack trace.</param>
		/// <remarks>
		/// The phone's light or dark mode is applied before the page is drawn, since the app's theme may never have been
		/// applied when startup failed. Services may not have started, so a failure here is ignored and the page keeps the light
		/// colours.
		/// </remarks>
		public BootstrapErrorPage(string TraceTitle, string TraceText)
		{
			ApplyPhoneTheme();
			this.InitializeComponent();
			this.BindingContext = new BootstrapErrorViewModel(TraceTitle, TraceText);
		}

		/// <summary>
		/// Applies the colours for the phone's light or dark mode. A failure is written to the debug output only, since startup
		/// failed and the log may not be reachable.
		/// </summary>
		private static void ApplyPhoneTheme()
		{
			try
			{
				ServiceRef.ThemeService.SetLocalTheme(AppTheme.Unspecified);
			}
			catch (Exception Ex)
			{
				Debug.WriteLine(Ex);
			}
		}
	}
}
