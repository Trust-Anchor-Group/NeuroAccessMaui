using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// Keeps the record of wrong PINs, applies <see cref="PinLockoutRules"/> to it, and stores every change, so a lock survives
	/// an app restart. It fails closed: a record that cannot be read, parsed or verified counts as a lock.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Only when no record is stored at all, the first time, is one made from the state the app kept before: the count of
	/// wrong PINs is replayed at the current time, which can only make a lock start later, and a lock for good is kept. A
	/// record that is there but cannot be read is never replaced; the app stays locked until it can be read again, or until a
	/// reset after a strong fingerprint or face check writes a new one.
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

		private readonly PinLockoutRules rules;
		private readonly IPinLockoutStore store;
		private readonly Func<DateTime> utcNow;
		private readonly Func<Task<(long Failures, bool BlockedForever)>>? earlierState;
		private readonly Action<Exception>? reportError;
		private readonly Action<TimeSpan>? reportClockBehind;
		private readonly SemaphoreSlim sync = new(1, 1);
		private PinLockoutState? state;
		private DateTime lastSavedSeen = DateTime.MinValue;

		/// <summary>
		/// Creates the tracker.
		/// </summary>
		/// <param name="Rules">The lock rules.</param>
		/// <param name="Store">Where the record is kept.</param>
		/// <param name="UtcNow">Gets the phone's clock, in UTC.</param>
		/// <param name="EarlierState">Gets the wrong PINs and the lock for good the app kept before this record existed, or
		/// null if there is nothing to carry over.</param>
		/// <param name="ReportError">Reports a record that cannot be read or stored, or null.</param>
		/// <param name="ReportClockBehind">Reports how far the phone's clock is behind the latest time seen, when it is more
		/// than a day, or null.</param>
		public PinLockoutTracker(PinLockoutRules Rules, IPinLockoutStore Store, Func<DateTime> UtcNow,
			Func<Task<(long Failures, bool BlockedForever)>>? EarlierState = null, Action<Exception>? ReportError = null,
			Action<TimeSpan>? ReportClockBehind = null)
		{
			this.rules = Rules;
			this.store = Store;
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
		/// Forgets the wrong PINs after the PIN or a strong check was accepted, and stores the record.
		/// </summary>
		/// <param name="ClearsPermanentBlock">If a lock for good is cleared too, and a record that cannot be read is replaced.
		/// Only a reset after a strong fingerprint or face check does that.</param>
		/// <returns>If the record was cleared and stored. It is not when it is locked for good, or cannot be read, and
		/// <paramref name="ClearsPermanentBlock"/> is false. When the cleared record cannot be stored, the lock stays in force,
		/// also in memory.</returns>
		public async Task<bool> ResetAsync(bool ClearsPermanentBlock)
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

				State.Observe(this.utcNow());

				if (!State.Reset(ClearsPermanentBlock))
					return false;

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

		/// <inheritdoc/>
		public void Dispose()
		{
			this.sync.Dispose();
		}

		/// <summary>
		/// Reads the record once. Makes it from the app's earlier state only when no record is stored at all.
		/// </summary>
		/// <returns>The record, or null when it cannot be read, parsed or verified.</returns>
		private async Task<PinLockoutState?> LoadAsync()
		{
			if (this.state is not null)
				return this.state;

			string? Text;

			try
			{
				Text = await this.store.LoadAsync();
			}
			catch (Exception Ex)
			{
				this.reportError?.Invoke(Ex);
				return null;
			}

			if (Text is null)
				return await this.CreateFromEarlierStateAsync();

			PinLockoutState? Stored = PinLockoutState.Parse(Text, this.rules.LevelCount);
			if (Stored is null)
			{
				this.reportError?.Invoke(new InvalidDataException("The stored record of wrong PINs is damaged."));
				return null;
			}

			this.state = Stored;
			this.lastSavedSeen = Stored.LatestSeen;

			return Stored;
		}

		/// <summary>
		/// Makes the first record from the app's earlier state, and stores it.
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

				DateTime Now = this.utcNow();
				long Replay = Math.Min(Math.Max(0, Earlier.Failures), this.rules.FailuresUntilForever);

				for (long i = 0; i < Replay; i++)
					this.rules.RecordFailure(Created, Now);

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
		/// Stores the record. A failure is reported, and the record stays in force in memory.
		/// </summary>
		/// <param name="State">The record.</param>
		/// <returns>If the record was stored.</returns>
		private async Task<bool> TrySaveAsync(PinLockoutState State)
		{
			try
			{
				await this.store.SaveAsync(State.Serialize());
				this.lastSavedSeen = State.LatestSeen;
				return true;
			}
			catch (Exception Ex)
			{
				this.reportError?.Invoke(Ex);
				return false;
			}
		}
	}
}
