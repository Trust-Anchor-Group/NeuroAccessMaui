using Waher.Runtime.Inventory;

namespace NeuroAccessMaui.Services.Settings
{
	/// <summary>
	/// Handles common runtime settings that need to be persisted during sessions.
	/// </summary>
	[DefaultImplementation(typeof(SettingsService))]
	public interface ISettingsService
	{
		/// <summary>Saves the setting and flushes the database.</summary>
		/// <param name="Key">The setting key.</param>
		/// <param name="State">The value to store.</param>
		/// <returns>A task that completes after the save attempt.</returns>
		Task SaveState(string Key, string State);

		/// <summary>Saves the setting and flushes the database.</summary>
		/// <param name="Key">The setting key.</param>
		/// <param name="State">The value to store.</param>
		/// <returns>A task that completes after the save attempt.</returns>
		Task SaveState(string Key, long State);

		/// <summary>Saves the setting and flushes the database.</summary>
		/// <param name="Key">The setting key.</param>
		/// <param name="State">The value to store.</param>
		/// <returns>A task that completes after the save attempt.</returns>
		Task SaveState(string Key, bool State);

		/// <summary>Saves the setting and flushes the database.</summary>
		/// <param name="Key">The setting key.</param>
		/// <param name="State">The value to store.</param>
		/// <returns>A task that completes after the save attempt.</returns>
		Task SaveState(string Key, DateTime State);

		/// <summary>Reads a stored setting.</summary>
		/// <param name="Key">The setting key.</param>
		/// <param name="DefaultValueIfNotFound">Fallback for a missing setting or a failed read.</param>
		/// <returns>The stored value or the fallback.</returns>
		Task<string?> RestoreStringState(string Key, string? DefaultValueIfNotFound = default);

		/// <summary>Reads a stored setting.</summary>
		/// <param name="Key">The setting key.</param>
		/// <param name="DefaultValueIfNotFound">Fallback for a missing setting or a failed read.</param>
		/// <returns>The stored value or the fallback.</returns>
		Task<long> RestoreLongState(string Key, long DefaultValueIfNotFound = default);

		/// <summary>Reads a stored setting.</summary>
		/// <param name="Key">The setting key.</param>
		/// <param name="DefaultValueIfNotFound">Fallback for a missing setting or a failed read.</param>
		/// <returns>The stored value or the fallback.</returns>
		Task<bool> RestoreBoolState(string Key, bool DefaultValueIfNotFound = default);

		/// <summary>Reads a stored setting.</summary>
		/// <param name="Key">The setting key.</param>
		/// <param name="DefaultValueIfNotFound">Fallback for a missing setting or a failed read.</param>
		/// <returns>The stored value or the fallback.</returns>
		Task<DateTime> RestoreDateTimeState(string Key, DateTime DefaultValueIfNotFound = default);

		/// <summary>Deletes the setting and flushes the database.</summary>
		/// <param name="Key">The setting key.</param>
		/// <returns>A task that completes after the deletion attempt.</returns>
		Task RemoveState(string Key);
	}
}
