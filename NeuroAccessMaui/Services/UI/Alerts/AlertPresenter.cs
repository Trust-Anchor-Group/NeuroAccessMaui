namespace NeuroAccessMaui.Services.UI.Alerts
{
	/// <summary>
	/// Where an alert is shown.
	/// </summary>
	public enum AlertPresenter
	{
		/// <summary>
		/// In the app's own sheet, on the alert layer of the app's shell, above the page and any open sheets.
		/// </summary>
		Sheet,

		/// <summary>
		/// In the phone's own alert, on a page outside the app's shell, such as the page shown when the app could not start.
		/// </summary>
		Phone,

		/// <summary>
		/// Nowhere, because the app has no page yet. The alert counts as closed without its main action.
		/// </summary>
		None
	}
}
