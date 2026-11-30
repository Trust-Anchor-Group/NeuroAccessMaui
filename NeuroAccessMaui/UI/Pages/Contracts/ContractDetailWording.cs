namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// The words the marks on a contract's details use, in the user's language. A text with <c>{0}</c> or <c>{1}</c> is a
	/// format.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The app fills it from its localized texts.
	/// </remarks>
	public sealed class ContractDetailWording
	{
		/// <summary>
		/// The chip in place of an encrypted value the phone has no key for, such as "Hidden".
		/// </summary>
		public required string Hidden { get; init; }

		/// <summary>
		/// The state of such a value, such as "Hidden from you".
		/// </summary>
		public required string HiddenFromYou { get; init; }

		/// <summary>
		/// What screen readers say for such a value, from the detail's label, such as "{0}, hidden from you".
		/// </summary>
		public required string HiddenSpoken { get; init; }

		/// <summary>
		/// The chip in place of a value that wasn't saved in the contract, such as "Not saved".
		/// </summary>
		public required string NotSaved { get; init; }

		/// <summary>
		/// The state of a value that isn't saved in the contract, such as "Not saved in the contract".
		/// </summary>
		public required string NotSavedInContract { get; init; }

		/// <summary>
		/// What screen readers say for a value that wasn't saved, from the detail's label, such as
		/// "{0}, not saved in the contract".
		/// </summary>
		public required string NotSavedSpoken { get; init; }

		/// <summary>
		/// The state of an encrypted value, such as "Only people in the contract see this".
		/// </summary>
		public required string OnlyPeopleInContract { get; init; }

		/// <summary>
		/// The state of a value from a signer's ID before they sign, from the role, such as "When {0} signs".
		/// </summary>
		public required string WhenRoleSigns { get; init; }

		/// <summary>
		/// The state of a value from a signer's ID after they signed, from the role, such as "From {0}'s ID".
		/// </summary>
		public required string FromRoleId { get; init; }

		/// <summary>
		/// A title with the detail's label and its value, such as "{0}: {1}".
		/// </summary>
		public required string TitleWithValue { get; init; }

		/// <summary>
		/// What screen readers say for an encrypted value, from the detail's label, such as "{0}, encrypted".
		/// </summary>
		public required string EncryptedSpoken { get; init; }

		/// <summary>
		/// What screen readers say for a value from a signer's ID, from what it is, such as
		/// "{0}, from their ID when they sign".
		/// </summary>
		public required string RoleSpoken { get; init; }

		/// <summary>
		/// What screen readers say for a place, from the detail's label and its coordinates, such as "{0}, {1}, open map".
		/// </summary>
		public required string GeoSpoken { get; init; }

		/// <summary>
		/// What screen readers say for a photo from a signer's ID, from what it is, such as "{0}, opens the photo".
		/// </summary>
		public required string ImageFileSpoken { get; init; }

		/// <summary>
		/// What screen readers say for another file from a signer's ID, from what it is and its type, such as
		/// "{0}, {1}, opens in another app".
		/// </summary>
		public required string OtherFileSpoken { get; init; }

		/// <summary>
		/// The sentence about an encrypted value, for the person creating the contract, who invites the others.
		/// </summary>
		public required string EncryptedNote { get; init; }

		/// <summary>
		/// The sentence about an encrypted value, for anyone reading a contract that exists.
		/// </summary>
		public required string EncryptedNoteReader { get; init; }

		/// <summary>
		/// The sentence about a value that isn't saved in the contract.
		/// </summary>
		public required string TransientNote { get; init; }

		/// <summary>
		/// The sentence about a value from a signer's ID, from the role, such as
		/// "It comes from {0}'s ID when they sign. Anyone who can open the contract sees it."
		/// </summary>
		public required string RoleNote { get; init; }
	}
}
