using System;
using System.Collections.Generic;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// The rules that lock the app after wrong PINs. They count and lock exactly as Waher's LoginAuditor does, which the app has
	/// always used, except that time never runs backwards for them.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Each step allows a number of wrong PINs within a period. The steps nest like the digits of a counter: when a step's count
	/// is full, the next wrong PIN starts it again at one, with a new start time, and adds one to the next step. When the first
	/// steps' counts are full, the app is locked until the period of the last full step has passed since that step's count
	/// started. When every step's count is full, the app is locked for good. With the app's steps (5 per hour, 2 per day,
	/// 2 per week):
	/// </para>
	/// <list type="bullet">
	/// <item>the 5th wrong PIN locks the app until an hour after the 1st;</item>
	/// <item>the 10th locks it until a day after the 1st;</item>
	/// <item>the 15th locks it until an hour after the 11th;</item>
	/// <item>the 20th locks it for good. The last step's period is never used as a lock.</item>
	/// </list>
	/// <para>
	/// A timed lock only starts if its period has not passed already. Counts are only cleared when a PIN or a strong biometric
	/// check is accepted, never a weak one, so the lock for good comes after 20 wrong PINs however far apart they are.
	/// </para>
	/// <para>
	/// All times are in UTC. LoginAuditor stored the times of wrong PINs in UTC but compared them with the local time, so its
	/// locks were shorter than meant east of UTC (no hour's lock at all in Sweden) and longer west of it. Here the locks last
	/// exactly the step's period everywhere: longer than before east of UTC. West of UTC the authentication service also asks
	/// LoginAuditor, which it still keeps up to date, and honours the later of the two ends, so no lock ends earlier than it
	/// did before.
	/// </para>
	/// <para>
	/// The clock: wrong PINs are recorded at the latest time the app has seen (<see cref="PinLockoutState.Observe"/>), so
	/// setting the clock back cannot date them earlier. A lock's end is a fixed point in time, compared with the clock as it is,
	/// so setting the clock back only makes a lock last longer. Setting the clock forward can end a timed lock early, which only
	/// a trusted time source could prevent; it cannot end the lock for good.
	/// </para>
	/// </remarks>
	public sealed class PinLockoutRules
	{
		private readonly (int Attempts, TimeSpan Period)[] steps;

		/// <summary>
		/// Creates the rules.
		/// </summary>
		/// <param name="Steps">The lock steps, in order: how many wrong PINs each allows, and within what period.</param>
		public PinLockoutRules(IReadOnlyList<(int Attempts, TimeSpan Period)> Steps)
		{
			if (Steps.Count == 0)
				throw new ArgumentException("At least one lock step is needed.", nameof(Steps));

			this.steps = new (int Attempts, TimeSpan Period)[Steps.Count];
			int Product = 1;

			for (int i = 0; i < Steps.Count; i++)
			{
				if (Steps[i].Attempts <= 0)
					throw new ArgumentException("Every lock step must allow at least one wrong PIN.", nameof(Steps));

				this.steps[i] = Steps[i];
				Product = checked(Product * Steps[i].Attempts);
			}

			this.FailuresUntilForever = Product;
		}

		/// <summary>
		/// The number of lock steps.
		/// </summary>
		public int LevelCount => this.steps.Length;

		/// <summary>
		/// The number of wrong PINs, without one accepted in between, that locks the app for good.
		/// </summary>
		public int FailuresUntilForever { get; }

		/// <summary>
		/// Creates an empty record of wrong PINs for these rules.
		/// </summary>
		/// <returns>The record.</returns>
		public PinLockoutState CreateState()
		{
			return new PinLockoutState(this.steps.Length);
		}

		/// <summary>
		/// Records a wrong PIN, as LoginAuditor's ProcessLoginFailure does, at a time that never goes back.
		/// </summary>
		/// <param name="State">The record.</param>
		/// <param name="NowUtc">The phone's clock, in UTC.</param>
		public void RecordFailure(PinLockoutState State, DateTime NowUtc)
		{
			DateTime Time = State.Observe(NowUtc);

			if (State.IsBlockedForever)
				return;

			int[] Levels = State.Levels;
			DateTime[] Starts = State.LevelStarts;

			State.Failures++;

			if (!State.HasCountedFailures)
			{
				for (int i = 0; i < Levels.Length; i++)
				{
					Levels[i] = 1;
					Starts[i] = Time;
				}
			}
			else
			{
				int i = 0;

				while (true)
				{
					if (Levels[i] < this.steps[i].Attempts)
					{
						Levels[i]++;
						break;
					}

					Levels[i] = 1;
					Starts[i] = Time;
					i++;

					if (i >= Levels.Length)
					{
						State.IsBlockedForever = true;
						return;
					}
				}
			}

			if (this.CountFullLevels(State) >= Levels.Length)
				State.IsBlockedForever = true;
		}

		/// <summary>
		/// Gets whether the app is locked, as LoginAuditor's GetEarliestLoginOpportunity decides.
		/// </summary>
		/// <param name="State">The record.</param>
		/// <param name="NowUtc">The phone's clock, in UTC.</param>
		/// <returns>The status.</returns>
		public PinLockoutStatus GetStatus(PinLockoutState State, DateTime NowUtc)
		{
			if (State.IsBlockedForever)
				return PinLockoutStatus.Forever;

			int Full = this.CountFullLevels(State);

			if (Full == 0)
				return PinLockoutStatus.NotLocked;

			if (Full >= this.steps.Length)
				return PinLockoutStatus.Forever;

			DateTime End = AddSafely(State.LevelStarts[Full - 1], this.steps[Full - 1].Period);

			return NowUtc < End ? PinLockoutStatus.Until(End) : PinLockoutStatus.NotLocked;
		}

		/// <summary>
		/// Describes what more wrong PINs lead to if the user keeps trying now, by trying them out on a copy of the record.
		/// </summary>
		/// <param name="State">The record.</param>
		/// <param name="NowUtc">The phone's clock, in UTC.</param>
		/// <returns>The outlook.</returns>
		public PinAttemptOutlook Describe(PinLockoutState State, DateTime NowUtc)
		{
			PinLockoutStatus Status = this.GetStatus(State, NowUtc);
			if (Status.IsLocked)
				return new PinAttemptOutlook(true, 0, Status.LockedUntil);

			PinLockoutState Trial = State.Clone();

			for (int Tries = 1; Tries <= this.FailuresUntilForever; Tries++)
			{
				this.RecordFailure(Trial, NowUtc);
				Status = this.GetStatus(Trial, NowUtc);

				if (Status.IsLocked)
					return new PinAttemptOutlook(false, Tries, Status.LockedUntil);
			}

			// The counts always end in a lock for good within this many wrong PINs.
			return new PinAttemptOutlook(false, 0, null);
		}

		/// <summary>
		/// Counts the lock steps, from the first, whose counts are full.
		/// </summary>
		/// <param name="State">The record.</param>
		/// <returns>The number of full steps, from the first.</returns>
		private int CountFullLevels(PinLockoutState State)
		{
			int i = 0;

			while (i < State.Levels.Length && i < this.steps.Length && State.Levels[i] >= this.steps[i].Attempts)
				i++;

			return i;
		}

		/// <summary>
		/// Adds a period to a time, stopping at the latest time there is.
		/// </summary>
		/// <param name="Time">The time.</param>
		/// <param name="Period">The period.</param>
		/// <returns>The time plus the period, or <see cref="DateTime.MaxValue"/>.</returns>
		private static DateTime AddSafely(DateTime Time, TimeSpan Period)
		{
			return DateTime.MaxValue - Time <= Period ? DateTime.MaxValue : Time + Period;
		}
	}
}
