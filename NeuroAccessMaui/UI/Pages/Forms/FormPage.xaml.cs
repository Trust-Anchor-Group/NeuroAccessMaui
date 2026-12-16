using NeuroAccessMaui.Animations;
using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Forms
{
	/// <summary>
	/// The form page: a form from a service or a thing, laid out as tabs, groups and answers, with a button that sends it.
	/// Open it with <see cref="FormNavigationArgs"/>.
	/// </summary>
	public partial class FormPage
	{
		/// <summary>
		/// Creates the form page with the arguments it was opened with.
		/// </summary>
		public FormPage()
		{
			FormViewModel ViewModel = new(ServiceRef.NavigationService.PopLatestArgs<FormNavigationArgs>());
			ViewModel.ScrollToTopRequested += this.ViewModel_ScrollToTopRequested;

			this.ContentPageModel = ViewModel;
			this.InitializeComponent();
		}

		private void ViewModel_ScrollToTopRequested(object? Sender, EventArgs Args)
		{
			this.Dispatcher.Dispatch(async () =>
			{
				try
				{
					await this.Scroller.ScrollToAsync(0, 0, !MotionPreferences.ReduceMotion);
				}
				catch (Exception Ex)
				{
					ServiceRef.LogService.LogException(Ex);
				}
			});
		}
	}
}
