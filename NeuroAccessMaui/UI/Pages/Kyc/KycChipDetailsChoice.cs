namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// What the user chose to do when details read from the document's chip are wrong.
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
		/// Type the details in, without the chip. The provider then checks them without the chip's mark.
		/// </summary>
		TypeIn
	}
}
