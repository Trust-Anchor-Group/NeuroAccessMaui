using System.Text;

namespace NeuroAccessMaui.Services.UI.Alerts
{
	/// <summary>
	/// The rules of the app's alerts that need no page: which buttons a sheet shows, which taps close it, where it is shown,
	/// and the text for support.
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
		/// Gets the text of an alert shown in the phone's own alert, which has no detail card: the message, and below it the
		/// card's lines, so a question before a link still says where the link goes.
		/// </summary>
		/// <param name="Request">What the alert shows.</param>
		/// <returns>The text.</returns>
		public static string PhoneMessage(AlertRequest Request)
		{
			ArgumentNullException.ThrowIfNull(Request);

			bool HasTitle = !string.IsNullOrWhiteSpace(Request.DetailTitle);
			bool HasText = !string.IsNullOrWhiteSpace(Request.DetailText);

			if (!HasTitle && !HasText)
				return Request.Message;

			StringBuilder Text = new(Request.Message);

			if (Text.Length > 0)
				Text.Append("\n\n");

			if (HasTitle)
				Text.Append(Request.DetailTitle);

			if (HasTitle && HasText)
				Text.Append('\n');

			if (HasText)
				Text.Append(Request.DetailText);

			return Text.ToString();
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
