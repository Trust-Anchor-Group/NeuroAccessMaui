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
	/// The reset is marked in storage when it starts, with a digest of the PIN hash at that time, never the PIN or its hash.
	/// The step that defines the new PIN completes it, whatever the new PIN is, also the same as before: biometric unlock is
	/// turned on, the profile is saved, the stored profile is read back to check that it holds the new PIN, the mark says so,
	/// the lock is cleared, and last the mark is removed.
	/// </para>
	/// <para>
	/// Whether the new PIN is stored is decided only from what is stored: the stored profile read back, or the mark written after
	/// that check. An unsaved change in memory never counts. If the app is left or killed before the profile is stored, the old
	/// PIN, its lock and the unlock method stay as they were. If it is killed after, a later check finishes the reset, and turns
	/// biometric unlock on there too.
	/// </para>
	/// </remarks>
	public static class PendingPinReset
	{
		/// <summary>
		/// The mark of a reset whose new PIN has been stored.
		/// </summary>
		public const string PinSavedMarker = "saved";

		private const string startedPrefix = "started:";

		/// <summary>
		/// Gets the mark of a reset that has just started.
		/// </summary>
		/// <param name="PinHash">The PIN hash now, or null if there is none.</param>
		/// <returns>The mark.</returns>
		public static string Start(string? PinHash)
		{
			return startedPrefix + Digest(PinHash);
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
			if (string.Equals(Marker, PinSavedMarker, StringComparison.Ordinal))
				return true;

			if (Marker is null || !IsStarted(Marker) || string.IsNullOrEmpty(StoredPinHash))
				return false;

			return !string.Equals(Marker[startedPrefix.Length..], Digest(StoredPinHash), StringComparison.Ordinal);
		}

		/// <summary>
		/// Completes a pending reset right after the new PIN is set, whatever its value.
		/// </summary>
		/// <param name="Steps">The steps.</param>
		/// <returns>If a pending reset was completed. A step that fails throws, and the lock is then not cleared.</returns>
		public static async Task<bool> CompleteAsync(IPinResetSteps Steps)
		{
			string? Marker = await Steps.ReadMarkerAsync();

			if (string.Equals(Marker, PinSavedMarker, StringComparison.Ordinal))
				return await FinishAsync(Steps);

			if (!IsStarted(Marker))
				return false;

			await StoreNewPinAsync(Steps);
			await Steps.WriteMarkerAsync(PinSavedMarker);

			return await FinishAsync(Steps);
		}

		/// <summary>
		/// Finishes a reset at a later check, such as after a restart, if its new PIN is stored.
		/// </summary>
		/// <param name="Steps">The steps.</param>
		/// <returns>If a pending reset was finished. A step that fails throws, and the lock is then not cleared.</returns>
		public static async Task<bool> ApplyIfCompleteAsync(IPinResetSteps Steps)
		{
			string? Marker = await Steps.ReadMarkerAsync();
			if (Marker is null)
				return false;

			if (!IsComplete(Marker, await Steps.ReadStoredPinHashAsync()))
				return false;

			await StoreNewPinAsync(Steps);

			return await FinishAsync(Steps);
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
		/// Clears the lock, and removes the mark only when the cleared lock is stored, so a failure is tried again later.
		/// </summary>
		/// <param name="Steps">The steps.</param>
		/// <returns>If the lock was cleared and stored.</returns>
		private static async Task<bool> FinishAsync(IPinResetSteps Steps)
		{
			if (!await Steps.ClearLockAsync())
				return false;

			await Steps.RemoveMarkerAsync();
			return true;
		}

		/// <summary>
		/// Gets if a mark is that of a reset that has started.
		/// </summary>
		/// <param name="Marker">The mark, or null.</param>
		/// <returns>If the reset has started and its new PIN is not known to be stored.</returns>
		private static bool IsStarted(string? Marker)
		{
			return Marker is not null && Marker.StartsWith(startedPrefix, StringComparison.Ordinal);
		}
	}
}
