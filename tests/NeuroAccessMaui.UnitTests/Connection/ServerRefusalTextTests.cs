using NeuroAccessMaui.Services.Xmpp;

namespace NeuroAccessMaui.UnitTests.Connection;

/// <summary>Checks how the app reads what the server says when it says no: pauses, blocks, a turned-off account, the end
/// of a pause in the server's own time format, and the network address.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ServerRefusalTextTests
{
	private const string xmppPause = "Too many failed login attempts in a row registered. Try again after 14:05:00. Remote Endpoint: 85.228.12.34:5222";
	private const string xmppBlock = "This endpoint (85.228.12.34:5222) has been blocked from the system.";

	private static readonly TimeSpan cet = TimeSpan.FromHours(1);

	/// <summary>Distinguishes temporary and permanent account refusals from unrelated errors.</summary>
	/// <param name="Text">The server's words, or null.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(xmppPause, ServerRefusalKind.Paused)]
	[DataRow(xmppBlock, ServerRefusalKind.Blocked)]
	[DataRow("Denna slutpunkt (85.228.12.34:443) har blockerats från systemet.", ServerRefusalKind.Blocked)]
	[DataRow("Este ponto de extremidade (85.228.12.34:443) foi bloqueado do sistema.", ServerRefusalKind.Blocked)]
	[DataRow("Este punto final (85.228.12.34:443) ha sido bloqueado del sistema.", ServerRefusalKind.Blocked)]
	[DataRow("Too many failed login attempts in a row registered. Try again after 14:05:00.", ServerRefusalKind.Paused)]
	[DataRow("För många misslyckade inloggningsförsök i rad registrerade. Försök igen efter 14:05:00.", ServerRefusalKind.Paused)]
	[DataRow("Muitas tentativas de login com falha foram registradas consecutivamente. Tente novamente após 14:05:00.", ServerRefusalKind.Paused)]
	[DataRow("Se han registrado demasiados intentos fallidos de inicio de sesión consecutivos. Inténtalo de nuevo después de 14:05:00.", ServerRefusalKind.Paused)]
	[DataRow("Not authorized.", ServerRefusalKind.None)]
	[DataRow("", ServerRefusalKind.None)]
	[DataRow(null, ServerRefusalKind.None)]
	public void Test_01_KindOf(string? Text, ServerRefusalKind Expected)
	{
		Assert.AreEqual(Expected, ServerRefusalText.KindOf(Text));
	}

	/// <summary>Reads a turned-off account, on a sign-in and on a request of a session that stays open.</summary>
	[TestMethod]
	public void Test_04_KindOf_AccountDisabled_TurnedOff()
	{
		Assert.AreEqual(ServerRefusalKind.TurnedOff, ServerRefusalText.KindOf("Account disabled."));
		Assert.AreEqual(ServerRefusalKind.TurnedOff, ServerRefusalText.KindOf("Account has been disabled."));
		Assert.IsTrue(ServerRefusalText.IsAccountDisabled("Account has been disabled."));
		Assert.IsFalse(ServerRefusalText.IsAccountDisabled("Not authorized."));
		Assert.IsFalse(ServerRefusalText.IsAccountDisabled(null));
	}

	/// <summary>Finds the network address after "Remote Endpoint:" and in a block's brackets, without the port.</summary>
	[TestMethod]
	public void Test_06_NetworkAddressOf_WithoutPort()
	{
		Assert.AreEqual("85.228.12.34", ServerRefusalText.NetworkAddressOf(xmppPause));
		Assert.AreEqual("85.228.12.34", ServerRefusalText.NetworkAddressOf(xmppBlock));
		Assert.AreEqual("85.228.12.34", ServerRefusalText.NetworkAddressOf("Denna slutpunkt (85.228.12.34) har blockerats från systemet."));
		Assert.AreEqual("2001:db8::1", ServerRefusalText.NetworkAddressOf("This endpoint ([2001:db8::1]:5222) has been blocked from the system."));
		Assert.AreEqual("85.228.12.34", ServerRefusalText.NetworkAddressOf("This endpoint ([::ffff:85.228.12.34]:5222) has been blocked from the system."));
		Assert.IsNull(ServerRefusalText.NetworkAddressOf("Account disabled."));
	}

	/// <summary>Reads a 24-hour time today, and turns it into UTC with the server's time zone.</summary>
	[TestMethod]
	public void Test_07_ReadPauseEnd_TwentyFourHourToday_Utc()
	{
		ServerRefusalText.ReadPauseEnd(xmppPause, cet, Utc(1, 12, 0), Day(1), out DateTime? EndUtc, out DateTime EndDate);

		Assert.AreEqual(Utc(1, 13, 5), EndUtc);
		Assert.AreEqual(Day(1), EndDate);
	}

	/// <summary>Reads a time with one hour digit, a time with AM or PM, also written as "p. m.", and a time with dots.</summary>
	[TestMethod]
	public void Test_08_ReadPauseEnd_OtherTimeFormats()
	{
		ServerRefusalText.ReadPauseEnd("Try again after 9:05:00.", cet, Utc(1, 7, 0), Day(1), out DateTime? Short, out _);
		ServerRefusalText.ReadPauseEnd("Try again after 2:05:00 PM.", cet, Utc(1, 12, 0), Day(1), out DateTime? Afternoon, out _);
		ServerRefusalText.ReadPauseEnd("Try again after 12:30:00 AM tomorrow.", cet, Utc(1, 12, 0), Day(1), out DateTime? Midnight, out _);
		ServerRefusalText.ReadPauseEnd("Try again after 14.05.00.", cet, Utc(1, 12, 0), Day(1), out DateTime? Dots, out _);
		ServerRefusalText.ReadPauseEnd("Inténtalo de nuevo después de 2:05:00 p. m.", cet, Utc(1, 12, 0), Day(1), out DateTime? Spanish, out _);

		Assert.AreEqual(Utc(1, 8, 5), Short);
		Assert.AreEqual(Utc(1, 13, 5), Afternoon);
		Assert.AreEqual(Utc(1, 23, 30), Midnight);
		Assert.AreEqual(Utc(1, 13, 5), Dots);
		Assert.AreEqual(Utc(1, 13, 5), Spanish);
	}

	/// <summary>Reads "tomorrow" in each language the server uses.</summary>
	[TestMethod]
	public void Test_09_ReadPauseEnd_TomorrowInEachLanguage()
	{
		string[] Texts =
		[
			"Too many failed login attempts in a row registered. Try again after 09:30:00 tomorrow. Remote Endpoint: 85.228.12.34:5222",
			"För många misslyckade inloggningsförsök i rad registrerade. Försök igen efter 09:30:00 i morgon.",
			"Se han registrado demasiados intentos fallidos de inicio de sesión consecutivos. Inténtalo de nuevo después de 09:30:00 mañana.",
			"Muitas tentativas de login com falha foram registradas consecutivamente. Tente novamente após 09:30:00 amanhã."
		];

		foreach (string Text in Texts)
		{
			ServerRefusalText.ReadPauseEnd(Text, cet, Utc(1, 20, 0), Day(1), out DateTime? EndUtc, out DateTime EndDate);

			Assert.AreEqual(Day(2), EndDate, Text);
			Assert.AreEqual(Utc(2, 8, 30), EndUtc, Text);
		}
	}

	/// <summary>Reads a later date in the common short formats, and picks the order of day and month that falls within the
	/// days a pause can last.</summary>
	[TestMethod]
	public void Test_10_ReadPauseEnd_DateFormats()
	{
		string[] Texts =
		[
			"Try again after 14:05:00, 2026-12-03.",
			"Try again after 2:05:00 PM, 12/3/2026.",
			"Try again after 14:05:00, 03/12/2026.",
			"Try again after 14:05:00, 3.12.2026.",
			"Try again after 14:05:00, 03.12.26."
		];

		foreach (string Text in Texts)
		{
			ServerRefusalText.ReadPauseEnd(Text, cet, Utc(1, 12, 0), Day(1), out DateTime? EndUtc, out DateTime EndDate);

			Assert.AreEqual(Day(3), EndDate, Text);
			Assert.AreEqual(Utc(3, 13, 5), EndUtc, Text);
		}
	}

	/// <summary>Takes the server's today from its time zone, not from the phone's.</summary>
	[TestMethod]
	public void Test_11_ReadPauseEnd_ServerTodayFromOffset()
	{
		TimeSpan Plus2 = TimeSpan.FromHours(2);

		ServerRefusalText.ReadPauseEnd("Try again after 01:45:00.", Plus2, Utc(1, 23, 30), Day(1), out DateTime? EndUtc, out DateTime EndDate);

		Assert.AreEqual(Day(2), EndDate);
		Assert.AreEqual(Utc(1, 23, 45), EndUtc);
	}

	/// <summary>Without the server's time zone, gives only the day: today, tomorrow or the date.</summary>
	[TestMethod]
	public void Test_12_ReadPauseEnd_NoOffset_DayOnly()
	{
		ServerRefusalText.ReadPauseEnd(xmppPause, null, Utc(1, 12, 0), Day(1), out DateTime? Today, out DateTime TodayDate);
		ServerRefusalText.ReadPauseEnd("Try again after 09:30:00 tomorrow.", null, Utc(1, 12, 0), Day(1), out DateTime? Tomorrow, out DateTime TomorrowDate);
		ServerRefusalText.ReadPauseEnd("Try again after 14:05:00, 2026-12-03.", null, Utc(1, 12, 0), Day(1), out DateTime? Later, out DateTime LaterDate);

		Assert.IsNull(Today);
		Assert.IsNull(Tomorrow);
		Assert.IsNull(Later);
		Assert.AreEqual(Day(1), TodayDate);
		Assert.AreEqual(Day(2), TomorrowDate);
		Assert.AreEqual(Day(3), LaterDate);
	}

	/// <summary>Falls back to today, without a time, when the words hold no time it can read; the address after "Remote
	/// Endpoint:" is never read as a date.</summary>
	[TestMethod]
	public void Test_13_ReadPauseEnd_Unreadable_Today()
	{
		ServerRefusalText.ReadPauseEnd("Try again later. Remote Endpoint: 1.2.3.4:5222", cet, Utc(1, 12, 0), Day(1), out DateTime? EndUtc, out DateTime EndDate);
		ServerRefusalText.ReadPauseEnd("Temporary failure.", cet, Utc(1, 12, 0), Day(1), out DateTime? NoMarker, out DateTime NoMarkerDate);

		Assert.IsNull(EndUtc);
		Assert.AreEqual(Day(1), EndDate);
		Assert.IsNull(NoMarker);
		Assert.AreEqual(Day(1), NoMarkerDate);
	}

	/// <summary>Reads the server's time zone as it tells it in its time.</summary>
	[TestMethod]
	public void Test_14_TryParseOffset()
	{
		Assert.IsTrue(ServerRefusalText.TryParseOffset("+01:00", out TimeSpan Plus1));
		Assert.IsTrue(ServerRefusalText.TryParseOffset("-05:30", out TimeSpan Minus530));
		Assert.IsTrue(ServerRefusalText.TryParseOffset("Z", out TimeSpan Zero));
		Assert.IsFalse(ServerRefusalText.TryParseOffset("CET", out _));
		Assert.IsFalse(ServerRefusalText.TryParseOffset(null, out _));

		Assert.AreEqual(TimeSpan.FromHours(1), Plus1);
		Assert.AreEqual(-new TimeSpan(5, 30, 0), Minus530);
		Assert.AreEqual(TimeSpan.Zero, Zero);
	}

	/// <summary>Keeps the server's words on one line, with the address, and the end of a pause.</summary>
	[TestMethod]
	public void Test_15_Interpret_KeepsWordsAddressAndEnd()
	{
		ServerRefusal Pause = ServerRefusalText.Interpret(ServerRefusalKind.Paused, xmppPause + "\r\n", "example.org", "elin", cet,
			Utc(1, 12, 0), Day(1));
		ServerRefusal Block = ServerRefusalText.Interpret(ServerRefusalKind.Blocked, xmppBlock, "example.org", "elin", cet,
			Utc(1, 12, 0), Day(1));

		Assert.AreEqual(xmppPause, Pause.ServerText);
		Assert.AreEqual("85.228.12.34", Pause.NetworkAddress);
		Assert.AreEqual(Utc(1, 13, 5), Pause.PauseEndUtc);
		Assert.AreEqual(Utc(1, 12, 0), Pause.FirstSeenUtc);
		Assert.AreEqual(Utc(1, 12, 0), Pause.LastAttemptUtc);
		Assert.IsNull(Block.PauseEndUtc);
		Assert.IsNull(Block.PauseEndDate);
		Assert.AreEqual("85.228.12.34", Block.NetworkAddress);
	}

	/// <summary>Missing ID details and rejected values require different actions.</summary>
	[TestMethod]
	public void Test_16_MissingIdProperty_OnlyReturnsTheRequestedDetail()
	{
		const string Text = "Legal identity does not have required property PHONE defined.";
		Assert.AreEqual("PHONE", ServerRefusalText.MissingIdProperty(Text));
		Assert.IsNull(ServerRefusalText.InvalidContractParameter(Text));
		Assert.IsNull(ServerRefusalText.MissingIdProperty("Legal identity does not have required property  defined."));
		Assert.IsNull(ServerRefusalText.MissingIdProperty("Legal identity does not have required property defined."));
		Assert.IsNull(ServerRefusalText.MissingIdProperty(Text + " Internal details."));
	}

	/// <summary>Reads only the field name from a refusal, including for calculated fields.</summary>
	[TestMethod]
	public void Test_17_InvalidContractParameter_ExcludesTheValueAndDiagnostics()
	{
		const string Text = "Contract parameter TotalCost contains invalid value: Calculation failed.";
		Assert.AreEqual("TotalCost", ServerRefusalText.InvalidContractParameter(Text));
		Assert.AreEqual("Unit price", ServerRefusalText.InvalidContractParameter("Contract parameter Unit price contains invalid value: 42"));
		Assert.IsNull(ServerRefusalText.MissingIdProperty(Text));
		Assert.IsNull(ServerRefusalText.InvalidContractParameter("Contract parameter  contains invalid value"));
		Assert.IsNull(ServerRefusalText.InvalidContractParameter("Contract parameter unknown"));
		Assert.IsNull(ServerRefusalText.InvalidContractParameter("Network error"));
	}

	private static DateTime Utc(int DayOfMonth, int Hour, int Minute)
	{
		return new DateTime(2026, 12, DayOfMonth, Hour, Minute, 0, DateTimeKind.Utc);
	}

	private static DateTime Day(int DayOfMonth)
	{
		return new DateTime(2026, 12, DayOfMonth);
	}
}
