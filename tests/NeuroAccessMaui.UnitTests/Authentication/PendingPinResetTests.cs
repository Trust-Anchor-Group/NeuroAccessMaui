using NeuroAccessMaui.Services.Authentication.Policy;
using NeuroAccessMaui.UnitTests.Authentication.Mocks;

namespace NeuroAccessMaui.UnitTests.Authentication;

/// <summary>
/// Checks that a reset of a forgotten PIN clears the lock only after the new PIN is stored, as read back from storage, also when
/// it is the same PIN, and that it clears the lock only once.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class PendingPinResetTests
{
	private const string oldHash = "old-pin-hash";
	private const string newHash = "new-pin-hash";
	private const string resetId = "0123456789ABCDEF";

	/// <summary>Completing a reset stores the profile, notes that, clears the lock and only then forgets the reset.</summary>
	[TestMethod]
	public async Task Test_01_Complete_StoresProfileBeforeClearingLock()
	{
		MockPinResetSteps Steps = new() { Marker = PendingPinReset.Start(resetId, oldHash), CurrentPinHash = newHash, StoredPinHash = oldHash };

		Assert.IsTrue(await PendingPinReset.CompleteAsync(Steps));
		CollectionAssert.AreEqual(
			new[] { "biometrics", "save profile", "write " + PendingPinReset.Saved(resetId), "clear earlier lock", "clear lock", "remove" },
			Steps.Steps);
		Assert.IsTrue(Steps.IsLockCleared);
		Assert.IsTrue(Steps.IsBiometricsOn);
		Assert.AreEqual(newHash, Steps.StoredPinHash);
		Assert.AreEqual(resetId, Steps.AppliedResetId, "The lock record notes the reset that cleared it.");
		Assert.IsNull(Steps.Marker);
	}

	/// <summary>Choosing the same PIN again still completes the reset, since completion does not depend on the PIN changing.</summary>
	[TestMethod]
	public async Task Test_02_SamePin_StillCompletes()
	{
		string Marker = PendingPinReset.Start(resetId, oldHash);

		Assert.IsFalse(PendingPinReset.IsComplete(Marker, oldHash), "The same stored hash alone never looks like a new PIN.");

		MockPinResetSteps Steps = new() { Marker = Marker, CurrentPinHash = oldHash, StoredPinHash = oldHash };
		Assert.IsTrue(await PendingPinReset.CompleteAsync(Steps));
		Assert.IsTrue(Steps.IsLockCleared);
	}

	/// <summary>A profile that cannot be saved leaves the lock and the pending reset in place.</summary>
	[TestMethod]
	public async Task Test_03_ProfileNotSaved_LockKept()
	{
		string Marker = PendingPinReset.Start(resetId, oldHash);
		MockPinResetSteps Steps = new() { Marker = Marker, CurrentPinHash = newHash, StoredPinHash = oldHash, FailsToSaveProfile = true };

		await Assert.ThrowsExactlyAsync<IOException>(() => PendingPinReset.CompleteAsync(Steps));
		Assert.IsFalse(Steps.IsLockCleared);
		Assert.AreEqual(Marker, Steps.Marker);
	}

	/// <summary>A reset left before the new PIN is set keeps the lock, also after a restart with the old PIN stored.</summary>
	[TestMethod]
	public async Task Test_04_Abandoned_LockKept()
	{
		MockPinResetSteps Steps = new() { Marker = PendingPinReset.Start(resetId, oldHash), CurrentPinHash = oldHash, StoredPinHash = oldHash };

		Assert.IsFalse(await PendingPinReset.ApplyIfCompleteAsync(Steps));
		Assert.IsFalse(Steps.IsLockCleared);
		Assert.IsFalse(Steps.IsBiometricsOn);
		Assert.IsNotNull(Steps.Marker);
	}

	/// <summary>Killed after the new PIN was stored but before the lock was cleared, the next check finishes the reset by the
	/// digest, and turns biometric unlock on there too.</summary>
	[TestMethod]
	public async Task Test_05_KilledAfterSave_FinishedByDigest()
	{
		MockPinResetSteps Steps = new() { Marker = PendingPinReset.Start(resetId, oldHash), CurrentPinHash = newHash, StoredPinHash = newHash };

		Assert.IsTrue(await PendingPinReset.ApplyIfCompleteAsync(Steps));
		Assert.IsTrue(Steps.IsLockCleared);
		Assert.IsTrue(Steps.IsBiometricsOn);
		Assert.IsNull(Steps.Marker);
	}

	/// <summary>A new PIN that is only in memory, while the stored profile still holds the old one, never clears the lock, whatever
	/// the profile's unsaved-changes flag says.</summary>
	[TestMethod]
	public async Task Test_06_NewPinOnlyInMemory_LockKept()
	{
		MockPinResetSteps Steps = new() { Marker = PendingPinReset.Start(resetId, oldHash), CurrentPinHash = newHash, StoredPinHash = oldHash };

		Assert.IsFalse(await PendingPinReset.ApplyIfCompleteAsync(Steps));
		Assert.IsFalse(Steps.IsLockCleared);
		Assert.IsFalse(Steps.IsBiometricsOn);
		Assert.AreEqual(0, Steps.Steps.Count);
	}

	/// <summary>Killed after the mark said the PIN was stored, the next check finishes the reset, also for the same PIN.</summary>
	[TestMethod]
	public async Task Test_07_KilledAfterSavedMark_Finished()
	{
		MockPinResetSteps Steps = new() { Marker = PendingPinReset.Saved(resetId), CurrentPinHash = oldHash, StoredPinHash = oldHash };

		Assert.IsTrue(await PendingPinReset.ApplyIfCompleteAsync(Steps));
		Assert.IsTrue(Steps.IsLockCleared);
		Assert.IsTrue(Steps.IsBiometricsOn);
	}

	/// <summary>A cleared lock that cannot be stored keeps the mark, so the next check tries again.</summary>
	[TestMethod]
	public async Task Test_08_ClearNotStored_MarkKept()
	{
		MockPinResetSteps Steps = new()
		{
			Marker = PendingPinReset.Saved(resetId),
			CurrentPinHash = newHash,
			StoredPinHash = newHash,
			FailsToClearLock = true
		};

		Assert.IsFalse(await PendingPinReset.ApplyIfCompleteAsync(Steps));
		Assert.AreEqual(PendingPinReset.Saved(resetId), Steps.Marker);
	}

	/// <summary>Without a pending reset, nothing happens.</summary>
	[TestMethod]
	public async Task Test_09_NoReset_NothingHappens()
	{
		MockPinResetSteps Steps = new() { CurrentPinHash = newHash, StoredPinHash = newHash };

		Assert.IsFalse(await PendingPinReset.CompleteAsync(Steps));
		Assert.IsFalse(await PendingPinReset.ApplyIfCompleteAsync(Steps));
		Assert.AreEqual(0, Steps.Steps.Count);
	}

	/// <summary>The mark holds the reset's id and a digest, never the PIN hash itself.</summary>
	[TestMethod]
	public void Test_10_Marker_NeverHoldsTheHash()
	{
		string Marker = PendingPinReset.Start(resetId, oldHash);

		Assert.IsFalse(Marker.Contains(oldHash, StringComparison.Ordinal));
		Assert.IsTrue(Marker.Contains(resetId, StringComparison.Ordinal));
		Assert.AreEqual(PendingPinReset.Start(resetId, oldHash), Marker);
		Assert.AreNotEqual(PendingPinReset.Start(resetId, newHash), Marker);
	}

	/// <summary>A save that returns without storing the new PIN, as when the profile looked saved already, does not complete the
	/// reset: the stored profile is read back, the lock is kept and the mark still says the reset has only started.</summary>
	[TestMethod]
	public async Task Test_11_SaveDoesNotStore_LockKept()
	{
		string Marker = PendingPinReset.Start(resetId, oldHash);
		MockPinResetSteps Steps = new() { Marker = Marker, CurrentPinHash = newHash, StoredPinHash = oldHash, SaveDoesNotStore = true };

		await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => PendingPinReset.CompleteAsync(Steps));
		Assert.IsFalse(Steps.IsLockCleared);
		Assert.AreEqual(Marker, Steps.Marker);
		CollectionAssert.DoesNotContain(Steps.Steps, "write " + PendingPinReset.Saved(resetId));
	}

	/// <summary>A stored profile that cannot be read at a later check keeps the lock.</summary>
	[TestMethod]
	public async Task Test_12_StoredProfileUnreadable_LockKept()
	{
		MockPinResetSteps Steps = new()
		{
			Marker = PendingPinReset.Start(resetId, oldHash),
			CurrentPinHash = newHash,
			StoredPinHash = newHash,
			FailsToReadStoredProfile = true
		};

		await Assert.ThrowsExactlyAsync<IOException>(() => PendingPinReset.ApplyIfCompleteAsync(Steps));
		Assert.IsFalse(Steps.IsLockCleared);
		Assert.IsNotNull(Steps.Marker);
	}

	/// <summary>A reset started without a stored PIN, after a strong check, completes only once a new PIN is stored.</summary>
	[TestMethod]
	public async Task Test_13_StartedWithoutPin_CompletesOnceStored()
	{
		string Marker = PendingPinReset.Start(resetId, null);

		Assert.IsFalse(PendingPinReset.IsComplete(Marker, null));
		Assert.IsFalse(PendingPinReset.IsComplete(Marker, string.Empty));
		Assert.IsTrue(PendingPinReset.IsComplete(Marker, newHash));

		MockPinResetSteps Steps = new() { Marker = Marker, CurrentPinHash = newHash, StoredPinHash = null };
		Assert.IsFalse(await PendingPinReset.ApplyIfCompleteAsync(Steps));
		Assert.IsFalse(Steps.IsLockCleared);

		Steps.StoredPinHash = newHash;
		Assert.IsTrue(await PendingPinReset.ApplyIfCompleteAsync(Steps));
		Assert.IsTrue(Steps.IsLockCleared);
		Assert.IsTrue(Steps.IsBiometricsOn);
	}

	/// <summary>A "saved" mark that keeps failing to be removed clears the lock once: later checks see in the lock record that the
	/// reset was applied, and neither clear the lock again nor turn biometric unlock back on.</summary>
	[TestMethod]
	public async Task Test_14_MarkNotRemovable_ClearsLockOnlyOnce()
	{
		MockPinResetSteps Steps = new()
		{
			Marker = PendingPinReset.Saved(resetId),
			CurrentPinHash = newHash,
			StoredPinHash = newHash,
			FailsToRemoveMarker = true
		};

		await Assert.ThrowsExactlyAsync<IOException>(() => PendingPinReset.ApplyIfCompleteAsync(Steps));
		Assert.AreEqual(1, Steps.ClearCount);

		for (int i = 0; i < 3; i++)
			await Assert.ThrowsExactlyAsync<IOException>(() => PendingPinReset.ApplyIfCompleteAsync(Steps));

		Assert.AreEqual(1, Steps.ClearCount, "The lock is cleared only once, so later guesses are not freed from it.");
		Assert.AreEqual(1, Steps.Steps.Count(Step => Step == "biometrics"));
	}

	/// <summary>Completing a reset that the lock record notes as applied already only removes the mark.</summary>
	[TestMethod]
	public async Task Test_15_AlreadyApplied_OnlyRemovesMark()
	{
		MockPinResetSteps Steps = new()
		{
			Marker = PendingPinReset.Saved(resetId),
			CurrentPinHash = newHash,
			StoredPinHash = newHash,
			AppliedResetId = resetId
		};

		Assert.IsTrue(await PendingPinReset.CompleteAsync(Steps));
		CollectionAssert.AreEqual(new[] { "remove" }, Steps.Steps);
		Assert.AreEqual(0, Steps.ClearCount);
	}

	/// <summary>A new reset gets a new id, so an earlier reset noted in the lock record does not stop it.</summary>
	[TestMethod]
	public async Task Test_16_NewReset_NewId_ClearsAgain()
	{
		string NewId = PendingPinReset.NewResetId();

		Assert.AreNotEqual(PendingPinReset.NewResetId(), NewId);
		Assert.IsTrue(PinLockoutState.IsValidResetId(NewId));

		MockPinResetSteps Steps = new()
		{
			Marker = PendingPinReset.Start(NewId, oldHash),
			CurrentPinHash = newHash,
			StoredPinHash = oldHash,
			AppliedResetId = resetId
		};

		Assert.IsTrue(await PendingPinReset.CompleteAsync(Steps));
		Assert.AreEqual(1, Steps.ClearCount);
		Assert.AreEqual(NewId, Steps.AppliedResetId);
	}

	/// <summary>Marks that are damaged, or carry an id that cannot be stored, are not read as a pending reset.</summary>
	[TestMethod]
	public void Test_17_DamagedMarks_NotPending()
	{
		Assert.IsFalse(PendingPinReset.IsComplete("saved", newHash));
		Assert.IsFalse(PendingPinReset.IsComplete("saved:", newHash));
		Assert.IsFalse(PendingPinReset.IsComplete("saved:a|b", newHash));
		Assert.IsFalse(PendingPinReset.IsComplete("started:" + PendingPinReset.Digest(oldHash), newHash));
		Assert.IsFalse(PendingPinReset.IsComplete("other", newHash));
	}

	/// <summary>Clearing the lock only half applied, killed or failing after the earlier lock records were touched but before the
	/// app's own record noted the reset: the mark stays, the reset is not noted, and the next check runs the whole clear again,
	/// earlier records first, so the new PIN is never locked again by them.</summary>
	[TestMethod]
	public async Task Test_18_ClearHalfApplied_MarkKeptAndWholeClearRetried()
	{
		MockPinResetSteps Steps = new()
		{
			Marker = PendingPinReset.Saved(resetId),
			CurrentPinHash = newHash,
			StoredPinHash = newHash,
			FailsToClearEarlierLockOnce = true
		};

		await Assert.ThrowsExactlyAsync<IOException>(() => PendingPinReset.ApplyIfCompleteAsync(Steps));
		Assert.AreEqual(PendingPinReset.Saved(resetId), Steps.Marker, "The mark stays, so the clear is tried again.");
		Assert.IsNull(Steps.AppliedResetId, "The app's own record does not note a reset that is not fully applied.");
		Assert.AreEqual(0, Steps.ClearCount);

		Steps.Steps.Clear();
		Assert.IsTrue(await PendingPinReset.ApplyIfCompleteAsync(Steps));
		CollectionAssert.AreEqual(new[] { "biometrics", "save profile", "clear earlier lock", "clear lock", "remove" }, Steps.Steps);
		Assert.IsTrue(Steps.IsEarlierLockCleared);
		Assert.AreEqual(resetId, Steps.AppliedResetId);
		Assert.IsNull(Steps.Marker);
	}

	/// <summary>The app's own record notes the reset only after the earlier lock records were cleared.</summary>
	[TestMethod]
	public async Task Test_19_EarlierRecordsClearedBeforeResetIsNoted()
	{
		MockPinResetSteps Steps = new() { Marker = PendingPinReset.Start(resetId, oldHash), CurrentPinHash = newHash, StoredPinHash = oldHash };

		Assert.IsTrue(await PendingPinReset.CompleteAsync(Steps));

		int Earlier = Steps.Steps.IndexOf("clear earlier lock");
		int Own = Steps.Steps.IndexOf("clear lock");

		Assert.IsTrue(Earlier >= 0 && Own > Earlier);
	}
}
