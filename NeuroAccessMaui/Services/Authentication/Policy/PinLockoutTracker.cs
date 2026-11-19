using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// Keeps the record of wrong PINs, applies <see cref="PinLockoutRules"/> to it, and stores every change, sealed, so a lock
	/// survives an app restart. It fails closed: a record that cannot be read, parsed or verified counts as a lock.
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
	/// with every save. The secure storage keeps a note of the last sealed record: the profile it protects and its generation.
	/// <list type="bullet">
	/// <item>A record from before records were sealed is read only while nothing sealed was ever stored, no note and no key, and
	/// is sealed at once. After that, an unsealed record counts as damaged.</item>
	/// <item>The record goes to the app's database first and the note to the secure storage after, so a database write that
	/// had not reached the disk when the phone lost power or crashed can leave the record a few saves behind the note. Up to
	/// <see cref="lostWriteTolerance"/> saves behind, the record is read and the gap is reported. Further behind, it is an
	/// older record written back, and counts as unreadable.</item>
	/// <item>A missing record counts as removed, and so as unreadable, only when the note says a sealed record protected the
	/// profile that is stored now, and more saves were noted than a lost write can explain. Without a note, as after a fresh
	/// install or an update from a version without the record, or with a note for no profile or another one, as after the app
	/// is installed again on an iPhone, where the secure storage outlives the app, it counts as never made, and the app starts
	/// unlocked, apart from a lock for good the earlier state carries over.</item>
	/// </list>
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

		/// <summary>
		/// How many saves the stored record may be behind the note in the secure storage and still be read, and how many saves
		/// may be noted for a record that is missing before it counts as removed rather than lost.
		/// </summary>
		/// <remarks>
		/// The record is written to the app's database, and flushed, before the note is written to the secure storage. A flush
		/// hands the data to the phone's file system, which may keep it in memory for some seconds before it reaches the disk,
		/// so a phone that loses power or crashes can lose the last saves of the record while the note survives. The record is
		/// saved at most once a minute on its own, once per wrong PIN, and once when a PIN is accepted, and five wrong PINs lock
		/// the app, so the saves of the last half minute, which is what may be lost, stay well below 16. An older record written
		/// back on purpose is still caught once it is further behind.
		/// </remarks>
		private const long lostWriteTolerance = 16;

		private readonly PinLockoutRules rules;
		private readonly IPinLockoutStore store;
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
		/// Creates the tracker.
		/// </summary>
		/// <param name="Rules">The lock rules.</param>
		/// <param name="Store">Where the record is kept.</param>
		/// <param name="Seal">Where the key of the record's seal, and the note of the last sealed record, are kept.</param>
		/// <param name="UtcNow">Gets the phone's clock, in UTC.</param>
		/// <param name="EarlierState">Gets the wrong PINs and the lock for good the app kept before this record existed, or
		/// null if there is nothing to carry over. Only the lock for good carries over.</param>
		/// <param name="ReportError">Reports a record that cannot be read or stored, a gap left by lost writes, or null.</param>
		/// <param name="ReportClockBehind">Reports how far the phone's clock is behind the latest time seen, when it is more
		/// than a day, or null.</param>
		public PinLockoutTracker(PinLockoutRules Rules, IPinLockoutStore Store, IPinLockoutSeal Seal, Func<DateTime> UtcNow,
			Func<Task<(long Failures, bool BlockedForever)>>? EarlierState = null, Action<Exception>? ReportError = null,
			Action<TimeSpan>? ReportClockBehind = null)
		{
			this.rules = Rules;
			this.store = Store;
			this.seal = Seal;
			this.utcNow = UtcNow;
			this.earlierState = EarlierState;
			this.reportError = ReportError;
			this.reportClockBehind = ReportClockBehind;
		}

		/// <summary>
		/// Gets whether the app is locked now.
		/// </summary>
		/// <returns>The status. <see cref="PinLockoutStatus.Unreadable"/> when the record cannot be read.</returns>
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

				return this.rules.GetStatus(State, Now);
			}
			finally
			{
				this.sync.Release();
			}
		}

		/// <summary>
		/// Records a wrong PIN and stores the record.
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
				await this.TrySaveAsync(State);

				return this.rules.GetStatus(State, Now);
			}
			finally
			{
				this.sync.Release();
			}
		}

		/// <summary>
		/// Describes what more wrong PINs lead to if the user keeps trying now.
		/// </summary>
		/// <returns>The outlook. It says the app is locked when the record cannot be read.</returns>
		public async Task<PinAttemptOutlook> DescribeAsync()
		{
			await this.sync.WaitAsync();
			try
			{
				PinLockoutState? State = await this.LoadAsync();
				if (State is null)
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
		/// Reads the record once. Makes it from the app's earlier state only when no record was ever stored for the profile
		/// stored now.
		/// </summary>
		/// <returns>The record, or null when it cannot be read, parsed or verified, or was removed.</returns>
		private async Task<PinLockoutState?> LoadAsync()
		{
			if (this.state is not null)
				return this.state;

			string? Text;
			byte[]? Key;
			string? Note;

			try
			{
				Text = await this.store.LoadAsync();
				Key = await this.seal.LoadKeyAsync();
				Note = await this.seal.LoadNoteAsync();
			}
			catch (Exception Ex)
			{
				this.reportError?.Invoke(Ex);
				return null;
			}

			this.SetNote(Note);

			if (Text is null)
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
					if (this.notedGeneration > lostWriteTolerance)
					{
						this.reportError?.Invoke(new InvalidDataException("The stored record of wrong PINs has been removed."));
						return null;
					}

					// So few saves were noted that all of them may have been lost, as when the phone lost power right after the
					// record was first made.
					this.reportError?.Invoke(new InvalidDataException("The stored record of wrong PINs is missing after only " +
						this.notedGeneration.ToString(CultureInfo.InvariantCulture) + " saves, so they were probably lost. A new record is made."));
				}

				return await this.CreateFromEarlierStateAsync();
			}

			PinLockoutState? Stored = Key is null ? null : PinLockoutState.Parse(Text, this.rules.LevelCount, Key);
			bool WasUnsealed = false;

			// A record from before records were sealed is read only while nothing sealed was ever stored: no note, and no key.
			if (Stored is null && Note is null && Key is null)
			{
				Stored = PinLockoutState.ParseUnsealed(Text, this.rules.LevelCount);
				WasUnsealed = Stored is not null;
			}

			if (Stored is null)
			{
				this.reportError?.Invoke(new InvalidDataException("The stored record of wrong PINs is damaged or its seal does not match."));
				return null;
			}

			if (!WasUnsealed && Stored.Generation < this.notedGeneration)
			{
				long Behind = this.notedGeneration - Stored.Generation;

				if (Behind > lostWriteTolerance)
				{
					this.reportError?.Invoke(new InvalidDataException("The stored record of wrong PINs is older than the last one stored."));
					return null;
				}

				// The last saves of the record did not reach the disk, as when the phone lost power. The record is read as it is.
				this.reportError?.Invoke(new InvalidDataException("The stored record of wrong PINs is " +
					Behind.ToString(CultureInfo.InvariantCulture) + " saves behind the last one noted, so they were probably lost."));
			}

			this.state = Stored;
			this.lastSavedSeen = Stored.LatestSeen;

			if (WasUnsealed)
				await this.TrySaveAsync(Stored);

			return Stored;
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
		/// Stores the record, sealed, with the next generation, and then notes which profile it protects and that generation. A
		/// failure is reported, and the record stays in force in memory.
		/// </summary>
		/// <param name="State">The record.</param>
		/// <returns>If the record was stored.</returns>
		private async Task<bool> TrySaveAsync(PinLockoutState State)
		{
			// Without the note, the generation it holds is not known, so it is not overwritten with one that may be lower.
			bool IsNoteKnown = await this.TryLoadNoteAsync();

			try
			{
				byte[] Key = await this.seal.GetOrCreateKeyAsync();
				State.Generation = Math.Max(State.Generation, this.notedGeneration) + 1;
				await this.store.SaveAsync(State.Serialize(Key));
				this.lastSavedSeen = State.LatestSeen;
			}
			catch (Exception Ex)
			{
				this.reportError?.Invoke(Ex);
				return false;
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
