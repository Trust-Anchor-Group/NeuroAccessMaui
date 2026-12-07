using Waher.Runtime.Inventory;

namespace NeuroAccessMaui.Services.UI.Alerts
{
	/// <summary>
	/// Shows the app's own alerts: a sheet that rises from the bottom, above the page and above any open sheet, such as the
	/// PIN sheet, without closing it. Alerts show one at a time, in the order they were asked for, and every method can be
	/// called from any thread.
	/// </summary>
	/// <remarks>
	/// Back closes an alert as Cancel does, and never leaves the page under it. A tap outside the sheet does the same, except
	/// for a <see cref="AlertKind.Confirm"/>. Alerts are not popups: they are not on the popup service's stack, and closing
	/// every popup leaves them open.
	/// </remarks>
	[DefaultImplementation(typeof(AlertService))]
	public interface IAlertService
	{
		/// <summary>
		/// Shows an alert, and waits for the user's answer.
		/// </summary>
		/// <param name="Request">What the alert shows.</param>
		/// <returns>How the user answered.</returns>
		Task<AlertAnswer> ShowAsync(AlertRequest Request);

		/// <summary>
		/// Asks a question that picks the way on, such as "Open the link?".
		/// </summary>
		/// <param name="Title">The question.</param>
		/// <param name="Message">One or two lines about it.</param>
		/// <param name="AcceptText">The main action, a verb such as "Open link".</param>
		/// <param name="CancelText">The plain button, or null for Cancel.</param>
		/// <param name="Mark">The icon next to the question.</param>
		/// <returns>If the user took the main action.</returns>
		Task<bool> AskAsync(string Title, string Message, string AcceptText, string? CancelText = null,
			AlertMark Mark = AlertMark.Default);

		/// <summary>
		/// Asks before something that can't be undone, such as deleting. The main action is red, and a tap outside the sheet
		/// does not close it.
		/// </summary>
		/// <param name="Title">The question, such as "Delete the chat with Anna?".</param>
		/// <param name="Message">What happens, and that it can't be undone.</param>
		/// <param name="AcceptText">The main action, a verb such as "Delete chat".</param>
		/// <param name="CancelText">The plain button, or null for Cancel.</param>
		/// <param name="Mark">The icon next to the question.</param>
		/// <returns>If the user took the main action.</returns>
		Task<bool> ConfirmAsync(string Title, string Message, string AcceptText, string? CancelText = null,
			AlertMark Mark = AlertMark.Default);

		/// <summary>
		/// Tells the user something they should know, with one button that closes the sheet. A short note that something was
		/// done or copied is a toast instead.
		/// </summary>
		/// <param name="Title">What happened.</param>
		/// <param name="Message">One or two lines about it.</param>
		/// <param name="CloseText">The button, or null for Close.</param>
		/// <returns>A task that completes when the sheet has closed.</returns>
		Task ShowNoticeAsync(string Title, string Message, string? CloseText = null);

		/// <summary>
		/// Tells the user that something didn't work.
		/// </summary>
		/// <param name="Title">What failed, such as "The payment wasn't sent".</param>
		/// <param name="Message">Why, and what happened to the user's data.</param>
		/// <param name="TryAgainText">A button to try again, only where trying again can help, or null for none.</param>
		/// <param name="SupportDetails">The technical text the user can copy for support, or null for none.</param>
		/// <returns>If the user chose to try again.</returns>
		Task<bool> ShowErrorAsync(string Title, string Message, string? TryAgainText = null, string? SupportDetails = null);

		/// <summary>
		/// Tells the user that something didn't work, from an error: in plain words, with the technical text for support.
		/// </summary>
		/// <param name="Exception">The error.</param>
		/// <param name="Title">What failed, or null for a general title.</param>
		/// <returns>A task that completes when the sheet has closed.</returns>
		Task ShowExceptionAsync(Exception Exception, string? Title = null);

		/// <summary>
		/// Asks the user to type an answer. The sheet rises with the keyboard and the field gets the focus.
		/// </summary>
		/// <param name="Title">What is asked.</param>
		/// <param name="Message">One or two lines about it.</param>
		/// <param name="AcceptText">The main action, a verb such as "Send request".</param>
		/// <param name="CancelText">The plain button, or null for Cancel.</param>
		/// <param name="Placeholder">The hint in the empty field, if any.</param>
		/// <param name="InitialText">The text the field starts with, if any.</param>
		/// <returns>What the user typed, or null if they closed the sheet without the main action.</returns>
		Task<string?> PromptAsync(string Title, string Message, string AcceptText, string? CancelText = null,
			string? Placeholder = null, string? InitialText = null);
	}
}
