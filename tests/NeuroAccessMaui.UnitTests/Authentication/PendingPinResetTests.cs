using NeuroAccessMaui.Services.Authentication.Policy;
using NeuroAccessMaui.UnitTests.Authentication.Mocks;

namespace NeuroAccessMaui.UnitTests.Authentication;

/// <summary>
/// Checks that a reset of a forgotten PIN clears the lock only after the new PIN is stored, as read back from storage, also when
/// it is the same PIN.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class PendingPinResetTests
{
	private const string oldHash = "old-pin-hash";
	private const string newHash = "new-pin-hash";

	/// <summary>Completing a reset stores the profile, notes that, clears the lock and only then forgets the reset.</summary>
	[TestMethod]
	public async Task Test_01_Complete_StoresProfileBeforeClearingLock()
	{
		MockPinResetSteps Steps = new() { Marker = PendingPinReset.Start(oldHash), CurrentPinHash = newHash, StoredPinHash = oldHash };

		Assert.IsTrue(await PendingPinReset.CompleteAsync(Steps));
		CollectionAssert.AreEqual(
			new[] { "biometrics", "save profile", "write " + PendingPinReset.PinSavedMarker, "clear lock", "remove" },
			Steps.Steps);
		Assert.IsTrue(Steps.IsLockCleared);
		Assert.IsTrue(Steps.IsBiometricsOn);
		Assert.AreEqual(newHash, Steps.StoredPinHash);
		Assert.IsNull(Steps.Marker);
	}

	/// <summary>Choosing the same PIN again still completes the reset, since completion does not depend on the PIN changing.</summary>
	[TestMethod]
	public async Task Test_02_SamePin_StillCompletes()
	{
		string Marker = PendingPinReset.Start(oldHash);

		Assert.IsFalse(PendingPinReset.IsComplete(Marker, oldHash), "The same stored hash alone never looks like a new PIN.");

		MockPinResetSteps Steps = new() { Marker = Marker, CurrentPinHash = oldHash, StoredPinHash = oldHash };
		Assert.IsTrue(await PendingPinReset.CompleteAsync(Steps));
		Assert.IsTrue(Steps.IsLockCleared);
	}

	/// <summary>A profile that cannot be saved leaves the lock and the pending reset in place.</summary>
	[TestMethod]
	public async Task Test_03_ProfileNotSaved_LockKept()
	{
		string Marker = PendingPinReset.Start(oldHash);
		MockPinResetSteps Steps = new() { Marker = Marker, CurrentPinHash = newHash, StoredPinHash = oldHash, FailsToSaveProfile = true };

		await Assert.ThrowsExactlyAsync<IOException>(() => PendingPinReset.CompleteAsync(Steps));
		Assert.IsFalse(Steps.IsLockCleared);
		Assert.AreEqual(Marker, Steps.Marker);
	}

	/// <summary>A reset left before the new PIN is set keeps the lock, also after a restart with the old PIN stored.</summary>
	[TestMethod]
	public async Task Test_04_Abandoned_LockKept()
	{
		MockPinResetSteps Steps = new() { Marker = PendingPinReset.Start(oldHash), CurrentPinHash = oldHash, StoredPinHash = oldHash };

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
		MockPinResetSteps Steps = new() { Marker = PendingPinReset.Start(oldHash), CurrentPinHash = newHash, StoredPinHash = newHash };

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
		MockPinResetSteps Steps = new() { Marker = PendingPinReset.Start(oldHash), CurrentPinHash = newHash, StoredPinHash = oldHash };

		Assert.IsFalse(await PendingPinReset.ApplyIfCompleteAsync(Steps));
		Assert.IsFalse(Steps.IsLockCleared);
		Assert.IsFalse(Steps.IsBiometricsOn);
		Assert.AreEqual(0, Steps.Steps.Count);
	}

	/// <summary>Killed after the mark said the PIN was stored, the next check finishes the reset, also for the same PIN.</summary>
	[TestMethod]
	public async Task Test_07_KilledAfterSavedMark_Finished()
	{
		MockPinResetSteps Steps = new() { Marker = PendingPinReset.PinSavedMarker, CurrentPinHash = oldHash, StoredPinHash = oldHash };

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
			Marker = PendingPinReset.PinSavedMarker,
			CurrentPinHash = newHash,
			StoredPinHash = newHash,
			FailsToClearLock = true
		};

		Assert.IsFalse(await PendingPinReset.ApplyIfCompleteAsync(Steps));
		Assert.AreEqual(PendingPinReset.PinSavedMarker, Steps.Marker);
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

	/// <summary>The mark holds a digest, never the PIN hash itself.</summary>
	[TestMethod]
	public void Test_10_Marker_NeverHoldsTheHash()
	{
		string Marker = PendingPinReset.Start(oldHash);

		Assert.IsFalse(Marker.Contains(oldHash, StringComparison.Ordinal));
		Assert.AreEqual(PendingPinReset.Start(oldHash), Marker);
		Assert.AreNotEqual(PendingPinReset.Start(newHash), Marker);
	}

	/// <summary>A save that returns without storing the new PIN, as when the profile looked saved already, does not complete the
	/// reset: the stored profile is read back, the lock is kept and the mark still says the reset has only started.</summary>
	[TestMethod]
	public async Task Test_11_SaveDoesNotStore_LockKept()
	{
		string Marker = PendingPinReset.Start(oldHash);
		MockPinResetSteps Steps = new() { Marker = Marker, CurrentPinHash = newHash, StoredPinHash = oldHash, SaveDoesNotStore = true };

		await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => PendingPinReset.CompleteAsync(Steps));
		Assert.IsFalse(Steps.IsLockCleared);
		Assert.AreEqual(Marker, Steps.Marker);
		CollectionAssert.DoesNotContain(Steps.Steps, "write " + PendingPinReset.PinSavedMarker);
	}

	/// <summary>A stored profile that cannot be read at a later check keeps the lock.</summary>
	[TestMethod]
	public async Task Test_12_StoredProfileUnreadable_LockKept()
	{
		MockPinResetSteps Steps = new()
		{
			Marker = PendingPinReset.Start(oldHash),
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
		string Marker = PendingPinReset.Start(null);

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
}
