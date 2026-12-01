namespace NeuroAccessMaui.UI.Pages.Main.Home
{
	/// <summary>
	/// What Home shows about the user's latest application for a Personal ID, as read by <see cref="HomeApplicationReader"/>.
	/// </summary>
	/// <param name="Row">The row at the bottom of the ID card, or null when no row shows.</param>
	/// <param name="NeedsYou">The item under Needs you, when the application needs changes, or null.</param>
	public sealed record HomeApplicationView(HomeApplicationRow? Row, NeedsYouItem? NeedsYou)
	{
		/// <summary>
		/// Nothing to show, as when there is no application.
		/// </summary>
		public static readonly HomeApplicationView None = new(null, null);
	}
}
