using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// The stored record of wrong PINs: a count and a start time for each lock step, as Waher's LoginAuditor keeps them, the
	/// total number of wrong PINs, whether the app is locked for good, the latest time the app has seen, the reset of a
	/// forgotten PIN that last cleared it, and whether a PIN was being checked when it was stored.
	/// </summary>
	/// <remarks>
	/// The record is saved as one text value sealed with an HMAC (see <see cref="RecordSeal"/>), so it is read back whole after
	/// the app restarts, and a record that was damaged or changed outside the app is recognized instead of being read as fewer
	/// wrong PINs. Records from before the seal carry an unkeyed checksum; <see cref="ParseUnsealed"/> reads them, once.
	/// </remarks>
	public sealed class PinLockoutState
	{
		private const string formatVersion = "2";
		private const string unsealedFormatVersion = "1";
		private const int maxResetIdLength = 64;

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
		/// The id of the reset of a forgotten PIN that last cleared the record, or null if none has. It lets a reset clear the
		/// record only once, see <see cref="PendingPinReset"/>.
		/// </summary>
		public string? LastResetId { get; set; }

		/// <summary>
		/// How many times the record has been stored. Each sealed record carries it, and the phone's secure storage keeps the
		/// latest one, so an older sealed record written back over a newer one is recognized.
		/// </summary>
		public long Generation { get; set; }

		/// <summary>
		/// If a PIN was about to be compared when the record was stored, and its result has not been stored since. A record read
		/// back with an attempt still open belongs to a check that was cut short, as when the app was ended or the phone lost
		/// power, and the attempt counts as a wrong PIN. While the check runs, the attempt does not count.
		/// </summary>
		public bool HasPendingAttempt { get; set; }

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
		/// Forgets the wrong PINs, and an open attempt, after the PIN or a biometric check was accepted. The latest time seen and
		/// the last reset are kept.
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
			this.HasPendingAttempt = false;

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
				LatestSeen = this.LatestSeen,
				LastResetId = this.LastResetId,
				Generation = this.Generation,
				HasPendingAttempt = this.HasPendingAttempt
			};

			Array.Copy(this.Levels, Copy.Levels, this.Levels.Length);
			Array.Copy(this.LevelStarts, Copy.LevelStarts, this.LevelStarts.Length);

			return Copy;
		}

		/// <summary>
		/// Writes the record as sealed text, for storing.
		/// </summary>
		/// <param name="Key">The key of the seal.</param>
		/// <returns>The text.</returns>
		public string Serialize(byte[] Key)
		{
			string Body = string.Join("|",
				formatVersion,
				this.LatestSeen.Ticks.ToString(CultureInfo.InvariantCulture),
				this.IsBlockedForever ? "1" : "0",
				this.Failures.ToString(CultureInfo.InvariantCulture),
				this.SerializeLevels(),
				IsValidResetId(this.LastResetId) ? this.LastResetId : string.Empty,
				this.Generation.ToString(CultureInfo.InvariantCulture),
				this.HasPendingAttempt ? "1" : "0");

			return RecordSeal.Seal(Body, Key);
		}

		/// <summary>
		/// Reads a record written by <see cref="Serialize"/>. A sealed record from before records carried a generation reads as
		/// generation zero, and one from before they noted an open attempt reads as having none.
		/// </summary>
		/// <param name="Text">The text, or null if nothing is stored.</param>
		/// <param name="LevelCount">The number of lock steps the record must have.</param>
		/// <param name="Key">The key of the seal.</param>
		/// <returns>The record, or null if there is none, or it is damaged or its seal does not match.</returns>
		public static PinLockoutState? Parse(string? Text, int LevelCount, byte[] Key)
		{
			string? Body = RecordSeal.Open(Text, Key);
			if (Body is null)
				return null;

			string[] Parts = Body.Split('|');
			if (Parts.Length < 6 || Parts.Length > 8 || Parts[0] != formatVersion)
				return null;

			string ResetId = Parts[5];
			if (ResetId.Length > 0 && !IsValidResetId(ResetId))
				return null;

			long Generation = 0;
			if (Parts.Length >= 7 &&
				(!long.TryParse(Parts[6], NumberStyles.None, CultureInfo.InvariantCulture, out Generation) || Generation < 0))
			{
				return null;
			}

			if (Parts.Length == 8 && Parts[7] != "0" && Parts[7] != "1")
				return null;

			PinLockoutState? State = ParseFields(Parts, LevelCount);
			if (State is null)
				return null;

			if (ResetId.Length > 0)
				State.LastResetId = ResetId;

			State.Generation = Generation;
			State.HasPendingAttempt = Parts.Length == 8 && Parts[7] == "1";
			return State;
		}

		/// <summary>
		/// Reads a record stored before records were sealed, with an unkeyed checksum. The tracker only reads one while no sealed
		/// record has ever been stored, and seals it at once.
		/// </summary>
		/// <param name="Text">The text, or null if nothing is stored.</param>
		/// <param name="LevelCount">The number of lock steps the record must have.</param>
		/// <returns>The record, or null if there is none, or it is damaged.</returns>
		public static PinLockoutState? ParseUnsealed(string? Text, int LevelCount)
		{
			if (string.IsNullOrEmpty(Text))
				return null;

			int ChecksumStart = Text.LastIndexOf('|');
			if (ChecksumStart < 0 ||
				!string.Equals(Text[(ChecksumStart + 1)..], UnkeyedChecksum(Text[..ChecksumStart]), StringComparison.Ordinal))
			{
				return null;
			}

			string[] Parts = Text[..ChecksumStart].Split('|');
			if (Parts.Length != 5 || Parts[0] != unsealedFormatVersion)
				return null;

			return ParseFields(Parts, LevelCount);
		}

		/// <summary>
		/// Gets if a text can be stored as the id of a reset: ASCII letters and digits only, and not too long.
		/// </summary>
		/// <param name="ResetId">The id, or null.</param>
		/// <returns>If it can be stored.</returns>
		public static bool IsValidResetId([NotNullWhen(true)] string? ResetId)
		{
			if (string.IsNullOrEmpty(ResetId) || ResetId.Length > maxResetIdLength)
				return false;

			foreach (char Character in ResetId)
			{
				if (!char.IsAsciiLetterOrDigit(Character))
					return false;
			}

			return true;
		}

		/// <summary>
		/// Writes the lock steps' counts and start times.
		/// </summary>
		/// <returns>The text.</returns>
		private string SerializeLevels()
		{
			string[] LevelTexts = new string[this.Levels.Length];

			for (int i = 0; i < this.Levels.Length; i++)
			{
				LevelTexts[i] = this.Levels[i].ToString(CultureInfo.InvariantCulture) + "," +
					this.LevelStarts[i].Ticks.ToString(CultureInfo.InvariantCulture);
			}

			return string.Join(";", LevelTexts);
		}

		/// <summary>
		/// Reads the fields both formats share: the latest time seen, the lock for good, the wrong PINs and the lock steps.
		/// </summary>
		/// <param name="Parts">The record's fields, the format version first.</param>
		/// <param name="LevelCount">The number of lock steps the record must have.</param>
		/// <returns>The record, or null if a field is damaged.</returns>
		private static PinLockoutState? ParseFields(string[] Parts, int LevelCount)
		{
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
		/// Computes the unkeyed checksum of a record stored before records were sealed.
		/// </summary>
		/// <param name="Body">The record's text, without the checksum.</param>
		/// <returns>The checksum.</returns>
		private static string UnkeyedChecksum(string Body)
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
