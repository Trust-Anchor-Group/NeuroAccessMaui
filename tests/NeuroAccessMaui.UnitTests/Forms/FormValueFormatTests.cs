using System.Globalization;
using NeuroAccessMaui.UI.Pages.Forms.Rules;

namespace NeuroAccessMaui.UnitTests.Forms;

/// <summary>
/// Checks how the form page reads the values a form sends and writes the values it sends back: ISO dates, times and
/// date-times, durations as PT#H#M#S, colours as hexadecimal digits, and numbers with the invariant culture.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class FormValueFormatTests
{
	private static readonly TimeZoneInfo plusOne = TimeZoneInfo.CreateCustomTimeZone("Forms+01", TimeSpan.FromHours(1), "Forms+01", "Forms+01");

	/// <summary>Reads dates as yyyy-MM-dd, with or without a time zone, and writes them back the same way.</summary>
	[TestMethod]
	public void Test_01_Dates()
	{
		Assert.IsTrue(FormValueFormat.TryParseDate("2027-03-01", out DateTime Date));
		Assert.AreEqual(new DateTime(2027, 3, 1), Date);
		Assert.IsTrue(FormValueFormat.TryParseDate("2027-03-01Z", out Date));
		Assert.AreEqual(new DateTime(2027, 3, 1), Date);
		Assert.IsTrue(FormValueFormat.TryParseDate("2027-03-01+02:00", out Date));
		Assert.AreEqual(new DateTime(2027, 3, 1), Date);
		Assert.IsFalse(FormValueFormat.TryParseDate("1 March 2027", out _));
		Assert.IsFalse(FormValueFormat.TryParseDate("2027-13-01", out _));
		Assert.IsFalse(FormValueFormat.TryParseDate(null, out _));

		Assert.AreEqual("2027-03-01", FormValueFormat.FormatDate(new DateTime(2027, 3, 1, 15, 30, 0)));
	}

	/// <summary>Reads times of day with or without seconds, and writes them as HH:mm:ss.</summary>
	[TestMethod]
	public void Test_02_Times()
	{
		Assert.IsTrue(FormValueFormat.TryParseTime("09:30:00", out TimeSpan Time));
		Assert.AreEqual(new TimeSpan(9, 30, 0), Time);
		Assert.IsTrue(FormValueFormat.TryParseTime("09:30", out Time));
		Assert.AreEqual(new TimeSpan(9, 30, 0), Time);
		Assert.IsTrue(FormValueFormat.TryParseTime("23:59:59.5", out Time));
		Assert.AreEqual(new TimeSpan(0, 23, 59, 59, 500), Time);
		Assert.IsTrue(FormValueFormat.TryParseTime("09:30:00Z", out Time));
		Assert.AreEqual(new TimeSpan(9, 30, 0), Time);
		Assert.IsFalse(FormValueFormat.TryParseTime("24:00:00", out _));
		Assert.IsFalse(FormValueFormat.TryParseTime("half past nine", out _));

		Assert.AreEqual("09:30:00", FormValueFormat.FormatTime(new TimeSpan(9, 30, 0)));
		Assert.AreEqual("23:59:59", FormValueFormat.FormatTime(new TimeSpan(0, 23, 59, 59, 900)));
	}

	/// <summary>Keeps the time zone a time of day came with: the time reads as written, and goes back in the same zone.</summary>
	[TestMethod]
	public void Test_02a_TimeZoneRoundTrip()
	{
		Assert.IsTrue(FormValueFormat.TryParseTime("09:30:00Z", out TimeSpan Time, out string? Zone));
		Assert.AreEqual(new TimeSpan(9, 30, 0), Time);
		Assert.AreEqual("Z", Zone);
		Assert.AreEqual("10:15:00Z", FormValueFormat.FormatTime(new TimeSpan(10, 15, 0), Zone));

		Assert.IsTrue(FormValueFormat.TryParseTime("09:30+01:00", out Time, out Zone));
		Assert.AreEqual(new TimeSpan(9, 30, 0), Time);
		Assert.AreEqual("+01:00", Zone);
		Assert.AreEqual("09:30:00+01:00", FormValueFormat.FormatTime(Time, Zone));

		Assert.IsTrue(FormValueFormat.TryParseTime("09:30:00-05:00", out Time, out Zone));
		Assert.AreEqual("-05:00", Zone);
		Assert.AreEqual("09:30:00-05:00", FormValueFormat.FormatTime(Time, Zone));

		Assert.IsTrue(FormValueFormat.TryParseTime("09:30:00", out Time, out Zone));
		Assert.IsNull(Zone);
		Assert.AreEqual("09:30:00", FormValueFormat.FormatTime(Time, Zone));
	}

	/// <summary>Reads XML date-times without a time zone as they are, and with one in the user's zone; writes them back in UTC
	/// with a Z only when the form gave a zone.</summary>
	[TestMethod]
	public void Test_03_DateTimes()
	{
		Assert.IsTrue(FormValueFormat.TryParseDateTime("2027-03-01T09:30:00", plusOne, out DateTime Value, out bool HasZone));
		Assert.AreEqual(new DateTime(2027, 3, 1, 9, 30, 0), Value);
		Assert.IsFalse(HasZone);
		Assert.AreEqual("2027-03-01T09:30:00", FormValueFormat.FormatDateTime(Value, HasZone, plusOne));

		Assert.IsTrue(FormValueFormat.TryParseDateTime("2027-03-01T08:30:00Z", plusOne, out Value, out HasZone));
		Assert.AreEqual(new DateTime(2027, 3, 1, 9, 30, 0), Value);
		Assert.IsTrue(HasZone);
		Assert.AreEqual("2027-03-01T08:30:00Z", FormValueFormat.FormatDateTime(Value, HasZone, plusOne));

		Assert.IsTrue(FormValueFormat.TryParseDateTime("2027-03-01T11:30:00+03:00", plusOne, out Value, out HasZone));
		Assert.AreEqual(new DateTime(2027, 3, 1, 9, 30, 0), Value);
		Assert.IsTrue(HasZone);

		Assert.IsTrue(FormValueFormat.TryParseDateTime("2027-03-01T09:30", plusOne, out Value, out _));
		Assert.AreEqual(new DateTime(2027, 3, 1, 9, 30, 0), Value);

		Assert.IsFalse(FormValueFormat.TryParseDateTime("2027-03-01", plusOne, out _, out _));
		Assert.IsFalse(FormValueFormat.TryParseDateTime("tomorrow", plusOne, out _, out _));
	}

	/// <summary>Reads durations with days, hours, minutes and whole seconds, folding days into hours.</summary>
	[TestMethod]
	public void Test_04_DurationsIn()
	{
		Assert.IsTrue(FormValueFormat.TryParseDuration("PT1H30M", out FormDuration Duration));
		Assert.AreEqual(new FormDuration(1, 30, 0), Duration);
		Assert.IsTrue(FormValueFormat.TryParseDuration("PT45S", out Duration));
		Assert.AreEqual(new FormDuration(0, 0, 45), Duration);
		Assert.IsTrue(FormValueFormat.TryParseDuration("P2DT3H", out Duration));
		Assert.AreEqual(new FormDuration(51, 0, 0), Duration);
		Assert.IsTrue(FormValueFormat.TryParseDuration("PT0S", out Duration));
		Assert.AreEqual(new FormDuration(0, 0, 0), Duration);
		Assert.IsTrue(FormValueFormat.TryParseDuration("PT90M", out Duration));
		Assert.AreEqual(new FormDuration(0, 90, 0), Duration);
	}

	/// <summary>Leaves durations it can't edit as hours, minutes and seconds to plain text.</summary>
	[TestMethod]
	public void Test_05_DurationsNotEditable()
	{
		Assert.IsFalse(FormValueFormat.TryParseDuration("P1Y", out _));
		Assert.IsFalse(FormValueFormat.TryParseDuration("P1M", out _));
		Assert.IsFalse(FormValueFormat.TryParseDuration("P1W", out _));
		Assert.IsFalse(FormValueFormat.TryParseDuration("-PT1H", out _));
		Assert.IsFalse(FormValueFormat.TryParseDuration("PT1.5S", out _));
		Assert.IsFalse(FormValueFormat.TryParseDuration("PT", out _));
		Assert.IsFalse(FormValueFormat.TryParseDuration("P", out _));
		Assert.IsFalse(FormValueFormat.TryParseDuration("1 hour", out _));

		Assert.IsTrue(FormValueFormat.IsDurationText("P1Y2M"));
		Assert.IsTrue(FormValueFormat.IsDurationText("-PT1.5S"));
		Assert.IsFalse(FormValueFormat.IsDurationText("P"));
		Assert.IsFalse(FormValueFormat.IsDurationText("Party"));
	}

	/// <summary>Writes durations as PT#H#M#S, leaving out zero parts, and zero as PT0S.</summary>
	[TestMethod]
	public void Test_06_DurationsOut()
	{
		Assert.AreEqual("PT1H30M", FormValueFormat.FormatDuration(new FormDuration(1, 30, 0)));
		Assert.AreEqual("PT45S", FormValueFormat.FormatDuration(new FormDuration(0, 0, 45)));
		Assert.AreEqual("PT2H5S", FormValueFormat.FormatDuration(new FormDuration(2, 0, 5)));
		Assert.AreEqual("PT1H2M3S", FormValueFormat.FormatDuration(new FormDuration(1, 2, 3)));
		Assert.AreEqual("PT0S", FormValueFormat.FormatDuration(new FormDuration(0, 0, 0)));
	}

	/// <summary>Reads colours as six or eight hexadecimal digits, with or without a #, and writes them in upper case.</summary>
	[TestMethod]
	public void Test_07_Colours()
	{
		Assert.IsTrue(FormColor.TryParse("ffb347", false, out FormColor Color));
		Assert.AreEqual(new FormColor(0xFF, 0xB3, 0x47, 0xFF), Color);
		Assert.AreEqual("FFB347", Color.ToHex(false));

		Assert.IsTrue(FormColor.TryParse("#FFB34780", true, out Color));
		Assert.AreEqual(new FormColor(0xFF, 0xB3, 0x47, 0x80), Color);
		Assert.AreEqual("FFB34780", Color.ToHex(true));

		Assert.IsFalse(FormColor.TryParse("FFB347", true, out _));
		Assert.IsFalse(FormColor.TryParse("FFB34780", false, out _));
		Assert.IsFalse(FormColor.TryParse("GGB347", false, out _));
		Assert.IsFalse(FormColor.TryParse(string.Empty, false, out _));
	}

	/// <summary>Counts two codes as the same colour whatever their case or #, so a colour picked again isn't a change.</summary>
	[TestMethod]
	public void Test_07a_SameColour()
	{
		Assert.IsTrue(FormColor.IsSame("ffb347", "FFB347", false));
		Assert.IsTrue(FormColor.IsSame("#ffb347", "FFB347", false));
		Assert.IsTrue(FormColor.IsSame("ffb34780", "FFB34780", true));
		Assert.IsFalse(FormColor.IsSame("ffb347", "FFB348", false));
		Assert.IsFalse(FormColor.IsSame("ffb34780", "FFB347FF", true));
		Assert.IsFalse(FormColor.IsSame(string.Empty, string.Empty, false));
		Assert.IsFalse(FormColor.IsSame(null, "FFB347", false));
	}

	/// <summary>Reads numbers as forms write them and writes them back with the invariant culture, whatever the app's
	/// culture.</summary>
	[TestMethod]
	public void Test_08_Numbers()
	{
		CultureInfo Before = CultureInfo.CurrentCulture;

		try
		{
			CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("sv-SE");

			Assert.IsTrue(FormValueFormat.TryParseNumber("-12.5", out decimal Value));
			Assert.AreEqual(-12.5m, Value);
			Assert.IsTrue(FormValueFormat.TryParseNumber("1E2", out Value));
			Assert.AreEqual(100m, Value);
			Assert.IsFalse(FormValueFormat.TryParseNumber("12,5", out _));

			Assert.AreEqual("12.5", FormValueFormat.FormatNumber(12.5m));
			Assert.AreEqual("-3", FormValueFormat.FormatNumber(-3m));
			Assert.AreEqual("12,5", FormValueFormat.DisplayNumber(12.5m, CultureInfo.GetCultureInfo("sv-SE")));
			Assert.AreEqual("12.5", FormValueFormat.DisplayNumber(12.5m, CultureInfo.GetCultureInfo("en-US")));
		}
		finally
		{
			CultureInfo.CurrentCulture = Before;
		}
	}
}
