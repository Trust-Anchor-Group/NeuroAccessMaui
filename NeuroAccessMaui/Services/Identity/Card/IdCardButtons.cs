namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// The buttons on the ID card: its action button, if any, and Show my ID, if the ID can be shown. At most one of them is
	/// the main button. Made by <see cref="IdCardStateMapper.ButtonsOf"/>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	/// <param name="Action">What the action button does, or <see cref="IdCardAction.None"/> when the card has none.</param>
	/// <param name="ActionIsMain">If the action button is the main button, rather than a second button.</param>
	/// <param name="ShowsShowId">If the card has the Show my ID button.</param>
	/// <param name="ShowIdIsMain">If Show my ID is the main button.</param>
	public sealed record IdCardButtons(IdCardAction Action, bool ActionIsMain, bool ShowsShowId, bool ShowIdIsMain);
}
