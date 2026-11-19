using NeuroAccessMaui.Services.Authentication.Policy;

namespace NeuroAccessMaui.UnitTests.Authentication.Mocks;

/// <summary>Keeps the seal's key, its note and the stored profile's id in memory, as the phone's secure storage and the database would, and can fail on demand.</summary>
internal sealed class MockPinLockoutSeal : IPinLockoutSeal
{
	/// <summary>Gets or sets the key, or null if none has been made.</summary>
	internal byte[]? Key { get; set; }

	/// <summary>Gets or sets the note of the last sealed record, or null if none was stored.</summary>
	internal string? Note { get; set; }

	/// <summary>Gets or sets the id of the profile stored now, or null if none is stored.</summary>
	internal string? ProfileId { get; set; }

	/// <summary>Gets how many keys were made.</summary>
	internal int KeysMade { get; private set; }

	/// <summary>Gets or sets if reading the key throws, as a secure storage error would.</summary>
	internal bool FailsToReadKey { get; set; }

	/// <inheritdoc/>
	public Task<byte[]?> LoadKeyAsync()
	{
		if (this.FailsToReadKey)
			throw new IOException("The key cannot be read.");

		return Task.FromResult(this.Key);
	}

	/// <inheritdoc/>
	public async Task<byte[]> GetOrCreateKeyAsync()
	{
		byte[]? Existing = await this.LoadKeyAsync();
		if (Existing is not null)
			return Existing;

		this.Key = RecordSeal.CreateKey();
		this.KeysMade++;
		return this.Key;
	}

	/// <inheritdoc/>
	public Task<string?> LoadNoteAsync() => Task.FromResult(this.Note);

	/// <inheritdoc/>
	public Task SaveNoteAsync(string Note)
	{
		if (this.FailsToWriteNote)
			throw new IOException("The note cannot be stored.");

		this.Note = Note;
		return Task.CompletedTask;
	}

	/// <summary>Gets or sets if storing the note throws, as a secure storage error would.</summary>
	internal bool FailsToWriteNote { get; set; }

	/// <inheritdoc/>
	public Task<string?> GetProfileIdAsync() => Task.FromResult(this.ProfileId);
}
