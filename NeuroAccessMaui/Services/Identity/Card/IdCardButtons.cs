namespace NeuroAccessMaui.Services.Identity.Card
{
	/// <summary>
	/// What the ID card on Home offers: its one button, if there is something to do, and if a tap on the card shows the ID.
	/// Made by <see cref="IdCardStateMapper.ButtonsOf"/>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	/// <param name="Action">What the card's button does, or <see cref="IdCardAction.None"/> when the card has none.</param>
	/// <param name="TapShowsId">If a tap on the card shows the ID, on Show my ID.</param>
	public sealed record IdCardButtons(IdCardAction Action, bool TapShowsId);
}
