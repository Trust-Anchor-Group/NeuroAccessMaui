using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// The stored record of wrong PINs: a count and a start time for each lock step, as Waher's LoginAuditor keeps them, the
	/// total number of wrong PINs, whether the app is locked for good, and the latest time the app has seen.
	/// </summary>
	/// <remarks>
	/// The record is saved as one text value with a checksum, so it is read back whole after the app restarts, and a damaged
	/// record is recognized instead of being read as fewer wrong PINs.
	/// </remarks>
	public sealed class PinLockoutState
	{
		private const string formatVersion = "1";

		/// <summary>
		/// Creates an empty record.
		/// </summary>
		/// <param name="LevelCount">The number of lock steps.</param>
		public PinLockoutState(int LevelCount)
		{
			this.Levels = new int[LevelCount];
			this.LevelStarts = new DateTime[LevelCount];
			this.ClearLevels();
		}

		/// <summary>
		/// The wrong PINs counted at each lock step.
		/// </summary>
		public int[] Levels { get; }

		/// <summary>
		/// When each lock step's count started, in UTC.
		/// </summary>
		public DateTime[] LevelStarts { get; }

		/// <summary>
		/// If the app is locked for good.
		/// </summary>
		public bool IsBlockedForever { get; set; }

		/// <summary>
		/// Wrong PINs since the PIN was last accepted.
		/// </summary>
		public long Failures { get; set; }

		/// <summary>
		/// The latest time the app has seen, in UTC. Wrong PINs are never recorded at an earlier time.
		/// </summary>
		public DateTime LatestSeen { get; set; } = DateTime.MinValue;

		/// <summary>
		/// If any lock step has counted a wrong PIN.
		/// </summary>
		public bool HasCountedFailures
		{
			get
			{
				foreach (int Level in this.Levels)
				{
					if (Level > 0)
						return true;
				}

				return false;
			}
		}

		/// <summary>
		/// Notes the current time, and gets the time to record events at, which never goes back.
		/// </summary>
		/// <param name="NowUtc">The phone's clock, in UTC.</param>
		/// <returns>The later of the phone's clock and the latest time seen before.</returns>
		public DateTime Observe(DateTime NowUtc)
		{
			if (NowUtc > this.LatestSeen)
				this.LatestSeen = NowUtc;

			return this.LatestSeen;
		}

		/// <summary>
		/// Forgets the wrong PINs after the PIN or a biometric check was accepted. The latest time seen is kept.
		/// </summary>
		/// <param name="ClearsPermanentBlock">If a lock for good is cleared too. Only a reset after a strong fingerprint or face
		/// check does that.</param>
		/// <returns>If the record was cleared. It is not when it is locked for good and <paramref name="ClearsPermanentBlock"/>
		/// is false.</returns>
		public bool Reset(bool ClearsPermanentBlock)
		{
			if (this.IsBlockedForever && !ClearsPermanentBlock)
				return false;

			this.ClearLevels();
			this.Failures = 0;
			this.IsBlockedForever = false;

			return true;
		}

		/// <summary>
		/// Makes a copy, for trying out what more wrong PINs would lead to.
		/// </summary>
		/// <returns>The copy.</returns>
		public PinLockoutState Clone()
		{
			PinLockoutState Copy = new(this.Levels.Length)
			{
				IsBlockedForever = this.IsBlockedForever,
				Failures = this.Failures,
				LatestSeen = this.LatestSeen
			};

			Array.Copy(this.Levels, Copy.Levels, this.Levels.Length);
			Array.Copy(this.LevelStarts, Copy.LevelStarts, this.LevelStarts.Length);

			return Copy;
		}

		/// <summary>
		/// Writes the record as text, for storing.
		/// </summary>
		/// <returns>The text.</returns>
		public string Serialize()
		{
			string[] LevelTexts = new string[this.Levels.Length];

			for (int i = 0; i < this.Levels.Length; i++)
			{
				LevelTexts[i] = this.Levels[i].ToString(CultureInfo.InvariantCulture) + "," +
					this.LevelStarts[i].Ticks.ToString(CultureInfo.InvariantCulture);
			}

			string Body = string.Join("|",
				formatVersion,
				this.LatestSeen.Ticks.ToString(CultureInfo.InvariantCulture),
				this.IsBlockedForever ? "1" : "0",
				this.Failures.ToString(CultureInfo.InvariantCulture),
				string.Join(";", LevelTexts));

			return Body + "|" + Checksum(Body);
		}

		/// <summary>
		/// Reads a record written by <see cref="Serialize"/>.
		/// </summary>
		/// <param name="Text">The text, or null if nothing is stored.</param>
		/// <param name="LevelCount">The number of lock steps the record must have.</param>
		/// <returns>The record, or null if there is none, or it is damaged or cannot be verified.</returns>
		public static PinLockoutState? Parse(string? Text, int LevelCount)
		{
			if (string.IsNullOrEmpty(Text))
				return null;

			int ChecksumStart = Text.LastIndexOf('|');
			if (ChecksumStart < 0 || !string.Equals(Text[(ChecksumStart + 1)..], Checksum(Text[..ChecksumStart]), StringComparison.Ordinal))
				return null;

			string[] Parts = Text[..ChecksumStart].Split('|');
			if (Parts.Length != 5 || Parts[0] != formatVersion)
				return null;

			if (!long.TryParse(Parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long LatestTicks) ||
				!TryReadTicks(LatestTicks, out DateTime Latest) ||
				!long.TryParse(Parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out long Failures) ||
				(Parts[2] != "0" && Parts[2] != "1"))
			{
				return null;
			}

			string[] LevelTexts = Parts[4].Split(';');
			if (LevelTexts.Length != LevelCount)
				return null;

			PinLockoutState State = new(LevelCount)
			{
				IsBlockedForever = Parts[2] == "1",
				Failures = Failures,
				LatestSeen = Latest
			};

			for (int i = 0; i < LevelCount; i++)
			{
				string[] Level = LevelTexts[i].Split(',');

				if (Level.Length != 2 ||
					!int.TryParse(Level[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int Count) ||
					Count < 0 ||
					!long.TryParse(Level[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long StartTicks) ||
					!TryReadTicks(StartTicks, out DateTime Start))
				{
					return null;
				}

				State.Levels[i] = Count;
				State.LevelStarts[i] = Start;
			}

			return State;
		}

		/// <summary>
		/// Computes the checksum that tells a damaged record from a whole one.
		/// </summary>
		/// <param name="Body">The record's text, without the checksum.</param>
		/// <returns>The checksum.</returns>
		private static string Checksum(string Body)
		{
			return Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Body)));
		}

		/// <summary>
		/// Turns stored ticks into a UTC time, if they are in range.
		/// </summary>
		/// <param name="Ticks">The stored ticks.</param>
		/// <param name="Time">The time, or <see cref="DateTime.MinValue"/> when the ticks are out of range.</param>
		/// <returns>If the ticks are in range.</returns>
		private static bool TryReadTicks(long Ticks, out DateTime Time)
		{
			if (Ticks < DateTime.MinValue.Ticks || Ticks > DateTime.MaxValue.Ticks)
			{
				Time = DateTime.MinValue;
				return false;
			}

			Time = new DateTime(Ticks, DateTimeKind.Utc);
			return true;
		}

		/// <summary>
		/// Sets every lock step's count to zero.
		/// </summary>
		private void ClearLevels()
		{
			for (int i = 0; i < this.Levels.Length; i++)
			{
				this.Levels[i] = 0;
				this.LevelStarts[i] = DateTime.MinValue;
			}
		}
	}
}
