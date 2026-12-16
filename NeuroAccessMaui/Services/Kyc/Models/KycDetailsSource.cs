namespace NeuroAccessMaui.Services.Kyc.Models
{
	/// <summary>
	/// Where the locked details of an application for a Personal ID come from, as <see cref="KycDocumentRules.SourceOf"/>
	/// decides. The form says it above the locked details.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycDetailsSource
	{
		/// <summary>
		/// No document was scanned, so no detail is locked.
		/// </summary>
		None,

		/// <summary>
		/// The machine-readable lines of the document were scanned, and its chip has not been read.
		/// </summary>
		Scan,

		/// <summary>
		/// The document's chip was read, so the details are verified.
		/// </summary>
		Chip
	}
}
