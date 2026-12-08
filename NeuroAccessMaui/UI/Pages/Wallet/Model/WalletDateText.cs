using System.Globalization;

namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// Writes the times of payments the way the wallet shows them: short in lists, and with the time of day on a payment's
	/// own page.
	/// </summary>
	public static class WalletDateText
	{
		/// <summary>
		/// How many days back a date is written as its weekday.
		/// </summary>
		private const int weekdayDays = 6;

		/// <summary>
		/// Writes when something happened, short, for a row in a list.
		/// </summary>
		/// <param name="When">When it happened, in local time.</param>
		/// <param name="Now">The current local time.</param>
		/// <param name="Culture">The language to write it in.</param>
		/// <param name="YesterdayText">The word for yesterday.</param>
		/// <returns>The time of day for today, the word for yesterday, the weekday for the last week, and the date for
		/// anything older.</returns>
		public static string Short(DateTime When, DateTime Now, CultureInfo Culture, string YesterdayText)
		{
			int DaysAgo = (Now.Date - When.Date).Days;

			if (DaysAgo == 0)
				return When.ToString("t", Culture);
			else if (DaysAgo == 1)
				return YesterdayText;
			else if (DaysAgo > 1 && DaysAgo <= weekdayDays)
				return When.ToString("ddd", Culture);
			else
				return Date(When, Now, Culture);
		}

		/// <summary>
		/// Writes a date, with its weekday and without the year when it is this year.
		/// </summary>
		/// <param name="When">The date, in local time.</param>
		/// <param name="Now">The current local time.</param>
		/// <param name="Culture">The language to write it in.</param>
		/// <returns>The date, such as "Fri 20 Nov", or the short date with the year for another year.</returns>
		public static string Date(DateTime When, DateTime Now, CultureInfo Culture)
		{
			if (When.Year != Now.Year)
				return When.ToString("d", Culture);

			string MonthDay = Culture.DateTimeFormat.MonthDayPattern.Replace("MMMM", "MMM", StringComparison.Ordinal);
			return When.ToString("ddd", Culture) + " " + When.ToString(MonthDay, Culture);
		}

		/// <summary>
		/// Writes when something happened, with the time of day, for the page of one payment.
		/// </summary>
		/// <param name="When">When it happened, in local time.</param>
		/// <param name="Now">The current local time.</param>
		/// <param name="Culture">The language to write it in.</param>
		/// <param name="TodayText">The word for today.</param>
		/// <param name="YesterdayText">The word for yesterday.</param>
		/// <returns>The day and the time, such as "Today, 12:04" or "Mon 16 Nov, 12:04".</returns>
		public static string WithTime(DateTime When, DateTime Now, CultureInfo Culture, string TodayText, string YesterdayText)
		{
			int DaysAgo = (Now.Date - When.Date).Days;
			string Day;

			if (DaysAgo == 0)
				Day = TodayText;
			else if (DaysAgo == 1)
				Day = YesterdayText;
			else
				Day = Date(When, Now, Culture);

			return Day + ", " + When.ToString("t", Culture);
		}

		/// <summary>
		/// Writes when the balance was last checked with the server, for the line under the amount.
		/// </summary>
		/// <param name="When">When it was checked, in local time.</param>
		/// <param name="Now">The current local time.</param>
		/// <param name="Culture">The language to write it in.</param>
		/// <returns>The time of day for today, such as "12:04", and the date and the time for another day, such as
		/// "Mon 16 Nov, 12:04".</returns>
		public static string Checked(DateTime When, DateTime Now, CultureInfo Culture)
		{
			string Time = When.ToString("t", Culture);

			if (When.Date == Now.Date)
				return Time;

			return Date(When, Now, Culture) + ", " + Time;
		}

		/// <summary>
		/// Gives a time in local time. Times from the server are in UTC; other times are taken as local already.
		/// </summary>
		/// <param name="Time">The time.</param>
		/// <returns>The local time.</returns>
		public static DateTime ToLocal(DateTime Time)
		{
			return Time.Kind == DateTimeKind.Utc ? Time.ToLocalTime() : Time;
		}
	}
}
