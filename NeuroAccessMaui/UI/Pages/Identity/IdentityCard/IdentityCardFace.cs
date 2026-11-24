using Microsoft.Maui.Controls.Shapes;
using NeuroAccessMaui.UI.Controls.Kit;

namespace NeuroAccessMaui.UI.Pages.Identity.IdentityCard
{
	/// <summary>
	/// What the shared ID card shows for an ID, in words: what the ID is called and its state, the picture, the name, when the
	/// person was born, their nationality, when the ID is valid until, what the state means, and who verified the ID. A part
	/// the ID has nothing for is null, and the card leaves it out.
	/// </summary>
	/// <remarks>
	/// Made by <see cref="IdentityCardBuilder"/>, so Your ID and Show my ID always show an ID the same way. It is the binding
	/// context of <see cref="IdentityCardView"/>.
	/// </remarks>
	public sealed record IdentityCardFace
	{
		/// <summary>
		/// The stable key of the state the card shows, which keys the card's automation id.
		/// </summary>
		public string StateKey { get; init; } = string.Empty;

		/// <summary>
		/// What the ID is called, "Personal ID" or "Basic ID", or null when the card names no ID.
		/// </summary>
		public string? KindText { get; init; }

		/// <summary>
		/// If the card names the ID.
		/// </summary>
		public bool HasKind => !string.IsNullOrEmpty(this.KindText);

		/// <summary>
		/// The state, in words, on the chip.
		/// </summary>
		public string ChipText { get; init; } = string.Empty;

		/// <summary>
		/// The colour of the chip.
		/// </summary>
		public Tint ChipTint { get; init; } = Tint.Grey;

		/// <summary>
		/// The icon on the chip, if any.
		/// </summary>
		public Geometry? ChipIcon { get; init; }

		/// <summary>
		/// If the card is drawn in the main colour, with a shield, as an ID that can be used is.
		/// </summary>
		public bool UsesAccentCard { get; init; }

		/// <summary>
		/// The name on the card: the person's or organization's name, or else the phone number or email address the ID holds.
		/// </summary>
		public string? DisplayName { get; init; }

		/// <summary>
		/// If the card shows a name.
		/// </summary>
		public bool HasDisplayName => !string.IsNullOrEmpty(this.DisplayName);

		/// <summary>
		/// The name the picture's initials are made from, or null to show a person.
		/// </summary>
		public string? PersonName { get; init; }

		/// <summary>
		/// The stable key that picks the colour of the picture: the chat address in the ID, or the ID's number.
		/// </summary>
		public string? ColorKey { get; init; }

		/// <summary>
		/// The colour of the picture, or null for the colour that <see cref="ColorKey"/> picks.
		/// </summary>
		public Tint? AvatarTint { get; init; }

		/// <summary>
		/// The ID's photo, or null to show the initials.
		/// </summary>
		public ImageSource? Photo { get; init; }

		/// <summary>
		/// If the card shows the ID's photo, which screen readers then name.
		/// </summary>
		public bool HasPhoto => this.Photo is not null;

		/// <summary>
		/// What screen readers say for the photo, such as "Photo of Elin Berg".
		/// </summary>
		public string? PhotoDescription { get; init; }

		/// <summary>
		/// When the person was born, in words, or null when the card doesn't say.
		/// </summary>
		public string? BornText { get; init; }

		/// <summary>
		/// If the card says when the person was born.
		/// </summary>
		public bool HasBornText => !string.IsNullOrEmpty(this.BornText);

		/// <summary>
		/// The person's nationality, in words, or null when the card doesn't say.
		/// </summary>
		public string? NationalityText { get; init; }

		/// <summary>
		/// If the card says the person's nationality.
		/// </summary>
		public bool HasNationality => !string.IsNullOrEmpty(this.NationalityText);

		/// <summary>
		/// When the ID is valid until, in words, or null when the card doesn't say.
		/// </summary>
		public string? ValidUntilText { get; init; }

		/// <summary>
		/// If the card says when the ID is valid until.
		/// </summary>
		public bool HasValidUntil => !string.IsNullOrEmpty(this.ValidUntilText);

		/// <summary>
		/// What the state of the user's own ID means and what happens next, or null.
		/// </summary>
		public string? Body { get; init; }

		/// <summary>
		/// If the card says what the state means.
		/// </summary>
		public bool HasBody => !string.IsNullOrEmpty(this.Body);

		/// <summary>
		/// Who verified the ID, such as "Verified by example.org", or null when the card doesn't say.
		/// </summary>
		public string? VerifiedByText { get; init; }

		/// <summary>
		/// If the card says who verified the ID.
		/// </summary>
		public bool HasVerifiedBy => !string.IsNullOrEmpty(this.VerifiedByText);
	}
}
