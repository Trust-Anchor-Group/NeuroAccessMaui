using NeuroAccessMaui.Services.Authentication.Policy;
using NeuroAccessMaui.UnitTests.Authentication.Mocks;

namespace NeuroAccessMaui.UnitTests.Authentication;

/// <summary>Checks that the PIN lock is stored, survives a restart, resists clock changes, fails closed, and that a lock for good holds.</summary>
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

		using (PinLockoutTracker Before = CreateTracker(Store, Clock))
			await RecordFailuresAsync(Before, 5);

		Clock.Advance(TimeSpan.FromMinutes(10));

		using PinLockoutTracker After = CreateTracker(Store, Clock);
		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await After.GetStatusAsync());
	}

	/// <summary>The wrong PINs before a restart still count towards the next lock.</summary>
	[TestMethod]
	public async Task Test_02_Restart_CountsAreReadBack()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);

		using (PinLockoutTracker Before = CreateTracker(Store, Clock))
			await RecordFailuresAsync(Before, 3);

		using PinLockoutTracker After = CreateTracker(Store, Clock);
		Assert.AreEqual(new PinAttemptOutlook(false, 2, start.AddHours(1)), await After.DescribeAsync());
	}

	/// <summary>Setting the clock back during a lock, also across a restart, never ends it earlier.</summary>
	[TestMethod]
	public async Task Test_03_ClockSetBack_LockNeverEndsEarlier()
	{
		MockPinLockoutStore Store = new();
		MockClock Clock = new(start);

		using (PinLockoutTracker Before = CreateTracker(Store, Clock))
			await RecordFailuresAsync(Before, 5);

		Clock.Advance(TimeSpan.FromDays(-2));

		using PinLockoutTracker After = CreateTracker(Store, Clock);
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

		using (PinLockoutTracker Before = CreateTracker(Store, Clock))
			await Before.ResetAsync(false);

		Clock.Advance(TimeSpan.FromHours(-5));

		using PinLockoutTracker After = CreateTracker(Store, Clock);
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

		using (PinLockoutTracker Before = CreateTracker(Store, Clock))
		{
			await Before.GetStatusAsync();

			for (int i = 0; i < 6; i++)
			{
				Clock.Advance(TimeSpan.FromSeconds(30));
				await Before.GetStatusAsync();
			}
		}

		Clock.UtcNow = start.AddHours(-5);

		using PinLockoutTracker After = CreateTracker(Store, Clock);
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

		using (PinLockoutTracker Before = CreateTracker(Store, Clock))
		{
			Clock.Advance(TimeSpan.FromDays(3));
			await Before.GetStatusAsync();
		}

		Clock.UtcNow = start;

		using PinLockoutTracker After = CreateTracker(Store, Clock, ReportClockBehind: Reported.Add);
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

		using (PinLockoutTracker Before = CreateTracker(Store, Clock))
		{
			for (int i = 0; i < 20; i++)
			{
				await Before.RecordFailureAsync();
				Clock.Advance(TimeSpan.FromDays(2));
			}

			Assert.AreEqual(PinLockoutStatus.Forever, await Before.GetStatusAsync());
			Assert.IsFalse(await Before.ResetAsync(false));
			Assert.AreEqual(PinLockoutStatus.Forever, await Before.GetStatusAsync());
		}

		Clock.Advance(TimeSpan.FromDays(365));

		using PinLockoutTracker After = CreateTracker(Store, Clock);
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
		using PinLockoutTracker Tracker = CreateTracker(Store, Clock);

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

		using (PinLockoutTracker Counted = CreateTracker(new MockPinLockoutStore(), Clock, (5, false)))
			Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await Counted.GetStatusAsync());

		using (PinLockoutTracker Blocked = CreateTracker(new MockPinLockoutStore(), Clock, (0, true)))
			Assert.AreEqual(PinLockoutStatus.Forever, await Blocked.GetStatusAsync());
	}

	/// <summary>A record that cannot be read counts as locked; nothing is compared, recorded or stored over it.</summary>
	[TestMethod]
	public async Task Test_10_ReadFailure_LockedAndNotOverwritten()
	{
		MockPinLockoutStore Store = new() { Value = "kept", FailsToRead = true };
		List<Exception> Errors = [];
		using PinLockoutTracker Tracker = CreateTracker(Store, new MockClock(start), (0, false), Errors.Add);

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
		using PinLockoutTracker Tracker = CreateTracker(Store, new MockClock(start), (0, false));

		Assert.AreEqual(PinLockoutStatus.Unreadable, await Tracker.GetStatusAsync());
		Assert.AreEqual("damaged", Store.Value);
		Assert.AreEqual(0, Store.SaveCount);
	}

	/// <summary>A reset after a strong check replaces a record that cannot be read; a normal reset does not.</summary>
	[TestMethod]
	public async Task Test_12_StrongReset_ReplacesUnreadableRecord()
	{
		MockPinLockoutStore Store = new() { Value = "damaged" };
		using PinLockoutTracker Tracker = CreateTracker(Store, new MockClock(start));

		Assert.IsFalse(await Tracker.ResetAsync(false));
		Assert.IsTrue(await Tracker.ResetAsync(true));
		Assert.AreEqual(PinLockoutStatus.NotLocked, await Tracker.GetStatusAsync());
		Assert.IsNotNull(PinLockoutState.Parse(Store.Value, steps.Length));
	}

	/// <summary>A record that cannot be stored is reported, and the lock stays in force in memory.</summary>
	[TestMethod]
	public async Task Test_13_WriteFailure_LockKeptInMemory()
	{
		MockPinLockoutStore Store = new();
		List<Exception> Errors = [];
		using PinLockoutTracker Tracker = CreateTracker(Store, new MockClock(start), null, Errors.Add);

		await Tracker.GetStatusAsync();
		Store.FailsToWrite = true;
		await RecordFailuresAsync(Tracker, 5);

		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await Tracker.GetStatusAsync());
		Assert.IsTrue(Errors.Count >= 5);
		Assert.IsFalse(await Tracker.ResetAsync(true), "A reset that is not stored is not reported as done.");
		Assert.AreEqual(PinLockoutStatus.Until(start.AddHours(1)), await Tracker.GetStatusAsync(), "The lock stays in force in memory.");
	}

	/// <summary>Records a number of wrong PINs.</summary>
	private static async Task RecordFailuresAsync(PinLockoutTracker Tracker, int Count)
	{
		for (int i = 0; i < Count; i++)
			await Tracker.RecordFailureAsync();
	}

	/// <summary>Creates a tracker with the app's lock steps.</summary>
	private static PinLockoutTracker CreateTracker(MockPinLockoutStore Store, MockClock Clock, (long Failures, bool BlockedForever)? Earlier = null,
		Action<Exception>? ReportError = null, Action<TimeSpan>? ReportClockBehind = null)
	{
		Func<Task<(long Failures, bool BlockedForever)>>? EarlierState = Earlier is null
			? null
			: () => Task.FromResult(Earlier.Value);

		return new PinLockoutTracker(new PinLockoutRules(steps), Store, () => Clock.UtcNow, EarlierState, ReportError, ReportClockBehind);
	}
}
