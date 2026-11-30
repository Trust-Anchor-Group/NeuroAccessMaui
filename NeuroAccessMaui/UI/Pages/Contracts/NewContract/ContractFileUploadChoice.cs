namespace NeuroAccessMaui.UI.Pages.Contracts.NewContract
{
	/// <summary>
	/// What the user wants when a chosen file couldn't be added to a contract just created.
	/// </summary>
	public enum ContractFileUploadChoice
	{
		/// <summary>
		/// Send the same file again.
		/// </summary>
		TryAgain,

		/// <summary>
		/// Choose another file, which is added under the name the contract already holds.
		/// </summary>
		ChooseOther,

		/// <summary>
		/// Leave the contract unsigned, to add the file later from its page.
		/// </summary>
		FinishLater
	}
}
