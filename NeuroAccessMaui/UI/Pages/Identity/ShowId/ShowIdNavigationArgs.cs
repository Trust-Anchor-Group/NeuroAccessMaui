using NeuroAccessMaui.Services.UI;

namespace NeuroAccessMaui.UI.Pages.Identity.ShowId
{
	/// <summary>
	/// Navigation arguments for Show my ID.
	/// </summary>
	public class ShowIdNavigationArgs : NavigationArgs
	{
		/// <summary>
		/// Creates empty arguments, as required by the navigation service.
		/// </summary>
		public ShowIdNavigationArgs()
			: this(false)
		{
		}

		/// <summary>
		/// Creates arguments for Show my ID.
		/// </summary>
		/// <param name="OpenedFromYourId">If Your ID opened the page, so "See all details" goes back to it.</param>
		public ShowIdNavigationArgs(bool OpenedFromYourId)
		{
			this.OpenedFromYourId = OpenedFromYourId;
		}

		/// <summary>
		/// If Your ID opened the page, so "See all details" goes back to it.
		/// </summary>
		public bool OpenedFromYourId { get; }
	}
}
