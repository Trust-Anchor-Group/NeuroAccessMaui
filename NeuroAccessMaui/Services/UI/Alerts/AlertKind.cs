namespace NeuroAccessMaui.Services.UI.Alerts
{
	/// <summary>
	/// The kinds of alert the app shows in its own sheet. Each kind has its own mark and colour, and its own rule for a tap
	/// outside the sheet.
	/// </summary>
	public enum AlertKind
	{
		/// <summary>
		/// A question that picks the way on, such as opening a link. Blue.
		/// </summary>
		Question,

		/// <summary>
		/// A question before something that can't be undone, such as deleting. Red, and a tap outside the sheet does not
		/// close it, so a stray tap never removes or cancels anything.
		/// </summary>
		Confirm,

		/// <summary>
		/// Something didn't work. Orange.
		/// </summary>
		Error,

		/// <summary>
		/// Something the user should know, with one button that closes it. Blue.
		/// </summary>
		Notice,

		/// <summary>
		/// A question the user answers by typing. Blue.
		/// </summary>
		Prompt
	}
}
