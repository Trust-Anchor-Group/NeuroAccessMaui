using NeuroAccessMaui.Services.Xmpp;

namespace NeuroAccessMaui.UnitTests.Connection;

/// <summary>Checks when the app tries again after the server said no, the wait before the user may check again, how the end
/// of a pause is said in the phone's time zone, and how a refusal is kept across restarts.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ServerRefusalTests
{
	/// <summary>Tries again just after a pause ends, when that comes before the next ten-minute attempt.</summary>
	[TestMethod]
	public void Test_01_Paused_TriesJustAfterTheEnd()
	{
		ServerRefusal Refusal = Make(ServerRefusalKind.Paused, LastAttempt: Utc(1, 12, 0), PauseEnd: Utc(1, 12, 5));

		Assert.AreEqual(Utc(1, 12, 5).AddSeconds(30), Refusal.NextAttemptUtc);
		Assert.IsFalse(Refusal.IsAttemptDue(Utc(1, 12, 5), false));
		Assert.IsTrue(Refusal.IsAttemptDue(Utc(1, 12, 5).AddSeconds(30), false));
	}

	/// <summary>Tries again every ten minutes during a long pause, and when the end isn't known.</summary>
	[TestMethod]
	public void Test_02_Paused_TriesEveryTenMinutes()
	{
		ServerRefusal Long = Make(ServerRefusalKind.Paused, LastAttempt: Utc(1, 12, 0), PauseEnd: Utc(1, 15, 0));
		ServerRefusal Unknown = Make(ServerRefusalKind.Paused, LastAttempt: Utc(1, 12, 0));

		Assert.AreEqual(Utc(1, 12, 10), Long.NextAttemptUtc);
		Assert.AreEqual(Utc(1, 12, 10), Unknown.NextAttemptUtc);
		Assert.IsFalse(Unknown.IsAttemptDue(Utc(1, 12, 9), false));
		Assert.IsTrue(Unknown.IsAttemptDue(Utc(1, 12, 10), false));
	}

	/// <summary>Tries again every thirty minutes while the network is blocked.</summary>
	[TestMethod]
	public void Test_03_Blocked_TriesEveryThirtyMinutes()
	{
		ServerRefusal Refusal = Make(ServerRefusalKind.Blocked, LastAttempt: Utc(1, 12, 0));

		Assert.AreEqual(Utc(1, 12, 30), Refusal.NextAttemptUtc);
		Assert.IsFalse(Refusal.IsAttemptDue(Utc(1, 12, 29), false));
		Assert.IsTrue(Refusal.IsAttemptDue(Utc(1, 12, 30), false));
	}

	/// <summary>Tries again at once on a new network during a pause or a block, whose attempts don't count.</summary>
	[TestMethod]
	public void Test_04_NetworkChange_TriesAtOnce()
	{
		Assert.IsTrue(Make(ServerRefusalKind.Paused, LastAttempt: Utc(1, 12, 0)).IsAttemptDue(Utc(1, 12, 1), true));
		Assert.IsTrue(Make(ServerRefusalKind.Blocked, LastAttempt: Utc(1, 12, 0)).IsAttemptDue(Utc(1, 12, 1), true));
	}

	/// <summary>Never tries again by itself after the server refused the account, since each attempt counts.</summary>
	[TestMethod]
	public void Test_05_AccountRefusals_NeverRetryByThemselves()
	{
		foreach (ServerRefusalKind Kind in new[] { ServerRefusalKind.TurnedOff, ServerRefusalKind.LostAccess })
		{
			ServerRefusal Refusal = Make(Kind, LastAttempt: Utc(1, 12, 0));

			Assert.IsFalse(Refusal.RetriesAutomatically, Kind.ToString());
			Assert.IsNull(Refusal.NextAttemptUtc, Kind.ToString());
			Assert.IsFalse(Refusal.IsAttemptDue(Utc(2, 12, 0), true), Kind.ToString());
		}
	}

	/// <summary>Lets the user check again once fifteen minutes have passed since the last attempt, after the server refused
	/// the account; the same holds when the app starts.</summary>
	[TestMethod]
	public void Test_06_CheckAgain_OnceEveryFifteenMinutes()
	{
		foreach (ServerRefusalKind Kind in new[] { ServerRefusalKind.TurnedOff, ServerRefusalKind.LostAccess })
		{
			ServerRefusal Refusal = Make(Kind, LastAttempt: Utc(1, 12, 0));

			Assert.AreEqual(Utc(1, 12, 15), Refusal.CheckAgainAtUtc, Kind.ToString());
			Assert.IsFalse(Refusal.CanCheckAgain(Utc(1, 12, 14)), Kind.ToString());
			Assert.IsTrue(Refusal.CanCheckAgain(Utc(1, 12, 15)), Kind.ToString());
		}
	}

	/// <summary>Doesn't wait forever when the phone's clock was turned back past the last attempt.</summary>
	[TestMethod]
	public void Test_07_CheckAgain_ClockTurnedBack()
	{
		ServerRefusal Refusal = Make(ServerRefusalKind.TurnedOff, LastAttempt: Utc(5, 12, 0));

		Assert.IsTrue(Refusal.CanCheckAgain(Utc(1, 12, 0)));
	}

	/// <summary>Lets the user try at once during a pause or a block, whose attempts don't count.</summary>
	[TestMethod]
	public void Test_08_CheckAgain_NetworkRefusals_AtOnce()
	{
		Assert.IsTrue(Make(ServerRefusalKind.Paused, LastAttempt: Utc(1, 12, 0)).CanCheckAgain(Utc(1, 12, 0)));
		Assert.IsTrue(Make(ServerRefusalKind.Blocked, LastAttempt: Utc(1, 12, 0)).CanCheckAgain(Utc(1, 12, 0)));
	}

	/// <summary>Says the end of a pause today in the phone's time, rounded up to the minute.</summary>
	[TestMethod]
	public void Test_09_DescribePauseEnd_TodayAt_RoundedUp()
	{
		ServerRefusal Refusal = Make(ServerRefusalKind.Paused, LastAttempt: Utc(1, 12, 0), PauseEnd: Utc(1, 13, 4).AddSeconds(30));

		(ServerPauseWhen When, DateTime LocalEnd) = Refusal.DescribePauseEnd(Zone(2), Utc(1, 12, 0));

		Assert.AreEqual(ServerPauseWhen.TodayAt, When);
		Assert.AreEqual(new DateTime(2026, 12, 1, 15, 5, 0), LocalEnd);
	}

	/// <summary>Says tomorrow, or the date, by the phone's own calendar.</summary>
	[TestMethod]
	public void Test_10_DescribePauseEnd_TomorrowAndDate_InPhoneZone()
	{
		ServerRefusal Tomorrow = Make(ServerRefusalKind.Paused, LastAttempt: Utc(1, 12, 0), PauseEnd: Utc(1, 22, 0));
		ServerRefusal Later = Make(ServerRefusalKind.Paused, LastAttempt: Utc(1, 12, 0), PauseEnd: Utc(3, 8, 30));

		(ServerPauseWhen TomorrowWhen, DateTime TomorrowEnd) = Tomorrow.DescribePauseEnd(Zone(5), Utc(1, 12, 0));
		(ServerPauseWhen LaterWhen, DateTime LaterEnd) = Later.DescribePauseEnd(Zone(0), Utc(1, 12, 0));

		Assert.AreEqual(ServerPauseWhen.TomorrowAt, TomorrowWhen);
		Assert.AreEqual(new DateTime(2026, 12, 2, 3, 0, 0), TomorrowEnd);
		Assert.AreEqual(ServerPauseWhen.DateAt, LaterWhen);
		Assert.AreEqual(new DateTime(2026, 12, 3, 8, 30, 0), LaterEnd);
	}

	/// <summary>Without the time, says "later today", "tomorrow" or the date.</summary>
	[TestMethod]
	public void Test_11_DescribePauseEnd_DayOnly()
	{
		ServerRefusal Today = Make(ServerRefusalKind.Paused, LastAttempt: Utc(1, 12, 0), PauseDate: new DateTime(2026, 12, 1));
		ServerRefusal Tomorrow = Make(ServerRefusalKind.Paused, LastAttempt: Utc(1, 12, 0), PauseDate: new DateTime(2026, 12, 2));
		ServerRefusal Later = Make(ServerRefusalKind.Paused, LastAttempt: Utc(1, 12, 0), PauseDate: new DateTime(2026, 12, 3));
		ServerRefusal Unknown = Make(ServerRefusalKind.Paused, LastAttempt: Utc(1, 12, 0));

		Assert.AreEqual(ServerPauseWhen.LaterToday, Today.DescribePauseEnd(Zone(0), Utc(1, 12, 0)).When);
		Assert.AreEqual(ServerPauseWhen.Tomorrow, Tomorrow.DescribePauseEnd(Zone(0), Utc(1, 12, 0)).When);
		Assert.AreEqual(ServerPauseWhen.Date, Later.DescribePauseEnd(Zone(0), Utc(1, 12, 0)).When);
		Assert.AreEqual(new DateTime(2026, 12, 3), Later.DescribePauseEnd(Zone(0), Utc(1, 12, 0)).LocalEnd);
		Assert.AreEqual(ServerPauseWhen.LaterToday, Unknown.DescribePauseEnd(Zone(0), Utc(1, 12, 0)).When);
	}

	/// <summary>Converts the server's own time to the phone's through UTC, end to end: a server on +01:00 says 14:05, and a
	/// phone on +03:00 shows 16:05.</summary>
	[TestMethod]
	public void Test_12_ServerTimeToPhoneTime()
	{
		ServerRefusal Refusal = ServerRefusalText.Interpret(ServerRefusalKind.Paused,
			"Too many failed login attempts in a row registered. Try again after 14:05:00. Remote Endpoint: 85.228.12.34:5222",
			"example.org", "elin", TimeSpan.FromHours(1), Utc(1, 12, 0), new DateTime(2026, 12, 1));

		(ServerPauseWhen When, DateTime LocalEnd) = Refusal.DescribePauseEnd(Zone(3), Utc(1, 12, 0));

		Assert.AreEqual(ServerPauseWhen.TodayAt, When);
		Assert.AreEqual(new DateTime(2026, 12, 1, 16, 5, 0), LocalEnd);
	}

	/// <summary>Keeps a refusal across restarts, with every value.</summary>
	[TestMethod]
	public void Test_13_Storage_RoundTrip()
	{
		ServerRefusal Refusal = new(ServerRefusalKind.Paused, "example.org", "elin",
			"Try again after 14:05:00. Remote Endpoint: 85.228.12.34:5222", "85.228.12.34",
			Utc(1, 11, 41), Utc(1, 12, 0), Utc(1, 13, 5), new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));

		ServerRefusal? Read = ServerRefusal.FromStorage(Refusal.ToStorage());

		Assert.IsNotNull(Read);
		Assert.AreEqual(Refusal, Read);
	}

	/// <summary>Reads nothing from empty or broken text.</summary>
	[TestMethod]
	public void Test_14_FromStorage_Broken_Null()
	{
		Assert.IsNull(ServerRefusal.FromStorage(null));
		Assert.IsNull(ServerRefusal.FromStorage(string.Empty));
		Assert.IsNull(ServerRefusal.FromStorage("Kind=Paused\n"));
		Assert.IsNull(ServerRefusal.FromStorage("Kind=Nonsense\nFirstSeenUtc=2026-12-01T12:00:00.0000000Z\nLastAttemptUtc=2026-12-01T12:00:00.0000000Z\n"));
	}

	/// <summary>Knows the provider and account it is about, ignoring case.</summary>
	[TestMethod]
	public void Test_15_IsFor_IgnoresCase()
	{
		ServerRefusal Refusal = Make(ServerRefusalKind.TurnedOff, LastAttempt: Utc(1, 12, 0));

		Assert.IsTrue(Refusal.IsFor("Example.org", "Elin"));
		Assert.IsFalse(Refusal.IsFor("other.org", "elin"));
		Assert.IsFalse(Refusal.IsFor("example.org", null));
	}

	private static ServerRefusal Make(ServerRefusalKind Kind, DateTime LastAttempt, DateTime? PauseEnd = null, DateTime? PauseDate = null)
	{
		return new ServerRefusal(Kind, "example.org", "elin", "words", null, LastAttempt, LastAttempt, PauseEnd, PauseDate);
	}

	private static DateTime Utc(int DayOfMonth, int Hour, int Minute)
	{
		return new DateTime(2026, 12, DayOfMonth, Hour, Minute, 0, DateTimeKind.Utc);
	}

	private static TimeZoneInfo Zone(int Hours)
	{
		return TimeZoneInfo.CreateCustomTimeZone("Test" + Hours, TimeSpan.FromHours(Hours), "Test", "Test");
	}
}
