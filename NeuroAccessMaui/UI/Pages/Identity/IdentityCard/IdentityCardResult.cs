using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.UI.Pages.Main.Home;

namespace NeuroAccessMaui.UI.Pages.Identity.IdentityCard
{
	/// <summary>
	/// What <see cref="IdentityCardBuilder"/> worked out for an ID: what the shared card shows, and the facts behind it that
	/// Your ID also uses, such as the state that decides its actions.
	/// </summary>
	/// <param name="Card">The ID card the state comes from: the user's own from the ID card service, or one made from the ID.</param>
	/// <param name="Shown">The state of the ID, in the words Home uses, as the card shows it.</param>
	/// <param name="ShownCheck">What the check of the ID found; the user's own ID counts as checked.</param>
	/// <param name="ShowsDetails">If the ID's details show: always for the user's own ID, and for any other ID found authentic.</param>
	/// <param name="Status">The state of the identity.</param>
	/// <param name="DisplayName">The name on the card, or null when it shows none.</param>
	/// <param name="Face">What the card shows, without the photo, which is loaded later.</param>
	public sealed record IdentityCardResult(IdCard Card, HomeIdCard Shown, IdCheck ShownCheck, bool ShowsDetails,
		IdCardIdentityStatus Status, string? DisplayName, IdentityCardFace Face);
}
