using NeuroAccessMaui.Services.Authentication.Policy;

namespace NeuroAccessMaui.UnitTests.Authentication.Mocks;

/// <summary>Keeps the copy of the record of wrong PINs that is on the disk itself, in two slots in memory. A write is on the disk once it
/// returns, so a power loss never loses it; a write the power loss cuts short leaves its slot half written. It can fail on demand.</summary>
internal sealed class MockPinLockoutDurableStore : IPinLockoutDurableStore
{
	private bool isPowerLost;

	/// <summary>Gets the slots, null where a slot holds nothing.</summary>
	internal string?[] Slots { get; } = new string?[2];

	/// <summary>Gets how many writes reached the disk whole.</summary>
	internal int SaveCount { get; private set; }

	/// <summary>Gets or sets if reading the slots throws, as a storage error would.</summary>
	internal bool FailsToRead { get; set; }

	/// <summary>Gets or sets if writing a slot throws, and leaves it as it was, as a full disk would.</summary>
	internal bool FailsToWrite { get; set; }

	/// <summary>Gets or sets if the power is lost during the next write: its slot is left half written, the write throws, since the app
	/// would never get past it, and no later write reaches the disk until the phone starts again (<see cref="Restart"/>).</summary>
	internal bool CutsNextWriteShort { get; set; }

	/// <summary>Starts the phone again after a power loss, so writes reach the disk again.</summary>
	internal void Restart() => this.isPowerLost = false;

	/// <inheritdoc/>
	public int SlotCount => this.Slots.Length;

	/// <summary>Copies the slots as they are now, to write them back later.</summary>
	internal string?[] CopySlots() => (string?[])this.Slots.Clone();

	/// <summary>Puts slots back as they were copied.</summary>
	internal void RestoreSlots(string?[] Copy) => Array.Copy(Copy, this.Slots, this.Slots.Length);

	/// <summary>Empties every slot, as removing the files would.</summary>
	internal void Clear() => Array.Clear(this.Slots);

	/// <inheritdoc/>
	public Task<string?[]> LoadAsync()
	{
		if (this.FailsToRead)
			throw new IOException("The copy on the disk cannot be read.");

		return Task.FromResult(this.CopySlots());
	}

	/// <inheritdoc/>
	public Task SaveAsync(int Slot, string Text)
	{
		if (this.FailsToWrite)
			throw new IOException("The copy on the disk cannot be written.");

		if (this.isPowerLost)
			throw new IOException("The power is lost.");

		if (this.CutsNextWriteShort)
		{
			this.CutsNextWriteShort = false;
			this.isPowerLost = true;
			this.Slots[Slot] = Text[..(Text.Length / 2)];
			throw new IOException("The power was lost during the write.");
		}

		this.Slots[Slot] = Text;
		this.SaveCount++;
		return Task.CompletedTask;
	}
}
