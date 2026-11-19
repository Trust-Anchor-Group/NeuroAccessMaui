using NeuroAccessMaui.UI.Pages.Startup;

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
		public BootstrapErrorPage(string TraceTitle, string TraceText)
		{
			this.InitializeComponent();
			this.BindingContext = new BootstrapErrorViewModel(TraceTitle, TraceText);
		}
	}
}
