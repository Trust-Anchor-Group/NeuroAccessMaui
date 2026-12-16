using System.Threading.Tasks;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// Keeps what seals the record of wrong PINs, apart from the record, in the phone's secure storage: the key of the seal, and
	/// a note of which stored profile the last sealed record protected. With the note, a record that was removed is told apart
	/// from one that was never made.
	/// </summary>
	public interface IPinLockoutSeal
	{
		/// <summary>
		/// Reads the key.
		/// </summary>
		/// <returns>The key, or null if none has been made. A key that cannot be read throws.</returns>
		Task<byte[]?> LoadKeyAsync();

		/// <summary>
		/// Reads the key, and makes and stores one first if none has been made. Two calls at the same time get the same key.
		/// </summary>
		/// <returns>The key. A key that cannot be read or stored throws.</returns>
		Task<byte[]> GetOrCreateKeyAsync();

		/// <summary>
		/// Reads the note of the last sealed record.
		/// </summary>
		/// <returns>The note, or null if no sealed record has been stored. A note that cannot be read throws.</returns>
		Task<string?> LoadNoteAsync();

		/// <summary>
		/// Stores the note of the last sealed record. A note that cannot be stored throws.
		/// </summary>
		/// <param name="Note">The note.</param>
		/// <returns>A task that completes when the note is stored.</returns>
		Task SaveNoteAsync(string Note);

		/// <summary>
		/// Reads the id of the profile stored now, which holds the PIN the record protects.
		/// </summary>
		/// <returns>The id, or null when no profile is stored yet. A profile that cannot be read throws.</returns>
		Task<string?> GetProfileIdAsync();
	}
}
