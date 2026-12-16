namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// What the user chose to do when details read from the document, from its machine-readable lines or its chip, are wrong.
	/// </summary>
	public enum KycChipDetailsChoice
	{
		/// <summary>
		/// Nothing: the sheet was closed.
		/// </summary>
		None,

		/// <summary>
		/// Scan the document again, and read its chip again.
		/// </summary>
		ScanAgain,

		/// <summary>
		/// Type the details in, letting the scanned document and its chip go. The provider then checks them without the chip.
		/// </summary>
		TypeIn
	}
}
