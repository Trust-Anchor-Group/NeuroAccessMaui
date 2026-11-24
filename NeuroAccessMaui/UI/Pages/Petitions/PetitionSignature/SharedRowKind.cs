namespace NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature
{
	/// <summary>
	/// What one line of "They will get" on a signature request is about. See <see cref="SharedRows"/>.
	/// </summary>
	public enum SharedRowKind
	{
		/// <summary>
		/// The name: first, middle and last names, or the full name.
		/// </summary>
		Name,

		/// <summary>
		/// The date of birth, or a part of it.
		/// </summary>
		BirthDate,

		/// <summary>
		/// The personal number.
		/// </summary>
		PersonalNumber,

		/// <summary>
		/// The address, or parts of it.
		/// </summary>
		Address,

		/// <summary>
		/// The nationality.
		/// </summary>
		Nationality,

		/// <summary>
		/// The gender.
		/// </summary>
		Gender,

		/// <summary>
		/// The organization, or parts of what the ID says about it.
		/// </summary>
		Organization,

		/// <summary>
		/// The phone number, the email address, or both.
		/// </summary>
		PhoneAndEmail,

		/// <summary>
		/// Details of other kinds, when the whole ID is shared.
		/// </summary>
		OtherDetails,

		/// <summary>
		/// A detail the one who asks named, of a kind the app has no name for, shown by the name they used.
		/// </summary>
		AsRequested,

		/// <summary>
		/// The photo.
		/// </summary>
		Photo,

		/// <summary>
		/// Attached files that are not photos.
		/// </summary>
		AttachedFiles,

		/// <summary>
		/// The photo and other attached files.
		/// </summary>
		PhotoAndFiles,

		/// <summary>
		/// That the website's server gets the whole ID, named by the domain the page shows.
		/// </summary>
		WholeId,

		/// <summary>
		/// That the website's server gets the whole ID, when the page can show no domain for the website.
		/// </summary>
		WholeIdToWebsite
	}
}
