using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using NeuroAccessMaui.Services.Authentication.Policy;

namespace NeuroAccessMaui.UnitTests.Authentication;

/// <summary>Checks that the PIN lock rules count and lock exactly as Waher's LoginAuditor, and that the clock cannot shorten a lock.</summary>
[TestClass, TestCategory("Unit")]
public sealed class PinLockoutRulesTests
{
	private static readonly (int Attempts, TimeSpan Period)[] steps =
	[
		(5, TimeSpan.FromHours(1)),
		(2, TimeSpan.FromHours(24)),
		(2, TimeSpan.FromHours(7 * 24))
	];

	private static readonly DateTime start = new(2026, 11, 18, 8, 0, 0, DateTimeKind.Utc);

	/// <summary>Locks at the 5th wrong PIN until an hour after the 1st.</summary>
	[TestMethod]
	public void Test_01_FifthWrongPin_LocksUntilAnHourAfterTheFirst()
	{
		PinLockoutRules Rules = new(steps);
		PinLockoutState State = Rules.CreateState();

		for (int i = 0; i < 4; i++)
		{
			Rules.RecordFailure(State, start.AddMinutes(i));
			Assert.AreEqual(PinLockoutStatus.NotLocked, Rules.GetStatus(State, start.AddMinutes(i)));
		}

		Rules.RecordFailure(State, start.AddMinutes(4));
		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), Rules.GetStatus(State, start.AddMinutes(4)));
		Assert.AreEqual(PinLockoutStatus.NotLocked, Rules.GetStatus(State, start.AddHours(1)));
	}

	/// <summary>Locks at the 10th until a day after the 1st, at the 15th until an hour after the 11th, and for good at the 20th.</summary>
	[TestMethod]
	public void Test_02_LaterLevels_TenFifteenTwenty()
	{
		PinLockoutRules Rules = new(steps);
		PinLockoutState State = Rules.CreateState();
		DateTime Eleventh = start.AddHours(25);

		RecordAt(Rules, State, 1, 9, Number => start.AddMinutes(Number <= 5 ? Number - 1 : 60 + Number));
		Rules.RecordFailure(State, start.AddMinutes(71));
		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(24)), Rules.GetStatus(State, start.AddMinutes(71)));

		Rules.RecordFailure(State, Eleventh);
		Assert.AreEqual(PinLockoutStatus.NotLocked, Rules.GetStatus(State, Eleventh), "The 11th starts the counts again after the day's lock.");
		RecordAt(Rules, State, 12, 14, Number => Eleventh.AddMinutes(Number - 11));
		Rules.RecordFailure(State, Eleventh.AddMinutes(4));
		Assert.AreEqual(PinLockoutStatus.Until(Eleventh.AddHours(1)), Rules.GetStatus(State, Eleventh.AddMinutes(4)));

		RecordAt(Rules, State, 16, 19, Number => Eleventh.AddHours(2).AddMinutes(Number));
		Assert.IsFalse(Rules.GetStatus(State, Eleventh.AddHours(3)).IsLocked);
		Rules.RecordFailure(State, Eleventh.AddHours(3));
		Assert.AreEqual(PinLockoutStatus.Forever, Rules.GetStatus(State, Eleventh.AddHours(3)));
		Assert.AreEqual(PinLockoutStatus.Forever, Rules.GetStatus(State, Eleventh.AddYears(5)));
		Assert.AreEqual(20, State.Failures);
	}

	/// <summary>Matches a copy of LoginAuditor's algorithm after every wrong PIN, for wrong PINs at several spacings.</summary>
	[TestMethod]
	public void Test_03_MatchesLoginAuditor_AtEverySpacing()
	{
		TimeSpan[] Spacings =
		[
			TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(7), TimeSpan.FromMinutes(20), TimeSpan.FromHours(3), TimeSpan.FromHours(30)
		];

		foreach (TimeSpan Spacing in Spacings)
		{
			PinLockoutRules Rules = new(steps);
			PinLockoutState State = Rules.CreateState();
			int[] ReferenceLevels = new int[steps.Length];
			DateTime[] ReferenceStarts = new DateTime[steps.Length];

			for (int Number = 1; Number <= 20; Number++)
			{
				DateTime Time = start + Spacing * (Number - 1);

				Rules.RecordFailure(State, Time);
				ReferenceFailure(ReferenceLevels, ReferenceStarts, Time);

				foreach (TimeSpan Later in new[] { TimeSpan.Zero, TimeSpan.FromMinutes(59), TimeSpan.FromHours(23) })
				{
					DateTime? Expected = ReferenceEarliestLogin(ReferenceLevels, ReferenceStarts, Time + Later);
					Assert.AreEqual(ToStatus(Expected), Rules.GetStatus(State, Time + Later), $"Spacing {Spacing}, wrong PIN {Number}, {Later} later.");
				}
			}
		}
	}

	/// <summary>Counts the tries left before the first lock, and when that lock ends.</summary>
	[TestMethod]
	public void Test_04_Describe_BeforeTheFirstLock()
	{
		PinLockoutRules Rules = new(steps);
		PinLockoutState State = Rules.CreateState();

		Rules.RecordFailure(State, start);
		Assert.AreEqual(new PinAttemptOutlook(false, 4, start.AddHours(1)), Rules.Describe(State, start));

		RecordAt(Rules, State, 2, 4, Number => start.AddMinutes(Number));
		Assert.AreEqual(new PinAttemptOutlook(false, 1, start.AddHours(1)), Rules.Describe(State, start.AddMinutes(4)));
	}

	/// <summary>Says the app is locked, and until when, while it is.</summary>
	[TestMethod]
	public void Test_05_Describe_WhileLocked()
	{
		PinLockoutRules Rules = new(steps);
		PinLockoutState State = Rules.CreateState();

		RecordAt(Rules, State, 1, 5, Number => start.AddMinutes(Number));
		Assert.AreEqual(new PinAttemptOutlook(true, 0, start.AddMinutes(1).AddHours(1)), Rules.Describe(State, start.AddMinutes(10)));
	}

	/// <summary>Counts more tries when the hour has passed, since the 5th wrong PIN then no longer locks the app.</summary>
	[TestMethod]
	public void Test_06_Describe_AfterTheHourHasPassed()
	{
		PinLockoutRules Rules = new(steps);
		PinLockoutState State = Rules.CreateState();

		RecordAt(Rules, State, 1, 4, Number => start.AddMinutes(Number));

		// The 5th now does not lock, the 6th starts a new hour, and the 10th locks until a day after the 1st.
		Assert.AreEqual(new PinAttemptOutlook(false, 6, start.AddMinutes(1).AddHours(24)), Rules.Describe(State, start.AddHours(2)));
	}

	/// <summary>Warns that the app locks for good when the next lock is the last one.</summary>
	[TestMethod]
	public void Test_07_Describe_LastLockIsForGood()
	{
		PinLockoutRules Rules = new(steps);
		PinLockoutState State = Rules.CreateState();

		RecordAt(Rules, State, 1, 18, Number => start.AddDays(Number * 2));
		Assert.AreEqual(new PinAttemptOutlook(false, 2, null), Rules.Describe(State, start.AddDays(40)));
	}

	/// <summary>Setting the clock back during a lock makes it last longer, never shorter.</summary>
	[TestMethod]
	public void Test_08_ClockSetBack_DuringLock_StillLocked()
	{
		PinLockoutRules Rules = new(steps);
		PinLockoutState State = Rules.CreateState();

		RecordAt(Rules, State, 1, 5, Number => start.AddMinutes(Number));
		DateTime End = start.AddMinutes(1).AddHours(1);

		Assert.AreEqual(PinLockoutStatus.Until(End), Rules.GetStatus(State, start.AddDays(-1)));
		Assert.AreEqual(PinLockoutStatus.Until(End), Rules.GetStatus(State, End.AddSeconds(-1)));
		Assert.AreEqual(PinLockoutStatus.NotLocked, Rules.GetStatus(State, End));
	}

	/// <summary>Wrong PINs entered with the clock set back are recorded at the latest time seen, so their lock is not shortened.</summary>
	[TestMethod]
	public void Test_09_ClockSetBack_BeforeWrongPins_NotBackdated()
	{
		PinLockoutRules Rules = new(steps);
		PinLockoutState State = Rules.CreateState();
		State.Observe(start);

		DateTime SetBack = start.AddHours(-3);
		RecordAt(Rules, State, 1, 5, Number => SetBack.AddMinutes(Number));

		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), Rules.GetStatus(State, start.AddMinutes(30)));
	}

	/// <summary>Reads back exactly what was stored.</summary>
	[TestMethod]
	public void Test_10_SerializeAndParse_RoundTrip()
	{
		PinLockoutRules Rules = new(steps);
		PinLockoutState State = Rules.CreateState();
		RecordAt(Rules, State, 1, 7, Number => start.AddMinutes(Number));

		State.LastResetId = "ABC123";
		State.Generation = 42;
		byte[] Key = RecordSeal.CreateKey();

		PinLockoutState? Copy = PinLockoutState.Parse(State.Serialize(Key), steps.Length, Key);

		Assert.IsNotNull(Copy);
		Assert.AreEqual(State.Serialize(Key), Copy.Serialize(Key));
		Assert.AreEqual("ABC123", Copy.LastResetId);
		Assert.AreEqual(42, Copy.Generation);
		Assert.AreEqual(0, PinLockoutState.Parse(RecordSeal.Seal("2|0|0|0|0,0;0,0;0,0|", Key), 3, Key)!.Generation,
			"A sealed record without a generation reads as generation zero.");
		Assert.IsNull(PinLockoutState.Parse(RecordSeal.Seal("2|0|0|0|0,0;0,0;0,0||x", Key), 3, Key));
		Assert.IsNull(PinLockoutState.Parse(RecordSeal.Seal("2|0|0|0|0,0;0,0;0,0||-1", Key), 3, Key));
		Assert.AreEqual(Rules.GetStatus(State, start.AddMinutes(8)), Rules.GetStatus(Copy, start.AddMinutes(8)));
	}

	/// <summary>An open attempt is stored and read back; a record from before it was noted reads as having none; a reset clears it, and a
	/// damaged value is refused.</summary>
	[TestMethod]
	public void Test_10a_PendingAttempt_RoundTrip()
	{
		PinLockoutRules Rules = new(steps);
		PinLockoutState State = Rules.CreateState();
		State.HasPendingAttempt = true;
		byte[] Key = RecordSeal.CreateKey();

		PinLockoutState? Copy = PinLockoutState.Parse(State.Serialize(Key), steps.Length, Key);

		Assert.IsNotNull(Copy);
		Assert.IsTrue(Copy.HasPendingAttempt);
		Assert.IsTrue(State.Clone().HasPendingAttempt);
		Assert.IsFalse(PinLockoutState.Parse(RecordSeal.Seal("2|0|0|0|0,0;0,0;0,0||7", Key), 3, Key)!.HasPendingAttempt,
			"A record from before open attempts were noted has none.");
		Assert.IsFalse(PinLockoutState.Parse(RecordSeal.Seal("2|0|0|0|0,0;0,0;0,0||7|0", Key), 3, Key)!.HasPendingAttempt);
		Assert.IsNull(PinLockoutState.Parse(RecordSeal.Seal("2|0|0|0|0,0;0,0;0,0||7|2", Key), 3, Key));
		Assert.IsNull(PinLockoutState.Parse(RecordSeal.Seal("2|0|0|0|0,0;0,0;0,0||7|1|1", Key), 3, Key));

		Assert.IsTrue(State.Reset(false));
		Assert.IsFalse(State.HasPendingAttempt, "A reset takes the attempt back.");
	}

	/// <summary>Rejects stored text that is damaged, made for other lock steps, or not sealed.</summary>
	[TestMethod]
	public void Test_11_Parse_RejectsDamagedText()
	{
		byte[] Key = RecordSeal.CreateKey();

		Assert.IsNull(PinLockoutState.Parse(null, 3, Key));
		Assert.IsNull(PinLockoutState.Parse("", 3, Key));
		Assert.IsNull(PinLockoutState.Parse("2|0|0|0|0,0;0,0;0,0|", 3, Key), "Text without a valid seal is refused.");
		Assert.IsNull(PinLockoutState.Parse(RecordSeal.Seal("2|0|0|0|0,0;0,0|", Key), 3, Key));
		Assert.IsNull(PinLockoutState.Parse(RecordSeal.Seal("2|0|x|0|0,0;0,0;0,0|", Key), 3, Key));
		Assert.IsNull(PinLockoutState.Parse(RecordSeal.Seal("2|0|0|0|-1,0;0,0;0,0|", Key), 3, Key));
		Assert.IsNull(PinLockoutState.Parse(RecordSeal.Seal("2|0|0|0|0,0;0,0;0,0|a-b", Key), 3, Key), "A reset id that cannot be stored is refused.");
		Assert.IsNull(PinLockoutState.Parse(RecordSeal.Seal("1|0|0|0|0,0;0,0;0,0", Key), 3, Key), "The unsealed format is not read as sealed.");
		Assert.IsNotNull(PinLockoutState.Parse(RecordSeal.Seal("2|0|0|0|0,0;0,0;0,0|", Key), 3, Key));
	}

	/// <summary>Rejects a stored record whose counts were changed, also when the change keeps the old unkeyed checksum's form, so a
	/// record changed outside the app is never read as fewer wrong PINs.</summary>
	[TestMethod]
	public void Test_12_Parse_RejectsChangedCounts()
	{
		PinLockoutRules Rules = new(steps);
		PinLockoutState State = Rules.CreateState();
		RecordAt(Rules, State, 1, 4, Number => start.AddMinutes(Number));
		byte[] Key = RecordSeal.CreateKey();

		string Text = State.Serialize(Key);
		string Changed = Text.Replace("|4|", "|1|", StringComparison.Ordinal);

		Assert.AreNotEqual(Text, Changed);
		Assert.IsNull(PinLockoutState.Parse(Changed, steps.Length, Key));
		Assert.IsNull(PinLockoutState.Parse(Text, steps.Length, RecordSeal.CreateKey()), "A record sealed with another key is refused.");
	}

	/// <summary>Reads a record stored before records were sealed, with its unkeyed checksum, and refuses a damaged one.</summary>
	[TestMethod]
	public void Test_12a_ParseUnsealed_ReadsOlderRecords()
	{
		string Ticks = start.Ticks.ToString(CultureInfo.InvariantCulture);
		string Body = "1|" + Ticks + "|0|3|3," + Ticks + ";1,0;1,0";
		string Text = Body + "|" + Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Body)));

		PinLockoutState? State = PinLockoutState.ParseUnsealed(Text, steps.Length);

		Assert.IsNotNull(State);
		Assert.AreEqual(3, State.Failures);
		Assert.AreEqual(3, State.Levels[0]);
		Assert.IsNull(State.LastResetId);
		Assert.IsNull(PinLockoutState.ParseUnsealed(Text.Replace("|0|3|", "|0|1|", StringComparison.Ordinal), steps.Length));
		Assert.IsNull(PinLockoutState.Parse(Text, steps.Length, RecordSeal.CreateKey()), "An unsealed record never passes as sealed.");
	}

	/// <summary>A sealed value opens only with its key and only unchanged.</summary>
	[TestMethod]
	public void Test_12b_RecordSeal()
	{
		byte[] Key = RecordSeal.CreateKey();
		string Sealed = RecordSeal.Seal("started:ABC:digest", Key);

		Assert.AreEqual(RecordSeal.KeySize, Key.Length);
		Assert.AreEqual("started:ABC:digest", RecordSeal.Open(Sealed, Key));
		Assert.IsNull(RecordSeal.Open(Sealed, RecordSeal.CreateKey()));
		Assert.IsNull(RecordSeal.Open(Sealed.Replace("ABC", "ABD", StringComparison.Ordinal), Key));
		Assert.IsNull(RecordSeal.Open("started:ABC:digest", Key));
		Assert.IsNull(RecordSeal.Open("text|not base64!", Key));
		Assert.IsNull(RecordSeal.Open(null, Key));
	}

	/// <summary>Records wrong PINs number First to Last at the times given.</summary>
	private static void RecordAt(PinLockoutRules Rules, PinLockoutState State, int First, int Last, Func<int, DateTime> TimeOf)
	{
		for (int Number = First; Number <= Last; Number++)
			Rules.RecordFailure(State, TimeOf(Number));
	}

	/// <summary>Turns LoginAuditor's earliest login opportunity into a status.</summary>
	private static PinLockoutStatus ToStatus(DateTime? EarliestLogin)
	{
		if (EarliestLogin is null)
			return PinLockoutStatus.NotLocked;

		return EarliestLogin.Value == DateTime.MaxValue ? PinLockoutStatus.Forever : PinLockoutStatus.Until(EarliestLogin.Value);
	}

	/// <summary>A copy of LoginAuditor.ProcessLoginFailure, with the app's steps.</summary>
	/// <returns>If the endpoint gets blocked.</returns>
	private static bool ReferenceFailure(int[] Levels, DateTime[] Starts, DateTime Timestamp)
	{
		if (Levels.Any(Level => Level > 0))
		{
			int i = 0;

			while (i < Levels.Length)
			{
				if (Levels[i] < steps[i].Attempts)
				{
					Levels[i]++;
					break;
				}

				Levels[i] = 1;
				Starts[i] = Timestamp;
				i++;

				if (i >= Levels.Length)
					return true;
			}
		}
		else
		{
			for (int i = 0; i < Levels.Length; i++)
			{
				Levels[i] = 1;
				Starts[i] = Timestamp;
			}
		}

		return false;
	}

	/// <summary>A copy of LoginAuditor.GetEarliestLoginOpportunity, with the time passed in.</summary>
	private static DateTime? ReferenceEarliestLogin(int[] Levels, DateTime[] Starts, DateTime Now)
	{
		int i = 0;

		while (i < Levels.Length && Levels[i] >= steps[i].Attempts)
			i++;

		if (i == 0)
			return null;

		if (i >= Levels.Length)
			return DateTime.MaxValue;

		DateTime Next = Starts[i - 1] + steps[i - 1].Period;
		return Next <= Now ? null : Next;
	}
}
