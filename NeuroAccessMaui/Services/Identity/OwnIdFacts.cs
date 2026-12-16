using NeuroAccessMaui.Services.Identity.Card;

namespace NeuroAccessMaui.Services.Identity
{
	/// <summary>
	/// What the rules about the user's own IDs need to know about one of them, as the server lists them: its number, its
	/// state, when it was made, when it is valid, and the key the phone signed it with.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The facts of one listed ID are always read from that very copy, so
	/// they are never mixed with another copy that has the same number.
	/// </remarks>
	/// <param name="Id">The ID's number.</param>
	/// <param name="Status">The ID's state.</param>
	/// <param name="Created">When the ID was made, in UTC.</param>
	/// <param name="ValidFromUtc">The ID's first valid moment, in UTC.</param>
	/// <param name="ValidToUtc">The ID's last valid moment, in UTC.</param>
	/// <param name="ClientKey">The public key the phone signed the ID with, as text, or null when the ID names none.</param>
	public sealed record OwnIdFacts(string Id, IdCardIdentityStatus Status, DateTime Created, DateTime ValidFromUtc,
		DateTime ValidToUtc, string? ClientKey);
}
