namespace NeuroAccessMaui.Services.Kyc.Models
{
	/// <summary>
	/// The kind of scanned document, as the texts that name its chip call it (<see cref="KycChipReadoutRules.DocumentOf"/>).
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycChipDocument
	{
		/// <summary>
		/// The kind is not known, or nothing is scanned: the texts say the document's chip.
		/// </summary>
		Unknown,

		/// <summary>
		/// A passport: the texts say the passport's chip.
		/// </summary>
		Passport,

		/// <summary>
		/// An ID card: the texts say the ID's chip.
		/// </summary>
		IdCard
	}
}
