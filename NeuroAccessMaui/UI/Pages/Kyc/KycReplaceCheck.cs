namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Whether the application that waits for review can be replaced by one without the details that wait for a person to
	/// check them, decided before anything is asked, withdrawn or sent. Each reason it can't has its own message, which says
	/// what to do instead.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycReplaceCheck
	{
		/// <summary>
		/// The replacement can be sent as it is: it carries what was sent, without those details.
		/// </summary>
		Replace,

		/// <summary>
		/// The application can't be withdrawn now, for example because its ID is being made, so nothing is offered.
		/// </summary>
		NotNow,

		/// <summary>
		/// No detail on the phone waits for a person to check it, so the replacement would be the same application.
		/// </summary>
		NothingToLeaveOut,

		/// <summary>
		/// The application carries a chip check, which is tied to it and can never go with another application. A new
		/// application needs a chip check of its own, which can't be made while this one is kept.
		/// </summary>
		CarriesChipCheck,

		/// <summary>
		/// The provider requires the document's chip to be read for each application, which can't be done while this one is
		/// kept.
		/// </summary>
		ChipRequired,

		/// <summary>
		/// The document was scanned on a phone that reads chips, so sending the replacement would first send the user to read
		/// the chip, which can't be done while this one is kept.
		/// </summary>
		ChipReadFirst
	}
}
