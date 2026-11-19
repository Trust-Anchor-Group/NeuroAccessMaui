using NeuroAccessMaui.Services.Authentication.Policy;

namespace NeuroAccessMaui.UnitTests.Authentication.Mocks;

/// <summary>Keeps the record of wrong PINs in memory, as the app's settings would keep it across a restart, and can fail on demand.</summary>
internal sealed class MockPinLockoutStore : IPinLockoutStore
{
	/// <summary>Gets or sets the stored record, or null if none is stored.</summary>
	internal string? Value { get; set; }

	/// <summary>Gets the phone's secure storage that goes with this store, which also survives a restart.</summary>
	internal MockPinLockoutSeal Seal { get; } = new();

	/// <summary>Gets how many times the record was stored.</summary>
	internal int SaveCount { get; private set; }

	/// <summary>Gets or sets if reading the record throws, as a database error would.</summary>
	internal bool FailsToRead { get; set; }

	/// <summary>Gets or sets if storing the record throws, as a database error would.</summary>
	internal bool FailsToWrite { get; set; }

	/// <inheritdoc/>
	public Task<string?> LoadAsync()
	{
		if (this.FailsToRead)
			throw new IOException("The record cannot be read.");

		return Task.FromResult(this.Value);
	}

	/// <inheritdoc/>
	public Task SaveAsync(string State)
	{
		if (this.FailsToWrite)
			throw new IOException("The record cannot be stored.");

		this.Value = State;
		this.SaveCount++;
		return Task.CompletedTask;
	}
}
