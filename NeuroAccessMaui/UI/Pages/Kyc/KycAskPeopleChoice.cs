namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// How the user chose to ask someone who knows them to confirm their details.
	/// </summary>
	public enum KycAskPeopleChoice
	{
		/// <summary>
		/// Nothing: the sheet was closed.
		/// </summary>
		None,

		/// <summary>
		/// Pick someone in the contacts who has a digital ID.
		/// </summary>
		Contacts,

		/// <summary>
		/// Scan the code of their ID.
		/// </summary>
		Scan
	}
}
