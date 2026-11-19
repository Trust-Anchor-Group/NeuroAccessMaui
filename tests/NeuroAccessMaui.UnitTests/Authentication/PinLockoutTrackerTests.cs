using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using NeuroAccessMaui.Services.Authentication.Policy;
using NeuroAccessMaui.UnitTests.Authentication.Mocks;

namespace NeuroAccessMaui.UnitTests.Authentication;

/// <summary>Checks that the PIN lock is stored sealed, survives a restart, resists clock changes, fails closed, and that a lock for good holds.</summary>
[TestClass, TestCategory("Unit")]
public sealed class PinLockoutTrackerTests
{
	private static readonly (int Attempts, TimeSpan Period)[] steps =
	[
		(5, TimeSpan.FromHours(1)),
		(2, TimeSpan.FromHours(24)),
		(2, TimeSpan.FromHours(7 * 24))
	];

	private static readonly DateTime start = new(2026, 11, 18, 8, 0, 0, DateTimeKind.Utc);

	/// <summary>A lock is read back after a restart, with the same end.</summary>
	[TestMethod]
	public async Task Test_01_Restart_LockIsReadBack()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);

		PinLockoutTracker Before = CreateTracker(Store, Clock);
		await RecordFailuresAsync(Before, 5);

		Clock.Advance(TimeSpan.FromMinutes(10));

		PinLockoutTracker After = CreateTracker(Store, Clock);
		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await After.GetStatusAsync());
	}

	/// <summary>The wrong PINs before a restart still count towards the next lock.</summary>
	[TestMethod]
	public async Task Test_02_Restart_CountsAreReadBack()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);

		PinLockoutTracker Before = CreateTracker(Store, Clock);
		await RecordFailuresAsync(Before, 3);

		PinLockoutTracker After = CreateTracker(Store, Clock);
		Assert.AreEqual(new PinAttemptOutlook(false, 2, start.AddHours(1)), await After.DescribeAsync());
	}

	/// <summary>Setting the clock back during a lock, also across a restart, never ends it earlier.</summary>
	[TestMethod]
	public async Task Test_03_ClockSetBack_LockNeverEndsEarlier()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);

		PinLockoutTracker Before = CreateTracker(Store, Clock);
		await RecordFailuresAsync(Before, 5);

		Clock.Advance(TimeSpan.FromDays(-2));

		PinLockoutTracker After = CreateTracker(Store, Clock);
		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await After.GetStatusAsync());

		Clock.UtcNow = start.AddHours(1);
		Assert.AreEqual(PinLockoutStatus.NotLocked, await After.GetStatusAsync());
	}

	/// <summary>Wrong PINs entered after the clock was set back are dated at the latest time seen, also across a restart.</summary>
	[TestMethod]
	public async Task Test_04_ClockSetBack_WrongPinsAreNotBackdated()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);

		PinLockoutTracker Before = CreateTracker(Store, Clock);
		await Before.ResetAsync(false);

		Clock.Advance(TimeSpan.FromHours(-5));

		PinLockoutTracker After = CreateTracker(Store, Clock);
		await RecordFailuresAsync(After, 5);

		Clock.UtcNow = start.AddMinutes(30);
		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await After.GetStatusAsync());
	}

	/// <summary>Checks less than a minute apart still store the latest time seen once it has moved a minute, so a restart keeps it.</summary>
	[TestMethod]
	public async Task Test_05_ChecksUnderAMinuteApart_LatestTimeSeenIsStored()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);

		PinLockoutTracker Before = CreateTracker(Store, Clock);
		await Before.GetStatusAsync();

		for (int i = 0; i < 6; i++)
		{
			Clock.Advance(TimeSpan.FromSeconds(30));
			await Before.GetStatusAsync();
		}

		Clock.UtcNow = start.AddHours(-5);

		PinLockoutTracker After = CreateTracker(Store, Clock);
		await RecordFailuresAsync(After, 5);

		Clock.UtcNow = start.AddHours(1).AddMinutes(1);
		Assert.AreEqual(PinLockoutStatus.Until(start.AddMinutes(3).AddHours(1)), await After.GetStatusAsync());
	}

	/// <summary>A clock set forward and then back keeps the later time for wrong PINs, and the lock lasts until then; the jump is reported.</summary>
	[TestMethod]
	public async Task Test_06_ClockForwardThenBack_LockNotShortened()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);
		List<TimeSpan> Reported = [];

		PinLockoutTracker Before = CreateTracker(Store, Clock);
		Clock.Advance(TimeSpan.FromDays(3));
		await Before.GetStatusAsync();

		Clock.UtcNow = start;

		PinLockoutTracker After = CreateTracker(Store, Clock, ReportClockBehind: Reported.Add);
		await RecordFailuresAsync(After, 5);

		Clock.UtcNow = start.AddHours(2);
		Assert.AreEqual(PinLockoutStatus.Until(start.AddDays(3).AddHours(1)), await After.GetStatusAsync());
		Assert.IsTrue(Reported.Count > 0, "A clock more than a day behind is reported.");
	}

	/// <summary>The 20th wrong PIN locks for good; a normal reset cannot clear it, a reset after a strong check can, and it survives a restart.</summary>
	[TestMethod]
	public async Task Test_07_PermanentBlock()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);

		PinLockoutTracker Before = CreateTracker(Store, Clock);

		for (int i = 0; i < 20; i++)
		{
			await Before.RecordFailureAsync();
			Clock.Advance(TimeSpan.FromDays(2));
		}

		Assert.AreEqual(PinLockoutStatus.Forever, await Before.GetStatusAsync());
		Assert.IsFalse(await Before.ResetAsync(false));
		Assert.AreEqual(PinLockoutStatus.Forever, await Before.GetStatusAsync());

		Clock.Advance(TimeSpan.FromDays(365));

		PinLockoutTracker After = CreateTracker(Store, Clock);
		Assert.AreEqual(PinLockoutStatus.Forever, await After.GetStatusAsync());
		Assert.IsTrue(await After.ResetAsync(true));
		Assert.AreEqual(PinLockoutStatus.NotLocked, await After.GetStatusAsync());
	}

	/// <summary>A weak check leaves the counts alone: the service only resets them for the PIN or a strong check.</summary>
	[TestMethod]
	public async Task Test_08_WeakBiometrics_DoNotClearCounts()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);
		PinLockoutTracker Tracker = CreateTracker(Store, Clock);

		await RecordFailuresAsync(Tracker, 4);

		if (UnlockPolicy.ClearsFailures(ConfirmationKind.WeakBiometrics))
			await Tracker.ResetAsync(false);

		Assert.AreEqual(new PinAttemptOutlook(false, 1, start.AddHours(1)), await Tracker.DescribeAsync());

		if (UnlockPolicy.ClearsFailures(ConfirmationKind.Pin))
			await Tracker.ResetAsync(false);

		Assert.AreEqual(new PinAttemptOutlook(false, 5, start.AddHours(1)), await Tracker.DescribeAsync());
	}

	/// <summary>Without a stored record, the app's earlier count is replayed now and its lock for good is kept.</summary>
	[TestMethod]
	public async Task Test_09_FirstUse_CarriesOverEarlierState()
	{
		MockClock Clock = new(start);

		PinLockoutTracker Counted = CreateTracker(new MockPinLockoutStore(), Clock, (5, false));
		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await Counted.GetStatusAsync());

		PinLockoutTracker Blocked = CreateTracker(new MockPinLockoutStore(), Clock, (0, true));
		Assert.AreEqual(PinLockoutStatus.Forever, await Blocked.GetStatusAsync());
	}

	/// <summary>A record that cannot be read counts as locked; nothing is compared, recorded or stored over it.</summary>
	[TestMethod]
	public async Task Test_10_ReadFailure_LockedAndNotOverwritten()
	{
		MockPinLockoutStore Store = new() { Value = "kept", FailsToRead = true };
		List<Exception> Errors = [];
		PinLockoutTracker Tracker = CreateTracker(Store, new MockClock(start), (0, false), Errors.Add);

		Assert.AreEqual(PinLockoutStatus.Unreadable, await Tracker.GetStatusAsync());
		Assert.IsFalse(UnlockPolicy.MayComparePin(await Tracker.GetStatusAsync()));
		Assert.AreEqual(PinLockoutStatus.Unreadable, await Tracker.RecordFailureAsync());
		Assert.IsTrue((await Tracker.DescribeAsync()).IsLocked);
		Assert.IsFalse(await Tracker.ResetAsync(false));
		Assert.AreEqual(0, Store.SaveCount);
		Assert.AreEqual("kept", Store.Value);
		Assert.IsTrue(Errors.Count > 0);

		Store.FailsToRead = false;
		Store.Value = null;
		Assert.AreEqual(PinLockoutStatus.NotLocked, await Tracker.GetStatusAsync(), "Once the store can be read, the record is used.");
	}

	/// <summary>A damaged record counts as locked, and is not rebuilt from the earlier count.</summary>
	[TestMethod]
	public async Task Test_11_DamagedRecord_LockedAndNotRebuilt()
	{
		MockPinLockoutStore Store = new() { Value = "damaged" };
		PinLockoutTracker Tracker = CreateTracker(Store, new MockClock(start), (0, false));

		Assert.AreEqual(PinLockoutStatus.Unreadable, await Tracker.GetStatusAsync());
		Assert.AreEqual("damaged", Store.Value);
		Assert.AreEqual(0, Store.SaveCount);
	}

	/// <summary>A reset after a strong check replaces a record that cannot be read, sealed; a normal reset does not.</summary>
	[TestMethod]
	public async Task Test_12_StrongReset_ReplacesUnreadableRecord()
	{
		MockPinLockoutStore Store = new() { Value = "damaged" };
		PinLockoutTracker Tracker = CreateTracker(Store, new MockClock(start));

		Assert.IsFalse(await Tracker.ResetAsync(false));
		Assert.IsTrue(await Tracker.ResetAsync(true));
		Assert.AreEqual(PinLockoutStatus.NotLocked, await Tracker.GetStatusAsync());
		Assert.IsNotNull(Store.Seal.Key);
		Assert.IsNotNull(PinLockoutState.Parse(Store.Value, steps.Length, Store.Seal.Key));
	}

	/// <summary>A record that cannot be stored is reported, and the lock stays in force in memory.</summary>
	[TestMethod]
	public async Task Test_13_WriteFailure_LockKeptInMemory()
	{
		MockPinLockoutStore Store = new();
		List<Exception> Errors = [];
		PinLockoutTracker Tracker = CreateTracker(Store, new MockClock(start), null, Errors.Add);

		await Tracker.GetStatusAsync();
		Store.FailsToWrite = true;
		await RecordFailuresAsync(Tracker, 5);

		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await Tracker.GetStatusAsync());
		Assert.IsTrue(Errors.Count >= 5);
		Assert.IsFalse(await Tracker.ResetAsync(true), "A reset that is not stored is not reported as done.");
		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await Tracker.GetStatusAsync(), "The lock stays in force in memory.");
	}

	/// <summary>Once the PIN is accepted, a clock that jumped ahead before no longer makes later locks last until that time.</summary>
	[TestMethod]
	public async Task Test_14_PinAccepted_EarlierClockJumpForgotten()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);

		PinLockoutTracker Before = CreateTracker(Store, Clock);
		Clock.Advance(TimeSpan.FromDays(3));
		await Before.GetStatusAsync();

		Clock.UtcNow = start;
		Assert.IsTrue(await Before.ResetAsync(false));

		PinLockoutTracker After = CreateTracker(Store, Clock);
		await RecordFailuresAsync(After, 5);

		Clock.UtcNow = start.AddMinutes(30);
		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await After.GetStatusAsync(), "The lock lasts an hour from now, not from three days ahead.");
	}

	/// <summary>After the PIN is accepted, setting the clock back still cannot date wrong PINs before that moment, so no lock gets shorter.</summary>
	[TestMethod]
	public async Task Test_15_PinAccepted_ClockSetBackStillNeverShortensLock()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);

		PinLockoutTracker Tracker = CreateTracker(Store, Clock);
		Assert.IsTrue(await Tracker.ResetAsync(false));

		Clock.Advance(TimeSpan.FromHours(-5));
		await RecordFailuresAsync(Tracker, 5);

		Clock.UtcNow = start.AddMinutes(30);
		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await Tracker.GetStatusAsync());

		Clock.UtcNow = start.AddMinutes(-30);
		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await Tracker.GetStatusAsync());
	}

	/// <summary>A record changed outside the app, or sealed with another key, counts as locked and is not rebuilt.</summary>
	[TestMethod]
	public async Task Test_16_ChangedRecord_Unreadable()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);

		PinLockoutTracker Before = CreateTracker(Store, Clock);
		await RecordFailuresAsync(Before, 4);

		string Stored = Store.Value!;
		Store.Value = Stored.Replace("|4|", "|0|", StringComparison.Ordinal);
		Assert.AreNotEqual(Stored, Store.Value);

		PinLockoutTracker Changed = CreateTracker(Store, Clock, (0, false));
		Assert.AreEqual(PinLockoutStatus.Unreadable, await Changed.GetStatusAsync());

		Store.Value = Stored;
		Store.Seal.Key = RecordSeal.CreateKey();

		PinLockoutTracker OtherKey = CreateTracker(Store, Clock, (0, false));
		Assert.AreEqual(PinLockoutStatus.Unreadable, await OtherKey.GetStatusAsync());
		Assert.AreEqual(Stored, Store.Value, "A record that cannot be verified is never overwritten.");
	}

	/// <summary>A record from before records were sealed is read once and sealed; after that, an unsealed record counts as locked.</summary>
	[TestMethod]
	public async Task Test_17_OlderUnsealedRecord_ReadOnceThenSealed()
	{
		MockPinLockoutStore Store = new() { Value = UnsealedRecord(5) };
		MockClock Clock = new(start.AddMinutes(10));

		PinLockoutTracker First = CreateTracker(Store, Clock, (0, false));
		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await First.GetStatusAsync(), "The older record's lock is kept.");
		Assert.IsNotNull(Store.Seal.Key);
		Assert.IsNotNull(Store.Seal.Note);
		Assert.IsNotNull(PinLockoutState.Parse(Store.Value, steps.Length, Store.Seal.Key), "The record is sealed now.");

		Store.Value = UnsealedRecord(0);

		PinLockoutTracker Later = CreateTracker(Store, Clock, (0, false));
		Assert.AreEqual(PinLockoutStatus.Unreadable, await Later.GetStatusAsync(), "An unsealed record written later is refused.");
	}

	/// <summary>A record removed while the profile it protected is still stored counts as locked, not as a fresh start.</summary>
	[TestMethod]
	public async Task Test_18_RemovedRecord_SameProfile_Unreadable()
	{
		MockPinLockoutStore Store = new();
		Store.Seal.ProfileId = "profile-1";
		MockClock Clock = new(start);
		List<Exception> Errors = [];

		PinLockoutTracker Before = CreateTracker(Store, Clock);
		await RecordFailuresAsync(Before, 4);
		StringAssert.StartsWith(Store.Seal.Note, "sealed:profile-1|");

		Store.Value = null;

		PinLockoutTracker After = CreateTracker(Store, Clock, (0, false), Errors.Add);
		Assert.AreEqual(PinLockoutStatus.Unreadable, await After.GetStatusAsync());
		Assert.IsNull(Store.Value, "Nothing is made in its place.");
		Assert.IsTrue(Errors.Count > 0);

		Assert.IsTrue(await After.ResetAsync(true), "A reset after a strong check writes a new record.");
		Assert.AreEqual(PinLockoutStatus.NotLocked, await After.GetStatusAsync());
	}

	/// <summary>A missing record is new when the last sealed record protected another profile, as after installing the app again
	/// on a phone whose secure storage outlived it, or no profile at all.</summary>
	[TestMethod]
	public async Task Test_19_MissingRecord_OtherOrNoProfile_New()
	{
		MockClock Clock = new(start);

		MockPinLockoutStore Reinstalled = new();
		Reinstalled.Seal.Key = RecordSeal.CreateKey();
		Reinstalled.Seal.Note = "sealed:old-profile";
		Reinstalled.Seal.ProfileId = "new-profile";

		PinLockoutTracker AfterReinstall = CreateTracker(Reinstalled, Clock, (0, false));
		Assert.AreEqual(PinLockoutStatus.NotLocked, await AfterReinstall.GetStatusAsync());
		StringAssert.StartsWith(Reinstalled.Seal.Note, "sealed:new-profile|", "The note now names the profile stored now.");

		MockPinLockoutStore BeforeProfile = new();
		BeforeProfile.Seal.Key = RecordSeal.CreateKey();
		BeforeProfile.Seal.Note = "sealed:";
		BeforeProfile.Seal.ProfileId = "profile-1";

		PinLockoutTracker Onboarding = CreateTracker(BeforeProfile, Clock, (0, false));
		Assert.AreEqual(PinLockoutStatus.NotLocked, await Onboarding.GetStatusAsync());
	}

	/// <summary>A sealed record whose key is gone, or cannot be read, counts as locked.</summary>
	[TestMethod]
	public async Task Test_20_KeyMissingOrUnreadable_Unreadable()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);

		PinLockoutTracker Before = CreateTracker(Store, Clock);
		await RecordFailuresAsync(Before, 2);

		Store.Seal.FailsToReadKey = true;
		PinLockoutTracker Unreadable = CreateTracker(Store, Clock, (0, false));
		Assert.AreEqual(PinLockoutStatus.Unreadable, await Unreadable.GetStatusAsync());

		Store.Seal.FailsToReadKey = false;
		Store.Seal.Key = null;
		PinLockoutTracker Lost = CreateTracker(Store, Clock, (0, false));
		Assert.AreEqual(PinLockoutStatus.Unreadable, await Lost.GetStatusAsync());
	}

	/// <summary>The record notes the reset of a forgotten PIN that cleared it, keeps it across a restart and a later accepted PIN,
	/// and says nothing about it while it cannot be read.</summary>
	[TestMethod]
	public async Task Test_21_ResetId_NotedInRecord()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);

		PinLockoutTracker Before = CreateTracker(Store, Clock);
		await RecordFailuresAsync(Before, 5);
		Assert.IsFalse(await Before.HasAppliedResetAsync("R1"));
		Assert.IsTrue(await Before.ResetAsync(true, "R1"));
		Assert.IsTrue(await Before.HasAppliedResetAsync("R1"));

		PinLockoutTracker After = CreateTracker(Store, Clock);
		Assert.IsTrue(await After.HasAppliedResetAsync("R1"));
		Assert.IsTrue(await After.ResetAsync(false));
		Assert.IsTrue(await After.HasAppliedResetAsync("R1"));
		Assert.IsFalse(await After.HasAppliedResetAsync("R2"));

		MockPinLockoutStore Damaged = new() { Value = "damaged" };
		PinLockoutTracker Unreadable = CreateTracker(Damaged, Clock);
		Assert.IsFalse(await Unreadable.HasAppliedResetAsync("R1"));
	}

	/// <summary>An older sealed record written back over a newer one counts as locked: its generation is below the one noted in the
	/// secure storage.</summary>
	[TestMethod]
	public async Task Test_22_OlderSealedRecordWrittenBack_Unreadable()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);

		PinLockoutTracker Before = CreateTracker(Store, Clock);
		await RecordFailuresAsync(Before, 1);
		string Older = Store.Value!;

		await RecordFailuresAsync(Before, 4);
		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await Before.GetStatusAsync());

		Store.Value = Older;

		PinLockoutTracker After = CreateTracker(Store, Clock, (0, false));
		Assert.AreEqual(PinLockoutStatus.Unreadable, await After.GetStatusAsync(), "Writing back the record with one wrong PIN does not end the lock.");
		Assert.AreEqual(Older, Store.Value, "Nothing is stored over it.");
	}

	/// <summary>A note that could not be stored leaves the record newer than the note, which is still read; the next save brings the
	/// note up to date again.</summary>
	[TestMethod]
	public async Task Test_23_NoteBehindRecord_StillRead()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);

		PinLockoutTracker Before = CreateTracker(Store, Clock);
		await RecordFailuresAsync(Before, 2);

		Store.Seal.FailsToWriteNote = true;
		await RecordFailuresAsync(Before, 1);
		Store.Seal.FailsToWriteNote = false;

		PinLockoutTracker After = CreateTracker(Store, Clock, (0, false));
		Assert.AreEqual(new PinAttemptOutlook(false, 2, start.AddHours(1)), await After.DescribeAsync());

		await RecordFailuresAsync(After, 1);
		Assert.AreEqual(PinLockoutState.Parse(Store.Value, steps.Length, Store.Seal.Key!)!.Generation.ToString(CultureInfo.InvariantCulture),
			Store.Seal.Note![(Store.Seal.Note!.LastIndexOf('|') + 1)..]);
	}

	/// <summary>An unsealed record is read only while there is neither a note nor a key: once a key exists, as after a reset mark was
	/// sealed, it counts as damaged, even if the note could not be stored.</summary>
	[TestMethod]
	public async Task Test_24_UnsealedRecord_RefusedOnceKeyExists()
	{
		MockPinLockoutStore Store = new() { Value = UnsealedRecord(0) };
		Store.Seal.Key = RecordSeal.CreateKey();

		PinLockoutTracker Tracker = CreateTracker(Store, new MockClock(start), (0, false));
		Assert.AreEqual(PinLockoutStatus.Unreadable, await Tracker.GetStatusAsync());
	}

	/// <summary>A fresh install, or an update from the version before the lock record: nothing stored at all, no record, note or key,
	/// starts unlocked, and only what the earlier version counted carries over.</summary>
	[TestMethod]
	public async Task Test_25_NothingStored_StartsUnlocked()
	{
		MockClock Clock = new(start);

		MockPinLockoutStore Fresh = new();
		Fresh.Seal.ProfileId = "profile-1";
		PinLockoutTracker FreshTracker = CreateTracker(Fresh, Clock, (0, false));
		Assert.AreEqual(PinLockoutStatus.NotLocked, await FreshTracker.GetStatusAsync());
		Assert.IsFalse(await FreshTracker.HasAppliedResetAsync("none"));

		MockPinLockoutStore Updated = new();
		Updated.Seal.ProfileId = "profile-1";
		PinLockoutTracker UpdatedTracker = CreateTracker(Updated, Clock, (3, false));
		Assert.AreEqual(new PinAttemptOutlook(false, 2, start.AddHours(1)), await UpdatedTracker.DescribeAsync(),
			"The earlier version's three wrong PINs still count, but nothing is locked.");
	}

	/// <summary>Records wrong PINs.</summary>
	private static async Task RecordFailuresAsync(PinLockoutTracker Tracker, int Count)
	{
		for (int i = 0; i < Count; i++)
			await Tracker.RecordFailureAsync();
	}

	/// <summary>Writes a record as the app stored it before records were sealed: the given wrong PINs, all at the start time.</summary>
	private static string UnsealedRecord(int Failures)
	{
		string Ticks = start.Ticks.ToString(CultureInfo.InvariantCulture);
		string Levels = Failures == 0
			? "0,0;0,0;0,0"
			: Failures.ToString(CultureInfo.InvariantCulture) + "," + Ticks + ";1," + Ticks + ";1," + Ticks;
		string Body = "1|" + Ticks + "|0|" + Failures.ToString(CultureInfo.InvariantCulture) + "|" + Levels;

		return Body + "|" + Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Body)));
	}

	/// <summary>Creates a tracker with the app's lock steps, using the store's secure storage.</summary>
	private static PinLockoutTracker CreateTracker(MockPinLockoutStore Store, MockClock Clock, (long Failures, bool BlockedForever)? Earlier = null,
		Action<Exception>? ReportError = null, Action<TimeSpan>? ReportClockBehind = null)
	{
		Func<Task<(long Failures, bool BlockedForever)>>? EarlierState = Earlier is null
			? null
			: () => Task.FromResult(Earlier.Value);

		return new PinLockoutTracker(new PinLockoutRules(steps), Store, Store.Seal, () => Clock.UtcNow, EarlierState, ReportError, ReportClockBehind);
	}
}
