using NeuroAccessMaui.Services.Authentication.Policy;

namespace NeuroAccessMaui.UnitTests.Authentication.Mocks;

/// <summary>Keeps the record of wrong PINs in memory, as the app's database would keep it across a restart, can fail on demand, and can
/// lose the writes that a power loss would lose.</summary>
internal sealed class MockPinLockoutStore : IPinLockoutStore
{
	private string? current;

	/// <summary>Gets or sets the stored record, or null if none is stored. Setting it puts it on the disk too, as a change made outside
	/// the app would.</summary>
	internal string? Value
	{
		get => this.current;
		set
		{
			this.current = value;
			this.OnDisk = value;
		}
	}

	/// <summary>Gets the record as it is on the disk, which is all that is left after a power loss.</summary>
	internal string? OnDisk { get; private set; }

	/// <summary>Gets or sets if stored records stay in the phone's memory, as the database's flush leaves them until the file system
	/// writes them, so a power loss loses them.</summary>
	internal bool KeepsWritesInMemory { get; set; }

	/// <summary>Gets the phone's secure storage that goes with this store, which also survives a restart.</summary>
	internal MockPinLockoutSeal Seal { get; } = new();

	/// <summary>Gets the copy on the disk that goes with this store, which survives a restart and a power loss.</summary>
	internal MockPinLockoutDurableStore Durable { get; } = new();

	/// <summary>Gets how many times the record was stored.</summary>
	internal int SaveCount { get; private set; }

	/// <summary>Gets or sets if reading the record throws, as a database error would.</summary>
	internal bool FailsToRead { get; set; }

	/// <summary>Gets or sets if storing the record throws, as a database error would.</summary>
	internal bool FailsToWrite { get; set; }

	/// <summary>Loses the stored records that have not reached the disk, as a power loss or a forced restart does, and starts the phone
	/// again.</summary>
	internal void LosePower()
	{
		this.current = this.OnDisk;
		this.Durable.Restart();
	}

	/// <inheritdoc/>
	public Task<string?> LoadAsync()
	{
		if (this.FailsToRead)
			throw new IOException("The record cannot be read.");

		return Task.FromResult(this.current);
	}

	/// <inheritdoc/>
	public Task SaveAsync(string State)
	{
		if (this.FailsToWrite)
			throw new IOException("The record cannot be stored.");

		this.current = State;

		if (!this.KeepsWritesInMemory)
			this.OnDisk = State;

		this.SaveCount++;
		return Task.CompletedTask;
	}
}
