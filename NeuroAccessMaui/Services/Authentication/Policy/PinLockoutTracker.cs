using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// Keeps the record of wrong PINs, applies <see cref="PinLockoutRules"/> to it, and stores every change, sealed, so a lock
	/// survives an app restart and a power loss. It fails closed: a record that cannot be read, parsed or verified counts as a
	/// lock.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Only when no record is stored at all, the first time, is one made from the state the app kept before. Only a lock for
	/// good carries over: an update never starts a new timed lock from the old count of wrong PINs, which the version before
	/// only cleared when the PIN was next accepted, so its lock may have ended long ago. A timed lock that the earlier record
	/// still holds stays in force through that record, which the authentication service still consults. A record that is
	/// there but cannot be read is never replaced; the app stays locked until it can be read again, or until a reset after a
	/// strong fingerprint or face check writes a new one.
	/// </para>
	/// <para>
	/// Every record is sealed with a key kept apart from it (<see cref="IPinLockoutSeal"/>), and carries a generation that grows
	/// with every save. A save stores the sealed record in this order: on the disk itself (<see cref="IPinLockoutDurableStore"/>),
	/// where it is before the save goes on; in the app's database, which may reach the disk only later; and then a note in the
	/// secure storage of the profile it protects and its generation. A save counts as stored once the copy on the disk is.
	/// </para>
	/// <para>
	/// Reading checks every copy and uses the valid one with the highest generation. A copy that is behind, missing or damaged
	/// is then written again, so a database that lost its last writes neither locks anyone nor gives wrong PINs back.
	/// <list type="bullet">
	/// <item>The copy used must be at least as new as the note. An older one is an older record written back, and counts as
	/// unreadable. Every copy is written before the note, so a lost write never leaves every copy behind it.</item>
	/// <item>A damaged database copy counts as unreadable unless a valid copy on the disk is used instead. A damaged slot on
	/// the disk counts as empty, since a write cut short by a power loss leaves one, and the other slot still holds the record
	/// stored before.</item>
	/// <item>When no copy is left, the record counts as removed, and so as unreadable, if the note says a sealed record
	/// protected the profile that is stored now. Without a note, as after a fresh install or an update from a version without
	/// the record, or with a note for no profile or another one, as after the app is installed again on an iPhone, where the
	/// secure storage outlives the app, it counts as never made, and the app starts unlocked, apart from a lock for good the
	/// earlier state carries over.</item>
	/// <item>A record from before records were sealed is read only while nothing sealed was ever stored, no note and no key, and
	/// is sealed at once. After that, an unsealed record counts as damaged.</item>
	/// </list>
	/// </para>
	/// <para>
	/// A PIN is compared only after the attempt is stored on the disk as open (<see cref="BeginAttemptAsync"/>). A wrong PIN then
	/// counts it, and an accepted PIN takes it back. A record read back with an attempt still open counts it as a wrong PIN, so
	/// ending the app or cutting the power before the result is stored cannot take a wrong PIN back, and nobody sees the result
	/// of a PIN that is not on the disk yet. When the attempt cannot be stored, the PIN is not compared, and the app counts as
	/// locked until a record is stored again.
	/// </para>
	/// <para>
	/// A record that cannot be stored is reported, and the lock stays in force in memory.
	/// </para>
	/// </remarks>
	public sealed class PinLockoutTracker : IDisposable
	{
		/// <summary>
		/// How far the latest time seen must have moved on since it was last stored before it is stored on its own.
		/// </summary>
		private static readonly TimeSpan clockSaveStep = TimeSpan.FromMinutes(1);

		/// <summary>
		/// How far the phone's clock must be behind the latest time seen before it is reported.
		/// </summary>
		private static readonly TimeSpan clockBehindReportLimit = TimeSpan.FromDays(1);

		/// <summary>
		/// The start of the note of the last sealed record. The id of the profile it protected follows, or nothing, and then
		/// the record's generation.
		/// </summary>
		private const string notePrefix = "sealed:";

		/// <summary>
		/// Comes before the generation in the note of the last sealed record.
		/// </summary>
		private const char noteGenerationSeparator = '|';

		private readonly PinLockoutRules rules;
		private readonly IPinLockoutStore store;
		private readonly IPinLockoutDurableStore durable;
		private readonly IPinLockoutSeal seal;
		private readonly Func<DateTime> utcNow;
		private readonly Func<Task<(long Failures, bool BlockedForever)>>? earlierState;
		private readonly Action<Exception>? reportError;
		private readonly Action<TimeSpan>? reportClockBehind;

		/// <summary>
		/// Lets one call at a time read or change the record.
		/// </summary>
		/// <remarks>
		/// The authentication service does not dispose the tracker: the semaphore never creates a wait handle, and a check still
		/// running at shutdown must be able to release it.
		/// </remarks>
		private readonly SemaphoreSlim sync = new(1, 1);

		private PinLockoutState? state;
		private DateTime lastSavedSeen = DateTime.MinValue;
		private string? note;
		private long notedGeneration;
		private bool isNoteLoaded;
		private string? profileId;

		/// <summary>
		/// The slot on the disk that holds the newest valid record, or -1 when none does. The next save writes the other one.
		/// </summary>
		private int newestSlot = -1;

		/// <summary>
		/// If an attempt could not be stored on the disk before its PIN would have been compared. Until a record is stored on the
		/// disk again, the app counts as locked, so nobody is told a PIN was wrong when it was never compared.
		/// </summary>
		private bool attemptNotStored;

		/// <summary>
		/// Creates the tracker.
		/// </summary>
		/// <param name="Rules">The lock rules.</param>
		/// <param name="Store">Where the app's database keeps a copy of the record.</param>
		/// <param name="Durable">Where the copy of the record that is on the disk before a save goes on is kept.</param>
		/// <param name="Seal">Where the key of the record's seal, and the note of the last sealed record, are kept.</param>
		/// <param name="UtcNow">Gets the phone's clock, in UTC.</param>
		/// <param name="EarlierState">Gets the wrong PINs and the lock for good the app kept before this record existed, or
		/// null if there is nothing to carry over. Only the lock for good carries over.</param>
		/// <param name="ReportError">Reports a record that cannot be read or stored, a copy that is behind, missing or damaged,
		/// or a check that was cut short, or null.</param>
		/// <param name="ReportClockBehind">Reports how far the phone's clock is behind the latest time seen, when it is more
		/// than a day, or null.</param>
		public PinLockoutTracker(PinLockoutRules Rules, IPinLockoutStore Store, IPinLockoutDurableStore Durable, IPinLockoutSeal Seal,
			Func<DateTime> UtcNow, Func<Task<(long Failures, bool BlockedForever)>>? EarlierState = null,
			Action<Exception>? ReportError = null, Action<TimeSpan>? ReportClockBehind = null)
		{
			this.rules = Rules;
			this.store = Store;
			this.durable = Durable;
			this.seal = Seal;
			this.utcNow = UtcNow;
			this.earlierState = EarlierState;
			this.reportError = ReportError;
			this.reportClockBehind = ReportClockBehind;
		}

		/// <summary>
		/// Gets whether the app is locked now.
		/// </summary>
		/// <returns>The status. <see cref="PinLockoutStatus.Unreadable"/> when the record cannot be read, or an attempt could
		/// not be stored and no record has been stored since.</returns>
		public async Task<PinLockoutStatus> GetStatusAsync()
		{
			await this.sync.WaitAsync();
			try
			{
				PinLockoutState? State = await this.LoadAsync();
				if (State is null)
					return PinLockoutStatus.Unreadable;

				DateTime Now = this.utcNow();
				await this.ObserveAsync(State, Now);

				PinLockoutStatus Status = this.rules.GetStatus(State, Now);

				return this.attemptNotStored && !Status.IsBlockedForever ? PinLockoutStatus.Unreadable : Status;
			}
			finally
			{
				this.sync.Release();
			}
		}

		/// <summary>
		/// Stores, on the disk, that a PIN is about to be compared. Call it right before the comparison, and after it either
		/// <see cref="RecordFailureAsync"/> for a wrong PIN, or <see cref="EndAcceptedAttemptAsync"/> and then a reset for an
		/// accepted one. Until then, the attempt does not count; a record read back with it still open, after the app was ended or the
		/// phone lost power, counts it as a wrong PIN.
		/// </summary>
		/// <returns>If the attempt is stored on the disk. When it is not, as when the record cannot be read or stored, or the
		/// record says the app is locked, the PIN must not be compared.</returns>
		public async Task<bool> BeginAttemptAsync()
		{
			await this.sync.WaitAsync();
			try
			{
				PinLockoutState? State = await this.LoadAsync();
				if (State is null)
					return false;

				DateTime Now = this.utcNow();
				if (this.rules.GetStatus(State, Now).IsLocked)
					return false;

				this.ReportIfClockBehind(State, Now);
				State.Observe(Now);
				State.HasPendingAttempt = true;

				if (await this.TrySaveAsync(State))
					return true;

				State.HasPendingAttempt = false;
				this.attemptNotStored = true;

				return false;
			}
			finally
			{
				this.sync.Release();
			}
		}

		/// <summary>
		/// Records a wrong PIN, which also closes the attempt <see cref="BeginAttemptAsync"/> opened, and stores the record.
		/// </summary>
		/// <returns>The status after the wrong PIN. <see cref="PinLockoutStatus.Unreadable"/> when the record cannot be read,
		/// and then nothing is recorded or stored.</returns>
		public async Task<PinLockoutStatus> RecordFailureAsync()
		{
			await this.sync.WaitAsync();
			try
			{
				PinLockoutState? State = await this.LoadAsync();
				if (State is null)
					return PinLockoutStatus.Unreadable;

				DateTime Now = this.utcNow();
				this.ReportIfClockBehind(State, Now);
				this.rules.RecordFailure(State, Now);
				State.HasPendingAttempt = false;
				await this.TrySaveAsync(State);

				return this.rules.GetStatus(State, Now);
			}
			finally
			{
				this.sync.Release();
			}
		}

		/// <summary>
		/// Takes back the attempt <see cref="BeginAttemptAsync"/> opened, as soon as its PIN was accepted and before the reset
		/// that follows. It never counts the attempt.
		/// </summary>
		/// <returns>A task that completes when the record is stored, or found to have no open attempt.</returns>
		public async Task EndAcceptedAttemptAsync()
		{
			await this.sync.WaitAsync();
			try
			{
				PinLockoutState? State = this.state;
				if (State is null || !State.HasPendingAttempt)
					return;

				State.HasPendingAttempt = false;
				await this.TrySaveAsync(State);
			}
			finally
			{
				this.sync.Release();
			}
		}

		/// <summary>
		/// Describes what more wrong PINs lead to if the user keeps trying now.
		/// </summary>
		/// <returns>The outlook. It says the app is locked when the record cannot be read, or an attempt could not be stored.</returns>
		public async Task<PinAttemptOutlook> DescribeAsync()
		{
			await this.sync.WaitAsync();
			try
			{
				PinLockoutState? State = await this.LoadAsync();
				if (State is null || this.attemptNotStored)
					return new PinAttemptOutlook(true, 0, null);

				return this.rules.Describe(State, this.utcNow());
			}
			finally
			{
				this.sync.Release();
			}
		}

		/// <summary>
		/// Forgets the wrong PINs after the PIN or a strong check was accepted, and stores the record. The latest time seen is set
		/// to the phone's clock, since the user has just shown they are there: a clock that once jumped ahead then no longer
		/// makes later locks last until that time. Wrong PINs are only counted from now on, so this cannot shorten a lock.
		/// </summary>
		/// <param name="ClearsPermanentBlock">If a lock for good is cleared too, and a record that cannot be read is replaced.
		/// Only a reset after a strong fingerprint or face check does that.</param>
		/// <param name="ResetId">The id of the reset of a forgotten PIN that clears the record, noted in it so the reset clears
		/// it only once, or null.</param>
		/// <returns>If the record was cleared and stored. It is not when it is locked for good, or cannot be read, and
		/// <paramref name="ClearsPermanentBlock"/> is false. When the cleared record cannot be stored, the lock stays in force,
		/// also in memory.</returns>
		public async Task<bool> ResetAsync(bool ClearsPermanentBlock, string? ResetId = null)
		{
			await this.sync.WaitAsync();
			try
			{
				PinLockoutState? State = await this.LoadAsync();
				PinLockoutState? Before = State?.Clone();

				if (State is null)
				{
					if (!ClearsPermanentBlock)
						return false;

					State = this.rules.CreateState();
				}

				DateTime Now = this.utcNow();
				State.Observe(Now);

				if (!State.Reset(ClearsPermanentBlock))
					return false;

				State.LatestSeen = Now;

				if (ResetId is not null)
					State.LastResetId = ResetId;

				if (await this.TrySaveAsync(State))
				{
					this.state = State;
					return true;
				}

				this.state = Before;
				return false;
			}
			finally
			{
				this.sync.Release();
			}
		}

		/// <summary>
		/// Gets if a reset of a forgotten PIN has cleared the record already.
		/// </summary>
		/// <param name="ResetId">The id of the reset.</param>
		/// <returns>If the record notes that reset as the one that last cleared it. A record that cannot be read gives
		/// false.</returns>
		public async Task<bool> HasAppliedResetAsync(string ResetId)
		{
			await this.sync.WaitAsync();
			try
			{
				PinLockoutState? State = await this.LoadAsync();

				return State is not null && string.Equals(State.LastResetId, ResetId, StringComparison.Ordinal);
			}
			finally
			{
				this.sync.Release();
			}
		}

		/// <summary>
		/// Locks the app for good, for example when the app's earlier record says so.
		/// </summary>
		/// <returns>A task that completes when the record is stored, or found unreadable.</returns>
		public async Task BlockForeverAsync()
		{
			await this.sync.WaitAsync();
			try
			{
				PinLockoutState? State = await this.LoadAsync();
				if (State is null)
					return;

				State.IsBlockedForever = true;
				await this.TrySaveAsync(State);
			}
			finally
			{
				this.sync.Release();
			}
		}

		/// <summary>
		/// Reads the record once, from every copy. Makes it from the app's earlier state only when no record was ever stored for
		/// the profile stored now.
		/// </summary>
		/// <returns>The record, or null when it cannot be read, parsed or verified, is older than the note, or was removed.</returns>
		private async Task<PinLockoutState?> LoadAsync()
		{
			if (this.state is not null)
				return this.state;

			string? Text;
			string?[] Slots;
			byte[]? Key;
			string? Note;

			try
			{
				Text = await this.store.LoadAsync();
				Slots = await this.durable.LoadAsync();
				Key = await this.seal.LoadKeyAsync();
				Note = await this.seal.LoadNoteAsync();
			}
			catch (Exception Ex)
			{
				this.reportError?.Invoke(Ex);
				return null;
			}

			this.SetNote(Note);

			return await this.OpenCopiesAsync(Text, Slots, Key, Note);
		}

		/// <summary>
		/// Chooses the record from its copies: the valid one with the highest generation, which must be at least as new as the
		/// note. Copies that are behind, missing or damaged are written again, and an attempt left open is counted.
		/// </summary>
		/// <param name="Text">The database copy, or null if there is none.</param>
		/// <param name="Slots">The slots of the copy on the disk.</param>
		/// <param name="Key">The key of the seal, or null if none has been made.</param>
		/// <param name="Note">The note of the last sealed record, or null if there is none.</param>
		/// <returns>The record, or null when it cannot be used.</returns>
		private async Task<PinLockoutState?> OpenCopiesAsync(string? Text, string?[] Slots, byte[]? Key, string? Note)
		{
			PinLockoutState? FromDatabase = Key is null ? null : PinLockoutState.Parse(Text, this.rules.LevelCount, Key);
			PinLockoutState? FromDisk = this.ReadNewestSlot(Slots, Key);
			bool WasUnsealed = false;

			// A record from before records were sealed is read only while nothing sealed was ever stored: no note, and no key.
			if (FromDatabase is null && Note is null && Key is null)
			{
				FromDatabase = PinLockoutState.ParseUnsealed(Text, this.rules.LevelCount);
				WasUnsealed = FromDatabase is not null;
			}

			if (Text is not null && FromDatabase is null)
			{
				this.reportError?.Invoke(new InvalidDataException("The database copy of the record of wrong PINs is damaged or its seal does not match."));

				if (FromDisk is null)
					return null;
			}

			PinLockoutState? Newest = FromDisk is not null && (FromDatabase is null || FromDisk.Generation >= FromDatabase.Generation)
				? FromDisk
				: FromDatabase;

			if (Newest is null)
				return await this.OpenMissingAsync(Note);

			if (Newest.Generation < this.notedGeneration)
			{
				this.reportError?.Invoke(new InvalidDataException("Every copy of the record of wrong PINs is older than the last one stored."));
				return null;
			}

			bool IsCopyBehind = FromDatabase is null || FromDisk is null ||
				FromDatabase.Generation != Newest.Generation || FromDisk.Generation != Newest.Generation;

			if (IsCopyBehind && !WasUnsealed)
				this.reportError?.Invoke(new InvalidDataException("A copy of the record of wrong PINs is missing, damaged or behind. It is written again."));

			bool WasAttemptOpen = Newest.HasPendingAttempt;

			if (WasAttemptOpen)
			{
				this.rules.RecordFailure(Newest, Newest.LatestSeen);
				Newest.HasPendingAttempt = false;
				this.reportError?.Invoke(new InvalidDataException("A PIN check was cut short before its result was stored. It counts as a wrong PIN."));
			}

			this.state = Newest;
			this.lastSavedSeen = Newest.LatestSeen;

			if (WasUnsealed || IsCopyBehind || WasAttemptOpen)
				await this.TrySaveAsync(Newest);

			return Newest;
		}

		/// <summary>
		/// Reads the slots of the copy on the disk, and notes which one holds the newest valid record. A slot that is damaged, as
		/// after a write cut short, or sealed with a key that is gone, counts as empty.
		/// </summary>
		/// <param name="Slots">The slots.</param>
		/// <param name="Key">The key of the seal, or null if none has been made.</param>
		/// <returns>The newest valid record on the disk, or null if there is none.</returns>
		private PinLockoutState? ReadNewestSlot(string?[] Slots, byte[]? Key)
		{
			PinLockoutState? Newest = null;
			this.newestSlot = -1;

			for (int i = 0; i < Slots.Length; i++)
			{
				if (Slots[i] is null)
					continue;

				PinLockoutState? Slot = Key is null ? null : PinLockoutState.Parse(Slots[i], this.rules.LevelCount, Key);
				if (Slot is null)
				{
					this.reportError?.Invoke(new InvalidDataException("A slot of the copy of the record of wrong PINs on the disk is damaged or its seal does not match, so it counts as empty."));
					continue;
				}

				if (Newest is null || Slot.Generation > Newest.Generation)
				{
					Newest = Slot;
					this.newestSlot = i;
				}
			}

			return Newest;
		}

		/// <summary>
		/// Decides what no copy of the record means: removed, when the note says a sealed record protected the profile stored
		/// now, and otherwise never made.
		/// </summary>
		/// <param name="Note">The note of the last sealed record, or null if there is none.</param>
		/// <returns>A new record made from the app's earlier state, or null when the record was removed or something needed
		/// cannot be read.</returns>
		private async Task<PinLockoutState?> OpenMissingAsync(string? Note)
		{
			bool ProtectedThisProfile;

			try
			{
				ProtectedThisProfile = await this.IsNotedForStoredProfileAsync(Note);
			}
			catch (Exception Ex)
			{
				this.reportError?.Invoke(Ex);
				return null;
			}

			if (ProtectedThisProfile)
			{
				this.reportError?.Invoke(new InvalidDataException("Every copy of the record of wrong PINs has been removed."));
				return null;
			}

			return await this.CreateFromEarlierStateAsync();
		}

		/// <summary>
		/// Gets if the note says the last sealed record protected the profile that is stored now.
		/// </summary>
		/// <param name="Note">The note of the last sealed record, or null if none was stored.</param>
		/// <returns>If it did. The stored profile that cannot be read throws.</returns>
		private async Task<bool> IsNotedForStoredProfileAsync(string? Note)
		{
			string? ProtectedProfile = GetNotedProfile(Note);
			if (string.IsNullOrEmpty(ProtectedProfile))
				return false;

			string? Profile = await this.seal.GetProfileIdAsync();

			return string.Equals(Profile, ProtectedProfile, StringComparison.Ordinal);
		}

		/// <summary>
		/// Makes the first record, and stores it. Of the app's earlier state, only a lock for good carries over; the earlier
		/// count of wrong PINs never starts a new timed lock.
		/// </summary>
		/// <returns>The record, or null when the earlier state cannot be read.</returns>
		private async Task<PinLockoutState?> CreateFromEarlierStateAsync()
		{
			PinLockoutState Created = this.rules.CreateState();

			if (this.earlierState is not null)
			{
				(long Failures, bool BlockedForever) Earlier;

				try
				{
					Earlier = await this.earlierState();
				}
				catch (Exception Ex)
				{
					this.reportError?.Invoke(Ex);
					return null;
				}

				if (Earlier.BlockedForever)
					Created.IsBlockedForever = true;
			}

			this.state = Created;
			await this.TrySaveAsync(Created);

			return Created;
		}

		/// <summary>
		/// Notes the phone's clock, and stores the latest time seen once it has moved on a minute since it was last stored.
		/// </summary>
		/// <param name="State">The record.</param>
		/// <param name="Now">The phone's clock, in UTC.</param>
		/// <returns>A task that completes when the time is noted, and stored if needed.</returns>
		private async Task ObserveAsync(PinLockoutState State, DateTime Now)
		{
			this.ReportIfClockBehind(State, Now);
			State.Observe(Now);

			if (State.LatestSeen - this.lastSavedSeen >= clockSaveStep)
				await this.TrySaveAsync(State);
		}

		/// <summary>
		/// Reports a phone clock that is more than a day behind the latest time seen, which makes later locks last longer.
		/// </summary>
		/// <param name="State">The record.</param>
		/// <param name="Now">The phone's clock, in UTC.</param>
		private void ReportIfClockBehind(PinLockoutState State, DateTime Now)
		{
			TimeSpan Behind = State.LatestSeen - Now;

			if (Behind > clockBehindReportLimit)
				this.reportClockBehind?.Invoke(Behind);
		}

		/// <summary>
		/// Stores the record, sealed, with the next generation: first on the disk, in the slot that does not hold the newest
		/// record, then in the database, and then notes which profile it protects and that generation. A failure is reported,
		/// and the record stays in force in memory.
		/// </summary>
		/// <param name="State">The record.</param>
		/// <returns>If the record is stored on the disk. A database copy that cannot be stored is reported, and does not change
		/// that, since the copy on the disk is newer and is read first.</returns>
		private async Task<bool> TrySaveAsync(PinLockoutState State)
		{
			// Without the note, the generation it holds is not known, so it is not overwritten with one that may be lower.
			bool IsNoteKnown = await this.TryLoadNoteAsync();
			string Sealed;

			try
			{
				byte[] Key = await this.seal.GetOrCreateKeyAsync();
				State.Generation = Math.Max(State.Generation, this.notedGeneration) + 1;
				Sealed = State.Serialize(Key);

				int Slot = (this.newestSlot + 1) % this.durable.SlotCount;
				await this.durable.SaveAsync(Slot, Sealed);

				this.newestSlot = Slot;
				this.lastSavedSeen = State.LatestSeen;
				this.attemptNotStored = false;
			}
			catch (Exception Ex)
			{
				this.reportError?.Invoke(Ex);
				return false;
			}

			try
			{
				await this.store.SaveAsync(Sealed);
			}
			catch (Exception Ex)
			{
				this.reportError?.Invoke(Ex);
			}

			if (IsNoteKnown)
				await this.TryNoteSealedAsync(State.Generation);

			return true;
		}

		/// <summary>
		/// Reads the note of the last sealed record, if it has not been read yet. A failure is reported.
		/// </summary>
		/// <returns>If the note is known.</returns>
		private async Task<bool> TryLoadNoteAsync()
		{
			if (this.isNoteLoaded)
				return true;

			try
			{
				this.SetNote(await this.seal.LoadNoteAsync());
				return true;
			}
			catch (Exception Ex)
			{
				this.reportError?.Invoke(Ex);
				return false;
			}
		}

		/// <summary>
		/// Notes that a sealed record is stored, which profile it protects, and its generation. A failure is reported; the
		/// record itself is stored, and is read again as long as its generation is not below the one noted before.
		/// </summary>
		/// <param name="Generation">The stored record's generation.</param>
		/// <returns>A task that completes when the note is stored.</returns>
		private async Task TryNoteSealedAsync(long Generation)
		{
			try
			{
				// The stored profile does not change while the app runs, once there is one, so it is read only until then.
				this.profileId ??= await this.seal.GetProfileIdAsync();

				string Note = notePrefix + (this.profileId ?? string.Empty) + noteGenerationSeparator +
					Generation.ToString(CultureInfo.InvariantCulture);

				await this.seal.SaveNoteAsync(Note);
				this.SetNote(Note);
			}
			catch (Exception Ex)
			{
				this.reportError?.Invoke(Ex);
			}
		}

		/// <summary>
		/// Keeps the note of the last sealed record in memory, with the generation it holds.
		/// </summary>
		/// <param name="Note">The note, or null when no sealed record was stored.</param>
		private void SetNote(string? Note)
		{
			this.note = Note;
			this.notedGeneration = GetNotedGeneration(Note);
			this.isNoteLoaded = true;
		}

		/// <summary>
		/// Releases the semaphore. Call it only when no call to the tracker is running.
		/// </summary>
		public void Dispose()
		{
			this.sync.Dispose();
		}

		/// <summary>
		/// Gets the profile a note says the last sealed record protected.
		/// </summary>
		/// <param name="Note">The note, or null.</param>
		/// <returns>The profile's id, an empty string when it protected no profile, or null when there is no readable note.</returns>
		private static string? GetNotedProfile(string? Note)
		{
			if (Note is null || !Note.StartsWith(notePrefix, StringComparison.Ordinal))
				return null;

			string Rest = Note[notePrefix.Length..];
			int Split = Rest.LastIndexOf(noteGenerationSeparator);

			return Split < 0 ? Rest : Rest[..Split];
		}

		/// <summary>
		/// Gets the generation a note says the last sealed record had.
		/// </summary>
		/// <param name="Note">The note, or null.</param>
		/// <returns>The generation, or zero when the note holds none.</returns>
		private static long GetNotedGeneration(string? Note)
		{
			if (Note is null || !Note.StartsWith(notePrefix, StringComparison.Ordinal))
				return 0;

			int Split = Note.LastIndexOf(noteGenerationSeparator);
			if (Split < notePrefix.Length ||
				!long.TryParse(Note[(Split + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out long Generation))
			{
				return 0;
			}

			return Generation;
		}
	}
}
