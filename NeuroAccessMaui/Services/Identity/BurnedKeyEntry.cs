namespace NeuroAccessMaui.Services.Identity
{
	/// <summary>
	/// A signing key burned by a misuse report, kept until every other ID signed with it has been blocked.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. Two entries are the same entry when they have the same account,
	/// reported ID and key (<see cref="BurnedKeyList.Same"/>); the other parts change while the entry is kept.
	/// </remarks>
	/// <param name="Account">The chat address of the account the report was made from, without a resource. An entry is only
	/// acted on while the app uses that account.</param>
	/// <param name="ReportedId">The number of the ID reported as misused.</param>
	/// <param name="Key">The burned public key, as Base64 text.</param>
	/// <param name="ReportedUtc">When the report was made, in UTC. The key is kept for at least
	/// <see cref="BurnedKeyRules.MinimumKeep"/> after it.</param>
	/// <param name="SeenIds">The user's IDs seen signed with the key, in a copy that could be trusted, the reported ID
	/// included, each with the state it was last seen in. The key is kept until each of them is shown ended.</param>
	/// <param name="Confirmed">If the report is known to have reached the server: its answer came back, the server's update
	/// said so, or a list showed the ID reported. A key kept when the answer was lost is not, and the phone goes on signing
	/// with it until it is, since the ID may still be the user's valid ID.</param>
	public sealed record BurnedKeyEntry(string Account, string ReportedId, string Key, DateTime ReportedUtc,
		IReadOnlyList<SeenOwnId> SeenIds, bool Confirmed = true);
}
