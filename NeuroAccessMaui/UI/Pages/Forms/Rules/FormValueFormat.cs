using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace NeuroAccessMaui.UI.Pages.Forms.Rules
{
	/// <summary>
	/// Reads the values a form sends and writes the values the page sends back: dates, times and date-times as ISO 8601,
	/// durations as PT#H#M#S, and numbers with the invariant culture.
	/// </summary>
	public static partial class FormValueFormat
	{
		private const string dateFormat = "yyyy-MM-dd";
		private const string timeFormat = @"hh\:mm\:ss";
		private const string dateTimeFormat = "yyyy-MM-dd'T'HH:mm:ss";
		private static readonly string[] dateTimeFormats =
		[
			"yyyy-MM-dd'T'HH:mm:ss",
			"yyyy-MM-dd'T'HH:mm",
			"yyyy-MM-dd'T'HH:mm:ss.FFFFFFF",
			"yyyy-MM-dd HH:mm:ss",
			"yyyy-MM-dd HH:mm"
		];
		private static readonly string[] timeFormats =
		[
			@"h\:mm\:ss",
			@"h\:mm",
			@"h\:mm\:ss\.FFFFFFF"
		];

		/// <summary>
		/// Reads a date, written as yyyy-MM-dd. A time zone after the date is ignored.
		/// </summary>
		/// <param name="Text">The value from the form.</param>
		/// <param name="Date">The date read, with no time of day.</param>
		/// <returns>If the text is a date.</returns>
		public static bool TryParseDate(string? Text, out DateTime Date)
		{
			Date = default;

			if (string.IsNullOrWhiteSpace(Text))
				return false;

			string Value = Text.Trim();
			if (Value.Length > 10)
				Value = Value[..10];

			if (!DateTime.TryParseExact(Value, dateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime Parsed))
				return false;

			Date = Parsed.Date;
			return true;
		}

		/// <summary>
		/// Writes a date as the form expects it, yyyy-MM-dd.
		/// </summary>
		/// <param name="Date">The date.</param>
		/// <returns>The date as text.</returns>
		public static string FormatDate(DateTime Date)
		{
			return Date.ToString(dateFormat, CultureInfo.InvariantCulture);
		}

		/// <summary>
		/// Reads a time of day, written as HH:mm:ss or HH:mm, with or without fractions of a second. A time zone after the
		/// time is left out of the time read.
		/// </summary>
		/// <param name="Text">The value from the form.</param>
		/// <param name="Time">The time of day read.</param>
		/// <returns>If the text is a time of day.</returns>
		public static bool TryParseTime(string? Text, out TimeSpan Time)
		{
			return TryParseTime(Text, out Time, out _);
		}

		/// <summary>
		/// Reads a time of day, written as HH:mm:ss or HH:mm, with or without fractions of a second, and the time zone after
		/// it, if any. The time is the time as written, in that zone, so it goes back the same way with
		/// <see cref="FormatTime(TimeSpan, string?)"/>.
		/// </summary>
		/// <param name="Text">The value from the form.</param>
		/// <param name="Time">The time of day read, as written.</param>
		/// <param name="Zone">The time zone as written after the time, Z or an offset such as +01:00, or null when there is
		/// none.</param>
		/// <returns>If the text is a time of day.</returns>
		public static bool TryParseTime(string? Text, out TimeSpan Time, out string? Zone)
		{
			Time = default;
			Zone = null;

			if (string.IsNullOrWhiteSpace(Text))
				return false;

			string Value = StripZone(Text.Trim(), out string? ZoneText);

			if (!TimeSpan.TryParseExact(Value, timeFormats, CultureInfo.InvariantCulture, out TimeSpan Parsed))
				return false;

			if (Parsed < TimeSpan.Zero || Parsed >= TimeSpan.FromDays(1))
				return false;

			Time = Parsed;
			Zone = ZoneText;
			return true;
		}

		/// <summary>
		/// Writes a time of day as the form expects it, HH:mm:ss.
		/// </summary>
		/// <param name="Time">The time of day.</param>
		/// <returns>The time as text.</returns>
		public static string FormatTime(TimeSpan Time)
		{
			TimeSpan Whole = new(Time.Hours, Time.Minutes, Time.Seconds);
			return Whole.ToString(timeFormat, CultureInfo.InvariantCulture);
		}

		/// <summary>
		/// Writes a time of day as the form expects it, HH:mm:ss, followed by the time zone the form gave it in, if any.
		/// </summary>
		/// <param name="Time">The time of day, in <paramref name="Zone"/>.</param>
		/// <param name="Zone">The time zone as the form wrote it, such as Z or +01:00, or null.</param>
		/// <returns>The time as text.</returns>
		public static string FormatTime(TimeSpan Time, string? Zone)
		{
			return FormatTime(Time) + (Zone ?? string.Empty);
		}

		/// <summary>
		/// Reads an XML date and time, such as 2027-03-01T09:30:00, 2027-03-01T08:30:00Z or 2027-03-01T09:30:00+01:00.
		/// </summary>
		/// <param name="Text">The value from the form.</param>
		/// <param name="Zone">The time zone the user sees times in.</param>
		/// <param name="Value">The date and time, in <paramref name="Zone"/> when the text has a time zone, otherwise as written.</param>
		/// <param name="HasZone">If the text has a time zone, so the value goes back in UTC.</param>
		/// <returns>If the text is a date and time.</returns>
		public static bool TryParseDateTime(string? Text, TimeZoneInfo Zone, out DateTime Value, out bool HasZone)
		{
			Value = default;
			HasZone = false;

			if (string.IsNullOrWhiteSpace(Text))
				return false;

			string Body = StripZone(Text.Trim(), out string? ZoneText);

			if (!DateTime.TryParseExact(Body, dateTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime Local))
				return false;

			if (ZoneText is null)
			{
				Value = DateTime.SpecifyKind(Local, DateTimeKind.Unspecified);
				return true;
			}

			TimeSpan Offset;
			if (ZoneText == "Z")
				Offset = TimeSpan.Zero;
			else if (!TryParseOffset(ZoneText, out Offset))
				return false;

			DateTime Utc = DateTime.SpecifyKind(Local - Offset, DateTimeKind.Utc);
			Value = DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(Utc, Zone), DateTimeKind.Unspecified);
			HasZone = true;
			return true;
		}

		/// <summary>
		/// Writes a date and time as the form expects it: yyyy-MM-ddTHH:mm:ss, in UTC with a Z when the form gave a time zone.
		/// </summary>
		/// <param name="Value">The date and time as the user picked it, in <paramref name="Zone"/>.</param>
		/// <param name="AsUtc">If the value goes back in UTC.</param>
		/// <param name="Zone">The time zone the user picked the time in.</param>
		/// <returns>The date and time as text.</returns>
		public static string FormatDateTime(DateTime Value, bool AsUtc, TimeZoneInfo Zone)
		{
			DateTime Whole = new(Value.Year, Value.Month, Value.Day, Value.Hour, Value.Minute, Value.Second, DateTimeKind.Unspecified);

			if (!AsUtc)
				return Whole.ToString(dateTimeFormat, CultureInfo.InvariantCulture);

			// A time skipped when the clocks go forward doesn't exist in the zone; it is read as the hour after.
			if (Zone.IsInvalidTime(Whole))
				Whole = Whole.AddHours(1);

			DateTime Utc = TimeZoneInfo.ConvertTimeToUtc(Whole, Zone);
			return Utc.ToString(dateTimeFormat, CultureInfo.InvariantCulture) + "Z";
		}

		/// <summary>
		/// Tells if a text is written as an ISO 8601 duration, such as PT1H30M, P2D or P1Y2M.
		/// </summary>
		/// <param name="Text">The text.</param>
		/// <returns>If it is a duration.</returns>
		public static bool IsDurationText(string? Text)
		{
			if (string.IsNullOrWhiteSpace(Text))
				return false;

			string Value = Text.Trim();
			if (Value.Length > 64)
				return false;

			return AnyDuration().IsMatch(Value);
		}

		/// <summary>
		/// Reads a duration the page can edit as hours, minutes and seconds: a positive ISO 8601 duration with days, hours,
		/// minutes and whole seconds. Days count as 24 hours. Years, months, weeks, signs and fractions of a second can't be
		/// edited that way.
		/// </summary>
		/// <param name="Text">The value from the form.</param>
		/// <param name="Duration">The duration read.</param>
		/// <returns>If the text is a duration the page can edit as hours, minutes and seconds.</returns>
		public static bool TryParseDuration(string? Text, out FormDuration Duration)
		{
			Duration = default;

			if (string.IsNullOrWhiteSpace(Text))
				return false;

			string Value = Text.Trim();
			if (Value.Length > 64)
				return false;

			Match M = EditableDuration().Match(Value);
			if (!M.Success)
				return false;

			if (!M.Groups["d"].Success && !M.Groups["h"].Success && !M.Groups["m"].Success && !M.Groups["s"].Success)
				return false;

			if (M.Groups["t"].Success && !M.Groups["h"].Success && !M.Groups["m"].Success && !M.Groups["s"].Success)
				return false;

			if (!TryGroup(M, "d", out long Days) || !TryGroup(M, "h", out long Hours) || !TryGroup(M, "m", out long Minutes) ||
				!TryGroup(M, "s", out long Seconds))
			{
				return false;
			}

			long AllHours = Days * 24 + Hours;
			if (AllHours > int.MaxValue || Minutes > int.MaxValue || Seconds > int.MaxValue)
				return false;

			Duration = new FormDuration((int)AllHours, (int)Minutes, (int)Seconds);
			return true;
		}

		/// <summary>
		/// Writes a duration as the form expects it, such as PT1H30M. A duration of zero is written PT0S.
		/// </summary>
		/// <param name="Duration">The duration.</param>
		/// <returns>The duration as text.</returns>
		public static string FormatDuration(FormDuration Duration)
		{
			StringBuilder Text = new("PT");

			if (Duration.Hours > 0)
			{
				Text.Append(Duration.Hours.ToString(CultureInfo.InvariantCulture));
				Text.Append('H');
			}

			if (Duration.Minutes > 0)
			{
				Text.Append(Duration.Minutes.ToString(CultureInfo.InvariantCulture));
				Text.Append('M');
			}

			if (Duration.Seconds > 0 || (Duration.Hours <= 0 && Duration.Minutes <= 0))
			{
				Text.Append(Math.Max(Duration.Seconds, 0).ToString(CultureInfo.InvariantCulture));
				Text.Append('S');
			}

			return Text.ToString();
		}

		/// <summary>
		/// Reads a number as forms write it, with the invariant culture, such as -12.5 or 1E2.
		/// </summary>
		/// <param name="Text">The value from the form.</param>
		/// <param name="Value">The number read.</param>
		/// <returns>If the text is a number that fits a decimal.</returns>
		public static bool TryParseNumber(string? Text, out decimal Value)
		{
			Value = 0;

			if (string.IsNullOrWhiteSpace(Text))
				return false;

			return decimal.TryParse(Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out Value);
		}

		/// <summary>
		/// Writes a number as forms expect it, with the invariant culture: a point for decimals and no grouping.
		/// </summary>
		/// <param name="Value">The number.</param>
		/// <returns>The number as text.</returns>
		public static string FormatNumber(decimal Value)
		{
			return Value.ToString(CultureInfo.InvariantCulture);
		}

		/// <summary>
		/// Shows a number the way the user reads and types numbers: with the app's culture and no grouping.
		/// </summary>
		/// <param name="Value">The number.</param>
		/// <param name="Culture">The app's culture.</param>
		/// <returns>The number as the user reads it.</returns>
		public static string DisplayNumber(decimal Value, CultureInfo Culture)
		{
			return Value.ToString(Culture);
		}

		private static string StripZone(string Text, out string? Zone)
		{
			Zone = null;

			if (Text.EndsWith('Z') || Text.EndsWith('z'))
			{
				Zone = "Z";
				return Text[..^1];
			}

			// An offset is +hh:mm or -hh:mm at the end, after the time. The date's own minus signs come before the T.
			int TimeStart = Text.IndexOf('T');
			if (TimeStart < 0)
				TimeStart = Text.IndexOf(' ');

			if (Text.Length >= 6)
			{
				int Sign = Text.Length - 6;
				char C = Text[Sign];
				if ((C == '+' || C == '-') && Sign > TimeStart && Text[^3] == ':')
				{
					Zone = Text[Sign..];
					return Text[..Sign];
				}
			}

			return Text;
		}

		private static bool TryParseOffset(string Text, out TimeSpan Offset)
		{
			Offset = TimeSpan.Zero;

			if (Text.Length != 6 || (Text[0] != '+' && Text[0] != '-'))
				return false;

			if (!int.TryParse(Text.AsSpan(1, 2), NumberStyles.None, CultureInfo.InvariantCulture, out int Hours) ||
				!int.TryParse(Text.AsSpan(4, 2), NumberStyles.None, CultureInfo.InvariantCulture, out int Minutes))
			{
				return false;
			}

			if (Hours > 14 || Minutes > 59)
				return false;

			Offset = new TimeSpan(Hours, Minutes, 0);
			if (Text[0] == '-')
				Offset = -Offset;

			return true;
		}

		private static bool TryGroup(Match M, string Name, out long Value)
		{
			Value = 0;

			Group G = M.Groups[Name];
			if (!G.Success)
				return true;

			return long.TryParse(G.Value, NumberStyles.None, CultureInfo.InvariantCulture, out Value);
		}

		/// <summary>
		/// Any ISO 8601 duration, with an optional sign, years, months, weeks, days, and time parts with fractions of a second.
		/// </summary>
		[GeneratedRegex(@"^-?P(?=\d|T\d)(\d+Y)?(\d+M)?(\d+W)?(\d+D)?(T(?=\d)(\d+H)?(\d+M)?(\d+(\.\d+)?S)?)?$")]
		private static partial Regex AnyDuration();

		/// <summary>
		/// A duration with days, hours, minutes and whole seconds only.
		/// </summary>
		[GeneratedRegex(@"^P(?:(?<d>\d{1,9})D)?(?<t>T(?:(?<h>\d{1,9})H)?(?:(?<m>\d{1,9})M)?(?:(?<s>\d{1,9})S)?)?$")]
		private static partial Regex EditableDuration();
	}
}
