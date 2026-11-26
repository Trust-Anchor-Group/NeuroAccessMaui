namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// How a detail is marked where the contract's text shows it.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum ContractDetailMarkKind
	{
		/// <summary>
		/// A value anyone who can open the contract can read. It is shown as it is, without a mark.
		/// </summary>
		Plain,

		/// <summary>
		/// A value nobody has filled in yet. It is shown as a blank, without a mark.
		/// </summary>
		Missing,

		/// <summary>
		/// An encrypted value this phone can read: the value on a purple tint, with a lock.
		/// </summary>
		EncryptedValue,

		/// <summary>
		/// An encrypted value this phone has no key for: a dark "Hidden" chip, with a lock.
		/// </summary>
		EncryptedHidden,

		/// <summary>
		/// A value that isn't saved in the contract, while the contract is created: the value on a grey tint, with an eye
		/// struck through.
		/// </summary>
		TransientValue,

		/// <summary>
		/// A value that wasn't saved in the contract, once the contract exists: a grey "Not saved" chip.
		/// </summary>
		TransientNotSaved,

		/// <summary>
		/// A value taken from a signer's ID, before that signer has signed: what it will be, such as "Seller's name", on a
		/// blue tint, with a person.
		/// </summary>
		RoleUnsigned,

		/// <summary>
		/// A value taken from a signer's ID, after that signer signed: the value, underlined in blue.
		/// </summary>
		RoleSigned
	}
}
