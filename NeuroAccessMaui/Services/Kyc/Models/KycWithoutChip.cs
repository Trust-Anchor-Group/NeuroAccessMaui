namespace NeuroAccessMaui.Services.Kyc.Models
{
	/// <summary>
	/// What happens when the user leaves the chip read of an application for a Personal ID and goes on with the form, as
	/// <see cref="KycDocumentRules.WithoutChip"/> decides.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycWithoutChip
	{
		/// <summary>
		/// The chip has been read, so the form goes on with its details.
		/// </summary>
		Continue,

		/// <summary>
		/// The chip has not been read and the provider lets the user send without it. The scanned details are kept and stay
		/// locked, and the form asks for photos of the document instead.
		/// </summary>
		KeepScan,

		/// <summary>
		/// Nothing has been scanned, so the user types the details in, and the form asks for photos of the document.
		/// </summary>
		StartOver,

		/// <summary>
		/// The provider requires the chip, so the user can't go on without it.
		/// </summary>
		Blocked
	}
}
