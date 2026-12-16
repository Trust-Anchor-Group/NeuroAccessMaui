using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using NeuroAccessMaui.Services.Authentication.Policy;
using NeuroAccessMaui.UnitTests.Authentication.Mocks;

namespace NeuroAccessMaui.UnitTests.Authentication;

/// <summary>Checks that the PIN lock is stored sealed, survives a restart and a power loss, resists clock changes, fails closed, and that a
/// lock for good holds.</summary>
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

	/// <summary>Without a stored record, as after an update from the version before the record, the old count of wrong PINs,
	/// whose lock has ended, never starts a new timed lock: 5, 10, 15 or 19 old wrong PINs all start unlocked, with every try
	/// left. Only a lock for good carries over.</summary>
	[TestMethod]
	public async Task Test_09_FirstUse_OnlyLockForGoodCarriesOver()
	{
		MockClock Clock = new(start);

		foreach (long OldFailures in new long[] { 5, 10, 15, 19 })
		{
			PinLockoutTracker Counted = CreateTracker(new MockPinLockoutStore(), Clock, (OldFailures, false));
			Assert.AreEqual(PinLockoutStatus.NotLocked, await Counted.GetStatusAsync(), OldFailures.ToString(CultureInfo.InvariantCulture));
			Assert.AreEqual(new PinAttemptOutlook(false, 5, start.AddHours(1)), await Counted.DescribeAsync(), OldFailures.ToString(CultureInfo.InvariantCulture));
		}

		PinLockoutTracker Blocked = CreateTracker(new MockPinLockoutStore(), Clock, (0, true));
		Assert.AreEqual(PinLockoutStatus.Forever, await Blocked.GetStatusAsync());

		PinLockoutTracker CountedAndBlocked = CreateTracker(new MockPinLockoutStore(), Clock, (19, true));
		Assert.AreEqual(PinLockoutStatus.Forever, await CountedAndBlocked.GetStatusAsync());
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

	/// <summary>A record that cannot be stored on the disk is reported, and the lock stays in force in memory.</summary>
	[TestMethod]
	public async Task Test_13_WriteFailure_LockKeptInMemory()
	{
		MockPinLockoutStore Store = new();
		List<Exception> Errors = [];
		PinLockoutTracker Tracker = CreateTracker(Store, new MockClock(start), null, Errors.Add);

		await Tracker.GetStatusAsync();
		Store.Durable.FailsToWrite = true;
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

	/// <summary>A record changed outside the app in every copy, or sealed with another key, counts as locked and is not rebuilt.</summary>
	[TestMethod]
	public async Task Test_16_ChangedRecord_Unreadable()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);

		PinLockoutTracker Before = CreateTracker(Store, Clock);
		await RecordFailuresAsync(Before, 4);

		string Stored = Store.Value!;
		string?[] StoredSlots = Store.Durable.CopySlots();
		string Changed = Stored.Replace("|4|", "|0|", StringComparison.Ordinal);
		Assert.AreNotEqual(Stored, Changed);

		Store.Value = Changed;
		Store.Durable.Slots[0] = Changed;
		Store.Durable.Slots[1] = Changed;

		PinLockoutTracker ChangedTracker = CreateTracker(Store, Clock, (0, false));
		Assert.AreEqual(PinLockoutStatus.Unreadable, await ChangedTracker.GetStatusAsync());

		Store.Value = Stored;
		Store.Durable.RestoreSlots(StoredSlots);
		Store.Seal.Key = RecordSeal.CreateKey();

		PinLockoutTracker OtherKey = CreateTracker(Store, Clock, (0, false));
		Assert.AreEqual(PinLockoutStatus.Unreadable, await OtherKey.GetStatusAsync());
		Assert.AreEqual(Stored, Store.Value, "A record that cannot be verified is never overwritten.");
		CollectionAssert.AreEqual(StoredSlots, Store.Durable.Slots, "Nor is the copy on the disk.");
	}

	/// <summary>A record from before records were sealed is read once and sealed; after that, an unsealed record is never read: the sealed
	/// copy on the disk is used instead, and without one it counts as locked.</summary>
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
		Assert.IsNotNull(NewestOnDisk(Store), "And on the disk.");

		Store.Value = UnsealedRecord(0);

		PinLockoutTracker Later = CreateTracker(Store, Clock, (0, false));
		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await Later.GetStatusAsync(), "An unsealed record written later does not end the lock.");
		Assert.IsNotNull(PinLockoutState.Parse(Store.Value, steps.Length, Store.Seal.Key), "The database copy is sealed again.");

		Store.Value = UnsealedRecord(0);
		Store.Durable.Clear();

		PinLockoutTracker Alone = CreateTracker(Store, Clock, (0, false));
		Assert.AreEqual(PinLockoutStatus.Unreadable, await Alone.GetStatusAsync(), "An unsealed record written later is refused.");
	}

	/// <summary>A record removed from every copy while the profile it protected is still stored counts as locked, not as a fresh start.</summary>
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
		Store.Durable.Clear();

		PinLockoutTracker After = CreateTracker(Store, Clock, (0, false), Errors.Add);
		Assert.AreEqual(PinLockoutStatus.Unreadable, await After.GetStatusAsync());
		Assert.IsNull(Store.Value, "Nothing is made in its place.");
		Assert.IsNull(NewestOnDisk(Store), "Not on the disk either.");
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

	/// <summary>An older sealed record written back over a newer one in every copy counts as locked: its generation is below the one noted
	/// in the secure storage.</summary>
	[TestMethod]
	public async Task Test_22_OlderSealedRecordWrittenBack_Unreadable()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);

		PinLockoutTracker Before = CreateTracker(Store, Clock);
		await RecordFailuresAsync(Before, 1);
		string Older = Store.Value!;
		string?[] OlderSlots = Store.Durable.CopySlots();

		await RecordFailuresAsync(Before, 4);
		Assert.IsTrue((await Before.GetStatusAsync()).IsLocked);

		Store.Value = Older;
		Store.Durable.RestoreSlots(OlderSlots);

		PinLockoutTracker After = CreateTracker(Store, Clock, (0, false));
		Assert.AreEqual(PinLockoutStatus.Unreadable, await After.GetStatusAsync(), "Writing back the record with one wrong PIN does not end the lock.");
		Assert.AreEqual(Older, Store.Value, "Nothing is stored over it.");
		CollectionAssert.AreEqual(OlderSlots, Store.Durable.Slots, "Nor over the copy on the disk.");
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
		Assert.AreEqual(new PinAttemptOutlook(false, 5, start.AddHours(1)), await UpdatedTracker.DescribeAsync(),
			"The earlier version's wrong PINs start no lock, and every try is left.");
	}

	/// <summary>A phone that lost power can lose the last database writes of the record while the note in the secure storage survives.
	/// The copy on the disk is current, so no wrong PIN is lost and nobody is locked; the database copy is written again.</summary>
	[TestMethod]
	public async Task Test_26_LostDatabaseWrites_CopyOnDiskCurrent_NothingLost()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);
		List<Exception> Errors = [];

		PinLockoutTracker Before = CreateTracker(Store, Clock);
		await AttemptWrongPinsAsync(Before, 1);

		Store.KeepsWritesInMemory = true;
		await AttemptWrongPinsAsync(Before, 2);
		await SaveOverMinutesAsync(Before, Clock, 20);
		Store.LosePower();

		Assert.IsTrue(DatabaseCopy(Store)!.Generation < NewestOnDisk(Store)!.Generation, "The database copy is behind.");

		PinLockoutTracker After = CreateTracker(Store, Clock, (0, false), Errors.Add);
		Assert.AreEqual(new PinAttemptOutlook(false, 2, start.AddHours(1)), await After.DescribeAsync(), "No wrong PIN is lost, and nobody is locked.");
		Assert.IsTrue(Errors.Count > 0, "The copy that is behind is reported.");
		Assert.AreEqual(NewestOnDisk(Store)!.Generation, DatabaseCopy(Store)!.Generation, "The database copy is written again.");
	}

	/// <summary>Every copy behind the note counts as an older record written back, even one save behind: there is no window in which an
	/// older record is read, so writing back the copies from before the fifth wrong PIN gives no tries back.</summary>
	[TestMethod]
	public async Task Test_27_EveryCopyBehindNote_NoWindow()
	{
		MockClock Clock = new(start);

		MockPinLockoutStore OneSave = new();
		PinLockoutTracker OneSaveTracker = CreateTracker(OneSave, Clock);
		await OneSaveTracker.GetStatusAsync();
		string Record = OneSave.Value!;
		string?[] Slots = OneSave.Durable.CopySlots();
		await SaveOverMinutesAsync(OneSaveTracker, Clock, 1);

		OneSave.Value = Record;
		OneSave.Durable.RestoreSlots(Slots);
		Assert.AreEqual(PinLockoutStatus.Unreadable, await CreateTracker(OneSave, Clock, (0, false)).GetStatusAsync());

		MockPinLockoutStore Attacked = new();
		PinLockoutTracker AttackedTracker = CreateTracker(Attacked, Clock);
		await AttemptWrongPinsAsync(AttackedTracker, 4);
		string BeforeFifth = Attacked.Value!;
		string?[] SlotsBeforeFifth = Attacked.Durable.CopySlots();
		await AttemptWrongPinsAsync(AttackedTracker, 1);
		Assert.IsTrue((await AttackedTracker.GetStatusAsync()).IsLocked);

		Attacked.Value = BeforeFifth;
		Attacked.Durable.RestoreSlots(SlotsBeforeFifth);
		Assert.AreEqual(PinLockoutStatus.Unreadable, await CreateTracker(Attacked, Clock, (0, false)).GetStatusAsync());
	}

	/// <summary>Every copy gone while the note names the stored profile counts as removed, right after the record was first made as after
	/// many saves. When only the database write was lost, as when the phone lost power right after the record was first made, the copy on
	/// the disk is read.</summary>
	[TestMethod]
	public async Task Test_28_EveryCopyGone_RemovedFromTheFirstSave()
	{
		MockClock Clock = new(start);
		List<Exception> Errors = [];

		MockPinLockoutStore Removed = new();
		Removed.Seal.ProfileId = "profile-1";
		await CreateTracker(Removed, Clock).GetStatusAsync();
		StringAssert.StartsWith(Removed.Seal.Note, "sealed:profile-1|");

		Removed.Value = null;
		Removed.Durable.Clear();
		Assert.AreEqual(PinLockoutStatus.Unreadable, await CreateTracker(Removed, Clock, (0, false), Errors.Add).GetStatusAsync());
		Assert.IsTrue(Errors.Count > 0);

		MockPinLockoutStore Lost = new() { KeepsWritesInMemory = true };
		Lost.Seal.ProfileId = "profile-1";
		await AttemptWrongPinsAsync(CreateTracker(Lost, Clock), 1);
		Lost.LosePower();
		Assert.IsNull(Lost.Value, "No database write reached the disk.");

		Assert.AreEqual(new PinAttemptOutlook(false, 4, start.AddHours(1)), await CreateTracker(Lost, Clock, (0, false)).DescribeAsync());
		Assert.IsNotNull(Lost.Value, "The database copy is written again.");
	}

	/// <summary>Wrong PINs and then a forced restart before the database reaches the disk: the count is kept, so the restart gives no new
	/// tries, and the fifth wrong PIN still locks.</summary>
	[TestMethod]
	public async Task Test_29_ForcedRestartAfterWrongPins_CountKept()
	{
		MockClock Clock = new(start);

		MockPinLockoutStore Five = new() { KeepsWritesInMemory = true };
		Five.Seal.ProfileId = "profile-1";
		await AttemptWrongPinsAsync(CreateTracker(Five, Clock), 5);
		Five.LosePower();

		PinLockoutTracker AfterFive = CreateTracker(Five, Clock, (0, false));
		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await AfterFive.GetStatusAsync());
		Assert.IsFalse(await AfterFive.BeginAttemptAsync(), "No PIN is compared during the lock.");

		MockPinLockoutStore Four = new() { KeepsWritesInMemory = true };
		Four.Seal.ProfileId = "profile-1";
		await AttemptWrongPinsAsync(CreateTracker(Four, Clock), 4);
		Four.LosePower();

		PinLockoutTracker AfterFour = CreateTracker(Four, Clock, (0, false));
		Assert.AreEqual(new PinAttemptOutlook(false, 1, start.AddHours(1)), await AfterFour.DescribeAsync(), "The restart gives no new tries.");
		await AttemptWrongPinsAsync(AfterFour, 1);
		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await AfterFour.GetStatusAsync());
	}

	/// <summary>The app ended, or the power cut, while a PIN is checked, before its result is stored: the attempt counts as a wrong PIN,
	/// once, and the check is reported. A fifth attempt cut short locks as a fifth wrong PIN does.</summary>
	[TestMethod]
	public async Task Test_30_KilledDuringCheck_AttemptCountsAsWrong()
	{
		MockClock Clock = new(start);
		List<Exception> Errors = [];

		MockPinLockoutStore Store = new() { KeepsWritesInMemory = true };
		PinLockoutTracker Before = CreateTracker(Store, Clock);
		await AttemptWrongPinsAsync(Before, 2);
		Assert.IsTrue(await Before.BeginAttemptAsync());
		Store.LosePower();

		Assert.AreEqual(new PinAttemptOutlook(false, 2, start.AddHours(1)), await CreateTracker(Store, Clock, (0, false), Errors.Add).DescribeAsync(),
			"The open attempt counts as a wrong PIN.");
		Assert.IsTrue(Errors.Count > 0, "The check that was cut short is reported.");
		Assert.AreEqual(new PinAttemptOutlook(false, 2, start.AddHours(1)), await CreateTracker(Store, Clock, (0, false)).DescribeAsync(),
			"It counts only once.");

		MockPinLockoutStore Fifth = new() { KeepsWritesInMemory = true };
		PinLockoutTracker FifthTracker = CreateTracker(Fifth, Clock);
		await AttemptWrongPinsAsync(FifthTracker, 4);
		Assert.IsTrue(await FifthTracker.BeginAttemptAsync());
		Fifth.LosePower();

		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await CreateTracker(Fifth, Clock, (0, false)).GetStatusAsync());
	}

	/// <summary>The app ended, or the power cut, right after a correct PIN or a reset: nobody is locked, and the attempt does not count.</summary>
	[TestMethod]
	public async Task Test_31_KilledAfterCorrectPinOrReset_NotLocked()
	{
		MockClock Clock = new(start);

		MockPinLockoutStore Accepted = new() { KeepsWritesInMemory = true };
		PinLockoutTracker AcceptedTracker = CreateTracker(Accepted, Clock);
		await AttemptWrongPinsAsync(AcceptedTracker, 4);
		await AcceptPinAsync(AcceptedTracker);
		Accepted.LosePower();
		Assert.AreEqual(new PinAttemptOutlook(false, 5, start.AddHours(1)), await CreateTracker(Accepted, Clock, (0, false)).DescribeAsync());

		MockPinLockoutStore Blocked = new() { KeepsWritesInMemory = true };
		PinLockoutTracker BlockedTracker = CreateTracker(Blocked, Clock, (0, true));
		Assert.AreEqual(PinLockoutStatus.Forever, await BlockedTracker.GetStatusAsync());
		Assert.IsTrue(await BlockedTracker.ResetAsync(true, "R1"));
		Blocked.LosePower();

		PinLockoutTracker AfterReset = CreateTracker(Blocked, Clock, (0, true));
		Assert.AreEqual(PinLockoutStatus.NotLocked, await AfterReset.GetStatusAsync());
		Assert.IsTrue(await AfterReset.HasAppliedResetAsync("R1"));

		MockPinLockoutStore Taken = new() { KeepsWritesInMemory = true };
		PinLockoutTracker TakenTracker = CreateTracker(Taken, Clock);
		await AttemptWrongPinsAsync(TakenTracker, 2);
		Assert.IsTrue(await TakenTracker.BeginAttemptAsync());
		await TakenTracker.EndAcceptedAttemptAsync();
		Taken.LosePower();
		Assert.AreEqual(new PinAttemptOutlook(false, 3, start.AddHours(1)), await CreateTracker(Taken, Clock, (0, false)).DescribeAsync(),
			"An attempt taken back without a reset does not count either.");
	}

	/// <summary>While its PIN is checked, an open attempt does not count, so the right PIN on the last try before the lock for good is still
	/// accepted; a wrong one locks for good.</summary>
	[TestMethod]
	public async Task Test_32_LastTryBeforeLockForGood_CountsOnlyByResult()
	{
		MockClock Clock = new(start);

		MockPinLockoutStore Right = new();
		PinLockoutTracker RightTracker = CreateTracker(Right, Clock);
		await AttemptWrongPinsSpreadOutAsync(RightTracker, Clock, 19);
		Assert.IsTrue(await RightTracker.BeginAttemptAsync());
		Assert.AreEqual(PinLockoutStatus.NotLocked, await RightTracker.GetStatusAsync(), "The open attempt does not count while its PIN is checked.");
		Assert.IsTrue(await RightTracker.ResetAsync(false), "The right PIN is accepted.");
		Assert.AreEqual(PinLockoutStatus.NotLocked, await CreateTracker(Right, Clock).GetStatusAsync());

		MockPinLockoutStore Wrong = new();
		await AttemptWrongPinsSpreadOutAsync(CreateTracker(Wrong, Clock), Clock, 20);
		Assert.AreEqual(PinLockoutStatus.Forever, await CreateTracker(Wrong, Clock).GetStatusAsync());
	}

	/// <summary>Copies that disagree: the valid one with the higher generation wins, whichever copy it is, and the older one is written
	/// again. A changed database copy is not read while the copy on the disk is valid.</summary>
	[TestMethod]
	public async Task Test_33_CopiesDisagree_NewerWinsAndOlderRewritten()
	{
		MockClock Clock = new(start);

		MockPinLockoutStore DiskNewer = new();
		PinLockoutTracker DiskNewerTracker = CreateTracker(DiskNewer, Clock);
		await AttemptWrongPinsAsync(DiskNewerTracker, 1);
		string OlderDatabase = DiskNewer.Value!;
		await AttemptWrongPinsAsync(DiskNewerTracker, 1);
		DiskNewer.Value = OlderDatabase;

		Assert.AreEqual(new PinAttemptOutlook(false, 3, start.AddHours(1)), await CreateTracker(DiskNewer, Clock, (0, false)).DescribeAsync());
		Assert.AreEqual(2, DatabaseCopy(DiskNewer)!.Failures, "The database copy is written again.");
		Assert.AreEqual(NewestOnDisk(DiskNewer)!.Generation, DatabaseCopy(DiskNewer)!.Generation);

		MockPinLockoutStore DatabaseNewer = new();
		PinLockoutTracker DatabaseNewerTracker = CreateTracker(DatabaseNewer, Clock);
		await AttemptWrongPinsAsync(DatabaseNewerTracker, 1);
		string?[] OlderSlots = DatabaseNewer.Durable.CopySlots();
		await AttemptWrongPinsAsync(DatabaseNewerTracker, 1);
		DatabaseNewer.Durable.RestoreSlots(OlderSlots);

		Assert.AreEqual(new PinAttemptOutlook(false, 3, start.AddHours(1)), await CreateTracker(DatabaseNewer, Clock, (0, false)).DescribeAsync());
		Assert.AreEqual(2, NewestOnDisk(DatabaseNewer)!.Failures, "The copy on the disk is written again.");
		Assert.AreEqual(DatabaseCopy(DatabaseNewer)!.Generation, NewestOnDisk(DatabaseNewer)!.Generation);

		MockPinLockoutStore Changed = new();
		PinLockoutTracker ChangedTracker = CreateTracker(Changed, Clock);
		await AttemptWrongPinsAsync(ChangedTracker, 4);
		Changed.Value = Changed.Value!.Replace("|4|", "|0|", StringComparison.Ordinal);

		Assert.AreEqual(new PinAttemptOutlook(false, 1, start.AddHours(1)), await CreateTracker(Changed, Clock, (0, false)).DescribeAsync(),
			"The changed database copy gives no tries back.");
		Assert.AreEqual(4, DatabaseCopy(Changed)!.Failures, "It is written again from the copy on the disk.");
	}

	/// <summary>A slot on the disk that is damaged, as when the power is lost during its write, or sealed with a key that was lost before it
	/// reached the secure storage, counts as empty: the other slot or the database copy is used, and with no copy left and no note, the
	/// record counts as never made.</summary>
	[TestMethod]
	public async Task Test_34_DamagedSlot_OtherSlotOrCopyUsed()
	{
		MockClock Clock = new(start);
		List<Exception> Errors = [];

		MockPinLockoutStore Torn = new() { KeepsWritesInMemory = true };
		PinLockoutTracker TornTracker = CreateTracker(Torn, Clock);
		await AttemptWrongPinsAsync(TornTracker, 2);
		Assert.IsTrue(await TornTracker.BeginAttemptAsync());
		Torn.Durable.CutsNextWriteShort = true;
		await TornTracker.RecordFailureAsync();
		Torn.LosePower();

		Assert.AreEqual(new PinAttemptOutlook(false, 2, start.AddHours(1)), await CreateTracker(Torn, Clock, (0, false), Errors.Add).DescribeAsync(),
			"The other slot holds the open attempt, which counts.");
		Assert.IsTrue(Errors.Count > 0, "The damaged slot is reported.");

		MockPinLockoutStore BadSeal = new();
		await AttemptWrongPinsAsync(CreateTracker(BadSeal, Clock), 2);
		BadSeal.Durable.Slots[NewestSlotIndex(BadSeal)] = "damaged";

		Assert.AreEqual(new PinAttemptOutlook(false, 3, start.AddHours(1)), await CreateTracker(BadSeal, Clock, (0, false)).DescribeAsync(),
			"The database copy is used.");
		Assert.AreEqual(2, NewestOnDisk(BadSeal)!.Failures, "The copy on the disk is written again.");

		MockPinLockoutStore FirstWrite = new();
		FirstWrite.Seal.ProfileId = "profile-1";
		FirstWrite.Durable.CutsNextWriteShort = true;
		await CreateTracker(FirstWrite, Clock).GetStatusAsync();
		FirstWrite.LosePower();
		Assert.IsNull(FirstWrite.Seal.Note, "Nothing was noted, since the record never reached the disk.");
		Assert.AreEqual(PinLockoutStatus.NotLocked, await CreateTracker(FirstWrite, Clock, (0, false)).GetStatusAsync(),
			"A first record whose write was cut short counts as never made.");

		MockPinLockoutStore KeyLost = new() { KeepsWritesInMemory = true };
		KeyLost.Seal.ProfileId = "profile-1";
		await AttemptWrongPinsAsync(CreateTracker(KeyLost, Clock), 1);
		KeyLost.LosePower();
		KeyLost.Seal.Key = null;
		KeyLost.Seal.Note = null;
		Assert.AreEqual(PinLockoutStatus.NotLocked, await CreateTracker(KeyLost, Clock, (0, false)).GetStatusAsync(),
			"Slots whose key never reached the secure storage count as empty.");
	}

	/// <summary>An attempt that cannot be stored on the disk is not compared, and the app counts as locked, rather than saying a PIN was
	/// wrong, until a record is stored again; the attempt is not counted.</summary>
	[TestMethod]
	public async Task Test_35_AttemptNotStored_NotComparedAndLocked()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);
		List<Exception> Errors = [];
		PinLockoutTracker Tracker = CreateTracker(Store, Clock, null, Errors.Add);

		await AttemptWrongPinsAsync(Tracker, 1);
		Store.Durable.FailsToWrite = true;

		Assert.IsFalse(await Tracker.BeginAttemptAsync());
		Assert.AreEqual(PinLockoutStatus.Unreadable, await Tracker.GetStatusAsync());
		Assert.IsFalse(UnlockPolicy.MayComparePin(await Tracker.GetStatusAsync()));
		Assert.IsTrue((await Tracker.DescribeAsync()).IsLocked);
		Assert.IsTrue(Errors.Count > 0);

		Store.Durable.FailsToWrite = false;
		Clock.Advance(TimeSpan.FromMinutes(1));

		Assert.AreEqual(PinLockoutStatus.NotLocked, await Tracker.GetStatusAsync(), "Once a record is stored again, the app is not locked.");
		Assert.AreEqual(new PinAttemptOutlook(false, 4, start.AddHours(1)), await Tracker.DescribeAsync(), "The attempt that was not stored is not counted.");
	}

	/// <summary>A database copy that cannot be stored is reported; the copy on the disk keeps the record, and a restart reads it.</summary>
	[TestMethod]
	public async Task Test_36_DatabaseWriteFails_CopyOnDiskKeepsRecord()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);
		List<Exception> Errors = [];
		PinLockoutTracker Tracker = CreateTracker(Store, Clock, null, Errors.Add);

		await Tracker.GetStatusAsync();
		Store.FailsToWrite = true;
		await AttemptWrongPinsAsync(Tracker, 3);

		Assert.IsTrue(Errors.Count >= 6, "Each database write that fails is reported.");
		Assert.AreEqual(new PinAttemptOutlook(false, 2, start.AddHours(1)), await CreateTracker(Store, Clock, (0, false)).DescribeAsync());
	}

	/// <summary>Saves the record the given number of times, once a minute, as the record does on its own while the app is used.</summary>
	private static async Task SaveOverMinutesAsync(PinLockoutTracker Tracker, MockClock Clock, int Count)
	{
		for (int i = 0; i < Count; i++)
		{
			Clock.Advance(TimeSpan.FromMinutes(1));
			await Tracker.GetStatusAsync();
		}
	}

	/// <summary>Records wrong PINs.</summary>
	private static async Task RecordFailuresAsync(PinLockoutTracker Tracker, int Count)
	{
		for (int i = 0; i < Count; i++)
			await Tracker.RecordFailureAsync();
	}

	/// <summary>Enters wrong PINs as the authentication service does: each attempt is stored as open before the PIN is compared, and then
	/// counted.</summary>
	private static async Task AttemptWrongPinsAsync(PinLockoutTracker Tracker, int Count)
	{
		for (int i = 0; i < Count; i++)
		{
			Assert.IsTrue(await Tracker.BeginAttemptAsync(), "The attempt is stored before the PIN is compared.");
			await Tracker.RecordFailureAsync();
		}
	}

	/// <summary>Enters wrong PINs two days apart, so no timed lock is in force at the next one.</summary>
	private static async Task AttemptWrongPinsSpreadOutAsync(PinLockoutTracker Tracker, MockClock Clock, int Count)
	{
		for (int i = 0; i < Count; i++)
		{
			await AttemptWrongPinsAsync(Tracker, 1);
			Clock.Advance(TimeSpan.FromDays(2));
		}
	}

	/// <summary>Enters the right PIN as the authentication service does: the attempt is stored as open, taken back at once, and then
	/// the record is reset.</summary>
	private static async Task AcceptPinAsync(PinLockoutTracker Tracker)
	{
		Assert.IsTrue(await Tracker.BeginAttemptAsync());
		await Tracker.EndAcceptedAttemptAsync();
		Assert.IsTrue(await Tracker.ResetAsync(false));
	}

	/// <summary>Reads the database copy, or null if it is missing or does not open with the stored key.</summary>
	private static PinLockoutState? DatabaseCopy(MockPinLockoutStore Store)
	{
		return Store.Seal.Key is null ? null : PinLockoutState.Parse(Store.Value, steps.Length, Store.Seal.Key);
	}

	/// <summary>Reads the newest valid record on the disk, or null if there is none.</summary>
	private static PinLockoutState? NewestOnDisk(MockPinLockoutStore Store)
	{
		int Slot = NewestSlotIndex(Store);
		return Slot < 0 ? null : PinLockoutState.Parse(Store.Durable.Slots[Slot], steps.Length, Store.Seal.Key!);
	}

	/// <summary>Finds the slot on the disk that holds the newest valid record, or -1 if none does.</summary>
	private static int NewestSlotIndex(MockPinLockoutStore Store)
	{
		int Newest = -1;
		long Generation = -1;

		if (Store.Seal.Key is null)
			return Newest;

		for (int i = 0; i < Store.Durable.Slots.Length; i++)
		{
			PinLockoutState? Slot = PinLockoutState.Parse(Store.Durable.Slots[i], steps.Length, Store.Seal.Key);
			if (Slot is not null && Slot.Generation > Generation)
			{
				Newest = i;
				Generation = Slot.Generation;
			}
		}

		return Newest;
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

	/// <summary>Creates a tracker with the app's lock steps, using the store's copy on the disk and its secure storage.</summary>
	private static PinLockoutTracker CreateTracker(MockPinLockoutStore Store, MockClock Clock, (long Failures, bool BlockedForever)? Earlier = null,
		Action<Exception>? ReportError = null, Action<TimeSpan>? ReportClockBehind = null)
	{
		Func<Task<(long Failures, bool BlockedForever)>>? EarlierState = Earlier is null
			? null
			: () => Task.FromResult(Earlier.Value);

		return new PinLockoutTracker(new PinLockoutRules(steps), Store, Store.Durable, Store.Seal, () => Clock.UtcNow, EarlierState, ReportError,
			ReportClockBehind);
	}
}
