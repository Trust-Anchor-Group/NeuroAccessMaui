using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// The rules for a reset of a forgotten PIN that waits for the new PIN. A strong fingerprint or face check starts it; the
	/// lock is cleared, and biometric unlock turned on, only once the new PIN is stored.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The reset is marked in storage when it starts, with a new id for the reset and a digest of the PIN hash at that time,
	/// never the PIN or its hash. The step that defines the new PIN completes it, whatever the new PIN is, also the same as
	/// before: biometric unlock is turned on, the profile is saved, the stored profile is read back to check that it holds the
	/// new PIN, the mark says so, the lock is cleared, and last the mark is removed.
	/// </para>
	/// <para>
	/// Whether the new PIN is stored is decided only from what is stored: the stored profile read back, or the mark written after
	/// that check. An unsaved change in memory never counts. If the app is left or killed before the profile is stored, the old
	/// PIN, its lock and the unlock method stay as they were. If it is killed after, a later check finishes the reset, and turns
	/// biometric unlock on there too.
	/// </para>
	/// <para>
	/// The lock record notes the id of the reset that cleared it. A reset whose id is noted there is never applied again, so a
	/// mark that cannot be removed clears the lock once, not at every later check.
	/// </para>
	/// </remarks>
	public static class PendingPinReset
	{
		private const string startedPrefix = "started:";
		private const string savedPrefix = "saved:";

		/// <summary>
		/// Gets a new id for a reset.
		/// </summary>
		/// <returns>The id: letters and digits only.</returns>
		public static string NewResetId()
		{
			return Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
		}

		/// <summary>
		/// Gets the mark of a reset that has just started.
		/// </summary>
		/// <param name="ResetId">The reset's id, from <see cref="NewResetId"/>.</param>
		/// <param name="PinHash">The PIN hash now, or null if there is none.</param>
		/// <returns>The mark.</returns>
		public static string Start(string ResetId, string? PinHash)
		{
			return startedPrefix + ResetId + ":" + Digest(PinHash);
		}

		/// <summary>
		/// Gets the mark of a reset whose new PIN has been stored.
		/// </summary>
		/// <param name="ResetId">The reset's id.</param>
		/// <returns>The mark.</returns>
		public static string Saved(string ResetId)
		{
			return savedPrefix + ResetId;
		}

		/// <summary>
		/// Gets a digest of a PIN hash, to tell when a new PIN has replaced it without storing the hash again.
		/// </summary>
		/// <param name="PinHash">The PIN hash, or null if there is none.</param>
		/// <returns>The digest.</returns>
		public static string Digest(string? PinHash)
		{
			return Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(PinHash ?? string.Empty)));
		}

		/// <summary>
		/// Gets if a pending reset's new PIN is stored, so its lock may be cleared.
		/// </summary>
		/// <param name="Marker">The stored mark, or null if no reset is pending.</param>
		/// <param name="StoredPinHash">The PIN hash of the profile as stored, read back.</param>
		/// <returns>If the new PIN is stored.</returns>
		public static bool IsComplete(string? Marker, string? StoredPinHash)
		{
			if (!TryRead(Marker, out bool IsSaved, out _, out string StartDigest))
				return false;

			if (IsSaved)
				return true;

			if (string.IsNullOrEmpty(StoredPinHash))
				return false;

			return !string.Equals(StartDigest, Digest(StoredPinHash), StringComparison.Ordinal);
		}

		/// <summary>
		/// Completes a pending reset right after the new PIN is set, whatever its value.
		/// </summary>
		/// <param name="Steps">The steps.</param>
		/// <returns>If a pending reset was completed. A step that fails throws, and the lock is then not cleared.</returns>
		public static async Task<bool> CompleteAsync(IPinResetSteps Steps)
		{
			string? Marker = await Steps.ReadMarkerAsync();
			if (!TryRead(Marker, out bool IsSaved, out string ResetId, out _))
				return false;

			if (!IsSaved)
			{
				await StoreNewPinAsync(Steps);
				await Steps.WriteMarkerAsync(Saved(ResetId));
			}

			return await FinishAsync(Steps, ResetId);
		}

		/// <summary>
		/// Finishes a reset at a later check, such as after a restart, if its new PIN is stored and its lock is not cleared yet.
		/// </summary>
		/// <param name="Steps">The steps.</param>
		/// <returns>If a pending reset was finished now. A step that fails throws, and the lock is then not cleared.</returns>
		public static async Task<bool> ApplyIfCompleteAsync(IPinResetSteps Steps)
		{
			string? Marker = await Steps.ReadMarkerAsync();
			if (!TryRead(Marker, out _, out string ResetId, out _))
				return false;

			// The lock record says this reset cleared it already, so only the mark is left to remove.
			if (await Steps.IsResetAppliedAsync(ResetId))
			{
				await Steps.RemoveMarkerAsync();
				return false;
			}

			if (!IsComplete(Marker, await Steps.ReadStoredPinHashAsync()))
				return false;

			await StoreNewPinAsync(Steps);

			return await FinishAsync(Steps, ResetId);
		}

		/// <summary>
		/// Turns biometric unlock on, saves the profile, and reads it back to check that the PIN in memory is the stored one.
		/// </summary>
		/// <param name="Steps">The steps.</param>
		/// <returns>A task that completes when the new PIN is stored. It throws when it is not.</returns>
		private static async Task StoreNewPinAsync(IPinResetSteps Steps)
		{
			Steps.TurnOnBiometrics();
			await Steps.SaveProfileAsync();

			string? Stored = await Steps.ReadStoredPinHashAsync();
			if (string.IsNullOrEmpty(Stored) || !string.Equals(Stored, Steps.CurrentPinHash, StringComparison.Ordinal))
				throw new InvalidOperationException("The profile with the new PIN is not stored yet.");
		}

		/// <summary>
		/// Clears the lock, unless this reset has cleared it already, and removes the mark only when the cleared lock is stored,
		/// so a failure is tried again later.
		/// </summary>
		/// <remarks>
		/// The lock records kept beside the app's own are cleared first, and the app's own record notes the reset last. Killed or
		/// failing in between, the mark stays and the reset is not noted, so the whole clear runs again at the next check.
		/// </remarks>
		/// <param name="Steps">The steps.</param>
		/// <param name="ResetId">The reset's id.</param>
		/// <returns>If the lock is cleared and stored.</returns>
		private static async Task<bool> FinishAsync(IPinResetSteps Steps, string ResetId)
		{
			if (!await Steps.IsResetAppliedAsync(ResetId))
			{
				await Steps.ClearEarlierLockAsync();

				if (!await Steps.ClearLockAsync(ResetId))
					return false;
			}

			await Steps.RemoveMarkerAsync();
			return true;
		}

		/// <summary>
		/// Reads a mark.
		/// </summary>
		/// <param name="Marker">The mark, or null.</param>
		/// <param name="IsSaved">If the mark says the new PIN is stored.</param>
		/// <param name="ResetId">The reset's id.</param>
		/// <param name="StartDigest">The digest of the PIN hash when the reset started, or an empty string when the new PIN is
		/// stored.</param>
		/// <returns>If the mark is that of a pending reset.</returns>
		private static bool TryRead(string? Marker, out bool IsSaved, out string ResetId, out string StartDigest)
		{
			IsSaved = false;
			ResetId = string.Empty;
			StartDigest = string.Empty;

			if (Marker is null)
				return false;

			if (Marker.StartsWith(savedPrefix, StringComparison.Ordinal))
			{
				ResetId = Marker[savedPrefix.Length..];
				IsSaved = true;
				return PinLockoutState.IsValidResetId(ResetId);
			}

			if (!Marker.StartsWith(startedPrefix, StringComparison.Ordinal))
				return false;

			string Rest = Marker[startedPrefix.Length..];
			int Split = Rest.IndexOf(':');
			if (Split <= 0)
				return false;

			ResetId = Rest[..Split];
			StartDigest = Rest[(Split + 1)..];

			return PinLockoutState.IsValidResetId(ResetId);
		}
	}
}
