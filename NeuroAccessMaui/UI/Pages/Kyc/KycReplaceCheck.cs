namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// Whether the application that waits for review can be replaced by one without the details that wait for a person to
	/// check them, decided before anything is asked, withdrawn or sent.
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
		/// The replacement needs a chip check of its own, since a chip check is tied to the application it was made for. It
		/// can't be made while the application that waits for review is kept, so nothing is withdrawn.
		/// </summary>
		NeedsOwnChipCheck
	}
}
