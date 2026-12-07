using System.Text;

namespace NeuroAccessMaui.Services.UI.Alerts
{
	/// <summary>
	/// The rules of the app's alerts that need no page: which buttons a sheet shows, which taps close it, where it is shown,
	/// and how the calls written for the phone's own alerts map to the kinds of alert.
	/// </summary>
	public static class AlertRules
	{
		private const int maxSupportExceptions = 8;

		/// <summary>
		/// Tells if a tap outside the sheet closes it, as Cancel does. A confirm before something that can't be undone only
		/// closes with its buttons and Back, so a stray tap never removes or cancels anything.
		/// </summary>
		/// <param name="Kind">The kind of alert.</param>
		/// <returns>If a tap outside the sheet closes it.</returns>
		public static bool ClosesOnOutsideTap(AlertKind Kind)
		{
			return Kind != AlertKind.Confirm;
		}

		/// <summary>
		/// Tells if an alert has a main action, shown as a filled button above the plain one.
		/// </summary>
		/// <param name="Request">What the alert shows.</param>
		/// <returns>If the alert has a main action.</returns>
		public static bool HasMainAction(AlertRequest Request)
		{
			ArgumentNullException.ThrowIfNull(Request);
			return !string.IsNullOrWhiteSpace(Request.AcceptText);
		}

		/// <summary>
		/// Gets the text of an alert's plain button: the request's own, or else Close for a notice or an error and Cancel for
		/// the other kinds.
		/// </summary>
		/// <param name="Request">What the alert shows.</param>
		/// <param name="CloseText">The word for Close, in the user's language.</param>
		/// <param name="CancelText">The word for Cancel, in the user's language.</param>
		/// <returns>The text of the plain button.</returns>
		public static string PlainButtonText(AlertRequest Request, string CloseText, string CancelText)
		{
			ArgumentNullException.ThrowIfNull(Request);

			if (!string.IsNullOrWhiteSpace(Request.CancelText))
				return Request.CancelText;

			return Request.Kind is AlertKind.Notice or AlertKind.Error ? CloseText : CancelText;
		}

		/// <summary>
		/// Picks where an alert is shown: in the app's own sheet when the app's shell shows, in the phone's own alert on a
		/// page outside the shell, and nowhere before the app has a page.
		/// </summary>
		/// <param name="HasPage">If the app's window has a page.</param>
		/// <param name="PageIsShell">If that page is the app's shell, which has a layer for alerts.</param>
		/// <returns>Where the alert is shown.</returns>
		public static AlertPresenter PresenterFor(bool HasPage, bool PageIsShell)
		{
			if (!HasPage)
				return AlertPresenter.None;

			return PageIsShell ? AlertPresenter.Sheet : AlertPresenter.Phone;
		}

		/// <summary>
		/// Picks the kind of alert for a call written for the phone's own alert: a question when it has two buttons, an
		/// error when its title is the general error title, and otherwise a notice.
		/// </summary>
		/// <param name="Accept">The text of the call's accept button, if any.</param>
		/// <param name="Cancel">The text of the call's cancel button, if any.</param>
		/// <param name="IsErrorTitle">If the call's title is the general error title.</param>
		/// <returns>The kind of alert.</returns>
		public static AlertKind LegacyKind(string? Accept, string? Cancel, bool IsErrorTitle)
		{
			if (!string.IsNullOrWhiteSpace(Accept) && !string.IsNullOrWhiteSpace(Cancel))
				return AlertKind.Question;

			return IsErrorTitle ? AlertKind.Error : AlertKind.Notice;
		}

		/// <summary>
		/// Gets the text of the one button of a call written for the phone's own alert with at most one button. A blank
		/// button, or OK, gives null, so the sheet says Close instead.
		/// </summary>
		/// <param name="Accept">The text of the call's accept button, if any.</param>
		/// <param name="Cancel">The text of the call's cancel button, if any.</param>
		/// <param name="OkText">The word for OK, in the user's language.</param>
		/// <returns>The button's text, or null for the default.</returns>
		public static string? LegacyCloseText(string? Accept, string? Cancel, string OkText)
		{
			string? Button = !string.IsNullOrWhiteSpace(Cancel) ? Cancel : Accept;

			if (string.IsNullOrWhiteSpace(Button))
				return null;

			if (string.Equals(Button.Trim(), OkText?.Trim(), StringComparison.OrdinalIgnoreCase))
				return null;

			return Button;
		}

		/// <summary>
		/// Gets the technical text behind an error, for the user to copy for support: the type and message of the error and
		/// of each error inside it, one on each line.
		/// </summary>
		/// <param name="Exception">The error.</param>
		/// <returns>The text.</returns>
		public static string SupportText(Exception Exception)
		{
			ArgumentNullException.ThrowIfNull(Exception);

			StringBuilder Text = new();
			Exception? Current = Exception;

			for (int i = 0; i < maxSupportExceptions && Current is not null; i++)
			{
				if (i > 0)
					Text.AppendLine();

				Text.Append(Current.GetType().FullName);
				Text.Append(": ");
				Text.Append(Current.Message);

				Current = Current.InnerException;
			}

			return Text.ToString();
		}
	}
}
