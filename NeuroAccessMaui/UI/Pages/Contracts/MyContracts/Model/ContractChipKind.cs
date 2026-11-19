namespace NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model
{
	/// <summary>
	/// What the chip on a row in the list of contracts says. Status is never shown by colour alone, so each kind has its
	/// words.
	/// </summary>
	public enum ContractChipKind
	{
		/// <summary>
		/// No chip.
		/// </summary>
		None,

		/// <summary>
		/// The user can sign now. Drawn in the main button colour, since it is what the user should do.
		/// </summary>
		SignNow,

		/// <summary>
		/// The user is invited to sign.
		/// </summary>
		Invitation,

		/// <summary>
		/// Someone asks to see one of the user's contracts.
		/// </summary>
		Request,

		/// <summary>
		/// The contract's state, such as "Being signed" or "Rejected".
		/// </summary>
		State,

		/// <summary>
		/// The contract is signed.
		/// </summary>
		Signed,

		/// <summary>
		/// The contract ran out: its signing window closed, or it is no longer valid.
		/// </summary>
		Expired,

		/// <summary>
		/// The contract was deleted on the server, and the row is the copy kept on the phone.
		/// </summary>
		Deleted
	}
}
