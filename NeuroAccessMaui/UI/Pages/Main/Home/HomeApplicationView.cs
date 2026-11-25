namespace NeuroAccessMaui.UI.Pages.Main.Home
{
	/// <summary>
	/// What Home shows about a sent application for a Personal ID that is not finished, as read by
	/// <see cref="HomeApplicationReader"/>.
	/// </summary>
	/// <param name="Card">The card that takes the ID card's place, when the user has no verified Personal ID, or null.</param>
	/// <param name="Renewal">The application shown as a row at the bottom of a verified ID card, or null.</param>
	/// <param name="NeedsYou">The item under Needs you, when the application needs changes, or null.</param>
	public sealed record HomeApplicationView(HomeApplicationCard? Card, HomeApplicationCard? Renewal, NeedsYouItem? NeedsYou)
	{
		/// <summary>
		/// Nothing to show, as when no application is running.
		/// </summary>
		public static readonly HomeApplicationView None = new(null, null, null);
	}
}
