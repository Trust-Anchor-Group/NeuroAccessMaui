using System.Threading.Tasks;
using NeuroAccessMaui.Services.Authentication.Policy;
using Waher.Persistence;
using Waher.Runtime.Settings;

namespace NeuroAccessMaui.Services.Authentication
{
	/// <summary>
	/// Keeps one text value of the authentication service, such as the record of wrong PINs, in the app's runtime settings, in
	/// its encrypted database. Unlike the settings service, it does not hide errors: a value that cannot be read or stored
	/// throws, so the caller can tell a missing value from a failure and stay locked.
	/// </summary>
	/// <param name="Key">The settings key of the value.</param>
	public sealed class SettingsTextStore(string Key) : IPinLockoutStore
	{
		/// <inheritdoc/>
		public async Task<string?> LoadAsync()
		{
			string? NotFound = null;
			return await RuntimeSettings.GetAsync(Key, NotFound);
		}

		/// <inheritdoc/>
		public async Task SaveAsync(string State)
		{
			await RuntimeSettings.SetAsync(Key, State);
			await Database.Provider.Flush();
		}

		/// <summary>
		/// Removes the value. A value that cannot be removed throws.
		/// </summary>
		/// <returns>A task that completes when the value is removed.</returns>
		public async Task RemoveAsync()
		{
			await RuntimeSettings.DeleteAsync(Key);
			await Database.Provider.Flush();
		}
	}
}
