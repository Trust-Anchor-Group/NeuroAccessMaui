namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// What the sheet about a person in a contract offers to do.
	/// </summary>
	public enum ContractPersonAction
	{
		/// <summary>
		/// Opens the person's ID.
		/// </summary>
		ViewId,

		/// <summary>
		/// Asks the person to show their ID. They choose whether to share it.
		/// </summary>
		AskForId,

		/// <summary>
		/// Shows the person's signature: when they signed, with which ID, and the signature check.
		/// </summary>
		SignatureDetails,

		/// <summary>
		/// Sends the contract to the person again, so they can sign it.
		/// </summary>
		SendAgain,

		/// <summary>
		/// Opens a chat with the person.
		/// </summary>
		Message,

		/// <summary>
		/// Copies the person's legal ID.
		/// </summary>
		CopyLegalId
	}
}
