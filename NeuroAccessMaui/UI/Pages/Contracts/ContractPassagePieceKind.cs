namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// What a piece of a filled-in sentence of a contract is.
	/// </summary>
	public enum ContractPassagePieceKind
	{
		/// <summary>
		/// The template's own text.
		/// </summary>
		Text,

		/// <summary>
		/// A value that is filled in, shown marked.
		/// </summary>
		Value,

		/// <summary>
		/// A value that is still missing, shown as a blank with the parameter's label.
		/// </summary>
		Blank
	}
}
