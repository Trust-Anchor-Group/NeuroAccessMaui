using System.Threading.Tasks;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// The steps <see cref="PendingPinReset"/> takes to complete a reset of a forgotten PIN, in the order it decides.
	/// </summary>
	public interface IPinResetSteps
	{
		/// <summary>
		/// The PIN hash in the profile in memory, or null if there is none.
		/// </summary>
		string? CurrentPinHash { get; }

		/// <summary>
		/// Reads the PIN hash of the profile as stored, not as it is in memory.
		/// </summary>
		/// <returns>The stored PIN hash, or null if none is stored. A stored profile that cannot be read throws.</returns>
		Task<string?> ReadStoredPinHashAsync();

		/// <summary>
		/// Reads the stored mark of a pending reset.
		/// </summary>
		/// <returns>The mark, or null when no reset is pending. A mark that cannot be read throws.</returns>
		Task<string?> ReadMarkerAsync();

		/// <summary>
		/// Stores the mark of a pending reset. A mark that cannot be stored throws.
		/// </summary>
		/// <param name="Marker">The mark.</param>
		/// <returns>A task that completes when the mark is stored.</returns>
		Task WriteMarkerAsync(string Marker);

		/// <summary>
		/// Removes the mark, once the reset is complete.
		/// </summary>
		/// <returns>A task that completes when the mark is removed.</returns>
		Task RemoveMarkerAsync();

		/// <summary>
		/// Turns biometric unlock on in the profile, to be saved together with the new PIN.
		/// </summary>
		void TurnOnBiometrics();

		/// <summary>
		/// Saves the profile at once. A profile that cannot be saved throws.
		/// </summary>
		/// <returns>A task that completes when the save has finished.</returns>
		Task SaveProfileAsync();

		/// <summary>
		/// Clears the wrong PINs and every lock, also a lock for good.
		/// </summary>
		/// <returns>If the lock was cleared and stored.</returns>
		Task<bool> ClearLockAsync();
	}
}
