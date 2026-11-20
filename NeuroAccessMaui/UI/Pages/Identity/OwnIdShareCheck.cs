namespace NeuroAccessMaui.UI.Pages.Identity
{
	/// <summary>
	/// How the app asks before it shows or sends the user's ID one way: what the user is told the ID goes to, and how they
	/// confirm who they are.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. Made by <see cref="IdShareRules.CheckFor(OwnIdShareAct)"/>.
	/// </remarks>
	/// <param name="Purpose">The purpose the user confirms who they are for.</param>
	/// <param name="Force">If the user is asked again, even right after they confirmed who they are for something else.</param>
	/// <param name="AsksWhatTheyGet">If a sheet first lists what the other person gets, and asks to go on. Acts whose page
	/// already lists it, such as the share sheet and a request for the ID, don't ask again.</param>
	/// <param name="NamesRecipient">If the line on the PIN sheet names who gets the ID.</param>
	public sealed record OwnIdShareCheck(AuthenticationPurpose Purpose, bool Force, bool AsksWhatTheyGet, bool NamesRecipient);
}
