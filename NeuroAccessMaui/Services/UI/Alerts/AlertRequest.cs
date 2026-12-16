namespace NeuroAccessMaui.Services.UI.Alerts
{
	/// <summary>
	/// What an alert shows: its kind, title and text, its buttons, and for some kinds a detail card, a field or text for
	/// support.
	/// </summary>
	/// <remarks>
	/// The sheet shows the main action as a filled button with the plain button below it. Without a main action, the plain
	/// button is the sheet's one filled button. The title says what happened or what is asked, and buttons are verbs that
	/// repeat the action, never Yes, No or OK.
	/// </remarks>
	public sealed class AlertRequest
	{
		/// <summary>
		/// Creates what an alert shows.
		/// </summary>
		/// <param name="Kind">The kind of alert.</param>
		/// <param name="Title">The title, which says what happened or what is asked.</param>
		/// <param name="Message">One or two lines below the title.</param>
		public AlertRequest(AlertKind Kind, string Title, string Message)
		{
			this.Kind = Kind;
			this.Title = Title ?? string.Empty;
			this.Message = Message ?? string.Empty;
		}

		/// <summary>
		/// The kind of alert.
		/// </summary>
		public AlertKind Kind { get; }

		/// <summary>
		/// The title, which says what happened or what is asked.
		/// </summary>
		public string Title { get; }

		/// <summary>
		/// One or two lines below the title.
		/// </summary>
		public string Message { get; }

		/// <summary>
		/// The main action, a verb such as "Delete chat" or "Try again", or null for an alert that only closes.
		/// </summary>
		public string? AcceptText { get; init; }

		/// <summary>
		/// The plain button, or null for the default: Close for a notice or an error, and Cancel for the other kinds.
		/// </summary>
		public string? CancelText { get; init; }

		/// <summary>
		/// The icon on the mark next to the title.
		/// </summary>
		public AlertMark Mark { get; init; } = AlertMark.Default;

		/// <summary>
		/// The bold line of a card below the text, such as the host of a link, or null for no card.
		/// </summary>
		public string? DetailTitle { get; init; }

		/// <summary>
		/// The line below the card's bold line, such as the whole link. It wraps anywhere, so a long link is never cut off.
		/// </summary>
		public string? DetailText { get; init; }

		/// <summary>
		/// The technical text behind an error, which the user can copy for support, or null when there is none.
		/// </summary>
		public string? SupportDetails { get; init; }

		/// <summary>
		/// The hint in a prompt's empty field.
		/// </summary>
		public string? Placeholder { get; init; }

		/// <summary>
		/// The text a prompt's field starts with.
		/// </summary>
		public string? InitialText { get; init; }
	}
}
