namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// The base of the views of the onboarding steps. Each step keeps the page's side padding itself, so a step looks the
	/// same on the onboarding page and when it is shown on its own, such as in the preview app.
	/// </summary>
	public abstract class BaseOnboardingView : BaseContentView
	{
		/// <summary>
		/// The space at each side of a step, on the 4-point grid.
		/// </summary>
		private const double sidePadding = 16;

		/// <summary>
		/// Creates the view of a step, with the page's side padding.
		/// </summary>
		protected BaseOnboardingView()
		{
			this.Padding = new Thickness(sidePadding, 0);
		}
	}
}
