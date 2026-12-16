using System;

namespace NeuroAccessMaui.Services.Identity.ContactChange
{
	/// <summary>
	/// What a change of the phone number or email address needs to know about one of the user's IDs as the server lists
	/// them, to tell if it is to be marked as replaced once the new ID is in use.
	/// </summary>
	/// <param name="Id">The ID's number, if the list gave one.</param>
	/// <param name="IsApproved">If the ID is approved.</param>
	/// <param name="IsOwnAddress">If the ID belongs to the user's own chat address.</param>
	/// <param name="IsOrganization">If the ID is an organization's.</param>
	/// <param name="Created">When the ID was made, in UTC.</param>
	public sealed record ContactChangeListedId(string? Id, bool IsApproved, bool IsOwnAddress, bool IsOrganization, DateTime Created);
}
