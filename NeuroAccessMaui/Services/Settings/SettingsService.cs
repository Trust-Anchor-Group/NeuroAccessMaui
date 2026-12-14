using Waher.Persistence;
using Waher.Runtime.Inventory;
using Waher.Runtime.Settings;

namespace NeuroAccessMaui.Services.Settings
{
	/// <summary>
	/// Handles common runtime settings that need to be persisted during sessions.
	/// </summary>
	[Singleton]
	internal sealed class SettingsService : ISettingsService
	{
		// Select the typed Waher overload at each call site so existing settings keep their storage type.
		/// <summary>Saves the setting and flushes the database.</summary>
		/// <param name="Key">The setting key.</param>
		/// <param name="State">The value to store.</param>
		/// <returns>A task that completes after the save attempt.</returns>
		public Task SaveState(string Key, string State) =>
			WriteAsync(() => RuntimeSettings.SetAsync(Key, State));

		/// <summary>Saves the setting and flushes the database.</summary>
		/// <param name="Key">The setting key.</param>
		/// <param name="State">The value to store.</param>
		/// <returns>A task that completes after the save attempt.</returns>
		public Task SaveState(string Key, long State) =>
			WriteAsync(() => RuntimeSettings.SetAsync(Key, State));

		/// <summary>Saves the setting and flushes the database.</summary>
		/// <param name="Key">The setting key.</param>
		/// <param name="State">The value to store.</param>
		/// <returns>A task that completes after the save attempt.</returns>
		public Task SaveState(string Key, bool State) =>
			WriteAsync(() => RuntimeSettings.SetAsync(Key, State));

		/// <summary>Saves the setting and flushes the database.</summary>
		/// <param name="Key">The setting key.</param>
		/// <param name="State">The value to store.</param>
		/// <returns>A task that completes after the save attempt.</returns>
		public Task SaveState(string Key, DateTime State) =>
			WriteAsync(() => RuntimeSettings.SetAsync(Key, State));

		/// <summary>Reads a stored setting.</summary>
		/// <param name="Key">The setting key.</param>
		/// <param name="DefaultValueIfNotFound">Fallback for a missing setting or a failed read.</param>
		/// <returns>The stored value or the fallback.</returns>
		public Task<string?> RestoreStringState(string Key, string? DefaultValueIfNotFound = default) =>
			ReadAsync(Key, DefaultValueIfNotFound, RuntimeSettings.GetAsync);

		/// <summary>Reads a stored setting.</summary>
		/// <param name="Key">The setting key.</param>
		/// <param name="DefaultValueIfNotFound">Fallback for a missing setting or a failed read.</param>
		/// <returns>The stored value or the fallback.</returns>
		public Task<long> RestoreLongState(string Key, long DefaultValueIfNotFound = default) =>
			ReadAsync(Key, DefaultValueIfNotFound, RuntimeSettings.GetAsync);

		/// <summary>Reads a stored setting.</summary>
		/// <param name="Key">The setting key.</param>
		/// <param name="DefaultValueIfNotFound">Fallback for a missing setting or a failed read.</param>
		/// <returns>The stored value or the fallback.</returns>
		public Task<bool> RestoreBoolState(string Key, bool DefaultValueIfNotFound = default) =>
			ReadAsync(Key, DefaultValueIfNotFound, RuntimeSettings.GetAsync);

		/// <summary>Reads a stored setting.</summary>
		/// <param name="Key">The setting key.</param>
		/// <param name="DefaultValueIfNotFound">Fallback for a missing setting or a failed read.</param>
		/// <returns>The stored value or the fallback.</returns>
		public Task<DateTime> RestoreDateTimeState(string Key, DateTime DefaultValueIfNotFound = default) =>
			ReadAsync(Key, DefaultValueIfNotFound, RuntimeSettings.GetAsync);

		/// <summary>Deletes the setting and flushes the database.</summary>
		/// <param name="Key">The setting key.</param>
		/// <returns>A task that completes after the deletion attempt.</returns>
		public async Task RemoveState(string Key)
		{
			if (string.IsNullOrWhiteSpace(Key))
				throw new ArgumentException("Empty key prefix not permitted.", nameof(Key));

			await WriteAsync(() => RuntimeSettings.DeleteAsync(Key));
		}

		private static async Task WriteAsync(Func<Task> Write)
		{
			try
			{
				await Write();
				await Database.Provider.Flush();
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
			}
		}

		private static async Task<T> ReadAsync<T>(string Key, T Fallback, Func<string, T, Task<T>> Read)
		{
			try
			{
				return await Read(Key, Fallback);
			}
			catch (Exception Ex)
			{
				ServiceRef.LogService.LogException(Ex);
				return Fallback;
			}
		}
	}
}
