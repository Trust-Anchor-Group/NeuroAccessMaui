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
		/// A file the template requires is missing. The app can't add files, so the contract can't be created in the app.
		/// </summary>
		NeedsFile,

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
