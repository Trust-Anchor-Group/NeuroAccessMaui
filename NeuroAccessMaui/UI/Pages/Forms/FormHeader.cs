namespace NeuroAccessMaui.UI.Pages.Forms
{
	/// <summary>
	/// The top of a form page: who the form is from and what it is for, and what its button and closing toast say.
	/// </summary>
	public sealed class FormHeader
	{
		/// <summary>
		/// The page title, such as "Living room lamp" or "Questions from Video check". When empty, the form's own title is used.
		/// </summary>
		public string Title { get; init; } = string.Empty;

		/// <summary>
		/// A short line under the title, such as "Control", or null.
		/// </summary>
		public string? Subtitle { get; init; }

		/// <summary>
		/// Where the form comes from, such as "From review.example.com", shown with a lock icon, or null.
		/// </summary>
		public string? SourceLine { get; init; }

		/// <summary>
		/// A paragraph under the header, such as who gets the answers, or null.
		/// </summary>
		public string? Intro { get; init; }

		/// <summary>
		/// The address of the service's logo, shown in a logo strip at the top, or null.
		/// </summary>
		public string? LogoUrl { get; init; }

		/// <summary>
		/// The logo's width as the service gives it, or 0 when not known.
		/// </summary>
		public int LogoWidth { get; init; }

		/// <summary>
		/// The logo's height as the service gives it, or 0 when not known.
		/// </summary>
		public int LogoHeight { get; init; }

		/// <summary>
		/// The text on the send button, such as "Send to Video check". When the page sends only changes, it says
		/// "Apply {n} changes" instead.
		/// </summary>
		public string SubmitText { get; init; } = string.Empty;

		/// <summary>
		/// The toast shown when the page closes after the form is done, such as "Sent to Video check", or null.
		/// </summary>
		public string? DoneToast { get; init; }
	}
}
