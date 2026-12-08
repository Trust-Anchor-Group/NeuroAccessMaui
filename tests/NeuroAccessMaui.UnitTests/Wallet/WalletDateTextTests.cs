using System.Globalization;
using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UnitTests.Wallet;

/// <summary>Checks how the wallet writes the times of payments.</summary>
[TestClass, TestCategory("Unit")]
public sealed class WalletDateTextTests
{
	private const string today = "Today";
	private const string yesterday = "Yesterday";

	/// <summary>A Thursday afternoon.</summary>
	private static readonly DateTime now = new(2026, 11, 19, 14, 30, 0);

	/// <summary>Writes the time of day for today, and the word for yesterday.</summary>
	[TestMethod]
	public void Test_01_Short_TodayAndYesterday()
	{
		CultureInfo Culture = CultureInfo.InvariantCulture;

		Assert.AreEqual("12:04", WalletDateText.Short(new DateTime(2026, 11, 19, 12, 4, 0), now, Culture, yesterday));
		Assert.AreEqual(yesterday, WalletDateText.Short(new DateTime(2026, 11, 18, 21, 40, 0), now, Culture, yesterday));
	}

	/// <summary>Writes the weekday for the last week, and the date for anything older.</summary>
	[TestMethod]
	public void Test_02_Short_WeekdayThenDate()
	{
		CultureInfo Culture = CultureInfo.InvariantCulture;

		Assert.AreEqual("Mon", WalletDateText.Short(new DateTime(2026, 11, 16, 9, 0, 0), now, Culture, yesterday));
		Assert.AreEqual("Fri", WalletDateText.Short(new DateTime(2026, 11, 13, 9, 0, 0), now, Culture, yesterday));
		Assert.AreEqual("Thu Nov 12", WalletDateText.Short(new DateTime(2026, 11, 12, 9, 0, 0), now, Culture, yesterday));
	}

	/// <summary>Writes the year only for dates in another year.</summary>
	[TestMethod]
	public void Test_03_Date_OtherYear()
	{
		CultureInfo Culture = CultureInfo.InvariantCulture;

		Assert.AreEqual("Fri Nov 20", WalletDateText.Date(new DateTime(2026, 11, 20), now, Culture));
		Assert.AreEqual("12/31/2025", WalletDateText.Date(new DateTime(2025, 12, 31), now, Culture));
	}

	/// <summary>Writes the day and the time of day for a payment's own page.</summary>
	[TestMethod]
	public void Test_04_WithTime()
	{
		CultureInfo Culture = CultureInfo.InvariantCulture;

		Assert.AreEqual("Today, 12:04", WalletDateText.WithTime(new DateTime(2026, 11, 19, 12, 4, 0), now, Culture, today, yesterday));
		Assert.AreEqual("Yesterday, 21:40", WalletDateText.WithTime(new DateTime(2026, 11, 18, 21, 40, 0), now, Culture, today, yesterday));
		Assert.AreEqual("Mon Nov 16, 12:04", WalletDateText.WithTime(new DateTime(2026, 11, 16, 12, 4, 0), now, Culture, today, yesterday));
	}

	/// <summary>Turns server times in UTC into local time, and leaves other times as they are.</summary>
	[TestMethod]
	public void Test_05_ToLocal()
	{
		DateTime Utc = new(2026, 11, 19, 11, 4, 0, DateTimeKind.Utc);
		DateTime Unspecified = new(2026, 11, 19, 11, 4, 0, DateTimeKind.Unspecified);

		Assert.AreEqual(Utc.ToLocalTime(), WalletDateText.ToLocal(Utc));
		Assert.AreEqual(Unspecified, WalletDateText.ToLocal(Unspecified));
	}

	/// <summary>Writes when the balance was checked: the time of day for today, and the date and the time otherwise.</summary>
	[TestMethod]
	public void Test_06_Checked()
	{
		CultureInfo Culture = CultureInfo.InvariantCulture;

		Assert.AreEqual("12:04", WalletDateText.Checked(new DateTime(2026, 11, 19, 12, 4, 0), now, Culture));
		Assert.AreEqual("Wed Nov 18, 21:40", WalletDateText.Checked(new DateTime(2026, 11, 18, 21, 40, 0), now, Culture));
		Assert.AreEqual("12/31/2025, 08:15", WalletDateText.Checked(new DateTime(2025, 12, 31, 8, 15, 0), now, Culture));
	}
}
