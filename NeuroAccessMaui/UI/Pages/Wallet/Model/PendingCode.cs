namespace NeuroAccessMaui.UI.Pages.Wallet.Model
{
	/// <summary>
	/// A payment code the user made, as the phone keeps it while it waits to be picked up.
	/// </summary>
	/// <param name="Amount">The amount of the code.</param>
	/// <param name="Currency">The currency of the code, or null or empty when it isn't known.</param>
	/// <param name="Expires">The date the code expires.</param>
	public readonly record struct PendingCode(decimal Amount, string? Currency, DateTime Expires);
}
