using System.Threading.Tasks;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// Keeps a copy of a small text record, such as the sealed record of wrong PINs, on the disk itself. Every write is on the
	/// disk before it returns, so it survives the app being ended and the phone losing power right after. The copy is kept in
	/// a few slots that are written in turn, so a write cut short only damages the slot being written.
	/// </summary>
	public interface IPinLockoutDurableStore
	{
		/// <summary>
		/// The number of slots.
		/// </summary>
		int SlotCount { get; }

		/// <summary>
		/// Reads every slot.
		/// </summary>
		/// <returns>The text in each slot, in slot order, or null for a slot that holds nothing. A slot whose write was cut
		/// short is returned as it is, and fails its seal. A slot that cannot be read throws.</returns>
		Task<string?[]> LoadAsync();

		/// <summary>
		/// Writes a slot, over what it held, and returns once the text is on the disk. A slot that cannot be written throws.
		/// </summary>
		/// <param name="Slot">The slot, from zero to <see cref="SlotCount"/> less one.</param>
		/// <param name="Text">The text. It holds no line break.</param>
		/// <returns>A task that completes when the text is on the disk.</returns>
		Task SaveAsync(int Slot, string Text);
	}
}
