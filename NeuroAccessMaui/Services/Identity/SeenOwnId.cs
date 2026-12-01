using NeuroAccessMaui.Services.Identity.Card;

namespace NeuroAccessMaui.Services.Identity
{
	/// <summary>
	/// One of the user's IDs seen signed with a burned key, in a copy that could be trusted, with the state it was last seen
	/// in.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The state matters for an ID last seen waiting for approval: the
	/// server deletes such IDs when a new application is made, so once a list no longer shows it, it counts as ended.
	/// </remarks>
	/// <param name="Id">The ID's number.</param>
	/// <param name="LastStatus">The state the ID was last seen in.</param>
	public sealed record SeenOwnId(string Id, IdCardIdentityStatus LastStatus);
}
