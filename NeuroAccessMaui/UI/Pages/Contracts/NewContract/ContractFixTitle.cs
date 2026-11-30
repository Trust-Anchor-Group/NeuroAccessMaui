namespace NeuroAccessMaui.UI.Pages.Contracts.NewContract
{
	/// <summary>
	/// The title of the banner on the Fill in step of a new contract that says what needs a fix.
	/// </summary>
	public enum ContractFixTitle
	{
		/// <summary>
		/// Nothing needs a fix, so the banner is hidden.
		/// </summary>
		None,

		/// <summary>
		/// One field needs a fix.
		/// </summary>
		OneField,

		/// <summary>
		/// More than one field needs a fix.
		/// </summary>
		SeveralFields
	}
}
