namespace NeuroAccessMaui.UI.Pages.Identity.ViewIdentity
{
	/// <summary>
	/// Which actions the ID page offers. The user's own ID can be shown, shared, renewed, moved, reported and started over, and
	/// a Personal ID can be stopped; someone else's ID can be messaged and added to or removed from the contacts. Another ID of
	/// the user's offers nothing.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. Made by <see cref="IdentityViewRules.ActionsFor"/>.
	/// </remarks>
	public sealed record IdentityPageActions
	{
		/// <summary>
		/// If Show my ID and Share show. They do when the user's own ID can be shown: it is approved and has not expired.
		/// </summary>
		public bool ShowsShowId { get; init; }

		/// <summary>
		/// If "Renew or change details" shows, which opens the user's ID applications.
		/// </summary>
		public bool ShowsRenew { get; init; }

		/// <summary>
		/// If "Move to a new phone" shows.
		/// </summary>
		public bool ShowsMove { get; init; }

		/// <summary>
		/// If "Report ID as misused" shows. It does while the ID is approved or being checked, since an ID that is blocked,
		/// replaced or not approved can't be misused.
		/// </summary>
		public bool ShowsReportMisused { get; init; }

		/// <summary>
		/// If "Start over with a new ID" shows. It does for any ID but a Personal ID that is approved, where "Stop using this
		/// Personal ID" takes its place.
		/// </summary>
		public bool ShowsStartOver { get; init; }

		/// <summary>
		/// If "Stop using this Personal ID" shows, which takes the user back to the basic ID. It does for the user's own
		/// Personal ID while it is approved, also when it has expired or expires soon.
		/// </summary>
		public bool ShowsStopPersonalId { get; init; }

		/// <summary>
		/// If Message shows, which opens a chat with the person whose ID it is.
		/// </summary>
		public bool ShowsMessage { get; init; }

		/// <summary>
		/// If "Add contact" shows, for someone who is not a contact.
		/// </summary>
		public bool ShowsAddContact { get; init; }

		/// <summary>
		/// If "Remove contact" shows, for someone who is a contact.
		/// </summary>
		public bool ShowsRemoveContact { get; init; }

		/// <summary>
		/// If the code of someone else's ID can be shown, shared and its link copied. The code only lets whoever scans it ask
		/// that person for their ID, so it needs no prompt.
		/// </summary>
		public bool ShowsTheirCode { get; init; }

		/// <summary>
		/// If the first card of actions on the user's own ID shows: renew, and move to a new phone.
		/// </summary>
		public bool ShowsChangeActions => this.ShowsRenew || this.ShowsMove;

		/// <summary>
		/// If any of the actions that can't be undone shows: stop using the Personal ID, report as misused, and start over.
		/// </summary>
		public bool ShowsEndActions => this.ShowsStopPersonalId || this.ShowsReportMisused || this.ShowsStartOver;

		/// <summary>
		/// If any action on the user's own ID shows, apart from Show my ID and Share.
		/// </summary>
		public bool HasOwnActions => this.ShowsChangeActions || this.ShowsEndActions;

		/// <summary>
		/// If any of the actions on the ID on this phone shows: move it, report it as misused, or start over. Profile lists
		/// them together.
		/// </summary>
		public bool HasPhoneActions => this.ShowsMove || this.ShowsReportMisused || this.ShowsStartOver;

		/// <summary>
		/// If any action for someone else's ID shows.
		/// </summary>
		public bool HasContactActions => this.ShowsMessage || this.ShowsAddContact || this.ShowsRemoveContact;
	}
}
