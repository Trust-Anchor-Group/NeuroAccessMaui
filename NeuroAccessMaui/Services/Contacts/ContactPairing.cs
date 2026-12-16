using System;

namespace NeuroAccessMaui.Services.Contacts
{
	/// <summary>
	/// The user's yes to becoming contacts with someone who asked for the user's ID, given when the user shared their ID with
	/// them. Their contact request is then accepted without asking, once, if it comes from the same chat address with the
	/// same ID, checked, within <see cref="ContactPairingRules.Lifetime"/>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	/// <param name="BareJid">Their chat address, without a resource.</param>
	/// <param name="LegalId">The ID number of their ID, as it came with their request for the user's ID.</param>
	/// <param name="CreatedUtc">When the user said yes, in UTC.</param>
	/// <param name="SharedId">The ID number of the user's own ID, which the user shared with them. The request sent back
	/// carries the user's ID, so it goes without asking again only while the user still has that same ID.</param>
	public sealed record ContactPairing(string BareJid, string LegalId, DateTime CreatedUtc, string SharedId);
}
