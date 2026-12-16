namespace NeuroAccessMaui.Services.Kyc.Models
{
	/// <summary>
	/// What comes after the last page of the form of an application for a Personal ID, as
	/// <see cref="KycDocumentRules.AfterLastPage"/> decides.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycAfterLastPage
	{
		/// <summary>
		/// The summary, where the user checks and sends the application.
		/// </summary>
		Summary,

		/// <summary>
		/// The chip read of the scanned document, which then leads to the summary.
		/// </summary>
		ReadChip
	}
}
