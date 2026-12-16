namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// Which action on the user's ID <see cref="IdConfirmSheet"/> asks about. Each has its own words and its own automation
	/// ids, so a test can tell the sheets apart.
	/// </summary>
	public enum IdConfirmKind
	{
		/// <summary>
		/// Moving the ID to a new phone.
		/// </summary>
		Move,

		/// <summary>
		/// Reporting the ID as misused, which blocks it for good.
		/// </summary>
		Report,

		/// <summary>
		/// Removing the ID from the app and starting over with a new one.
		/// </summary>
		StartOver,

		/// <summary>
		/// Stopping a Personal ID for good and going back to the basic ID.
		/// </summary>
		StopPersonal
	}
}
