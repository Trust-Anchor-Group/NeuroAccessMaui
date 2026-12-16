namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// What happens with an application that already waits for review on the server when the user sends a new one.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycAdoptionDecision
	{
		/// <summary>
		/// The new application is sent as usual. A direct application on the server makes the server remove the earlier one
		/// that waits.
		/// </summary>
		SendNormally,

		/// <summary>
		/// The application on the phone that follows the waiting one shows its status, and nothing is sent.
		/// </summary>
		ShowOwner,

		/// <summary>
		/// Nothing on the phone follows the waiting application, so the open application takes it over and shows its status,
		/// and nothing is sent.
		/// </summary>
		AttachToCurrent
	}
}
