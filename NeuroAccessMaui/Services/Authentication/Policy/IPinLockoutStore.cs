using System.Threading.Tasks;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// Keeps a small text record, such as the record of wrong PINs, where it survives an app restart. It tells a record that
	/// is missing apart from one that cannot be read.
	/// </summary>
	public interface IPinLockoutStore
	{
		/// <summary>
		/// Reads the stored record.
		/// </summary>
		/// <returns>The record as text, or null if none is stored. A record that cannot be read throws instead.</returns>
		Task<string?> LoadAsync();

		/// <summary>
		/// Stores the record, replacing the one stored before. A record that cannot be stored throws.
		/// </summary>
		/// <param name="State">The record as text.</param>
		/// <returns>A task that completes when the record is stored.</returns>
		Task SaveAsync(string State);
	}
}
