namespace NeuroAccessMaui.Services.Identity
{
	/// <summary>
	/// One of the user's IDs as the server listed it, with what the check of that very copy found.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	/// <param name="Facts">The facts of the copy.</param>
	/// <param name="IsTrusted">If the copy can be trusted: it holds the user's own address, its number and address are its
	/// provider's, its signatures check out now, and no other copy in the list has the same number.</param>
	public sealed record CheckedOwnId(OwnIdFacts Facts, bool IsTrusted);
}
