namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// What happens when the user sends an application, after the server was asked for the user's own applications.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycSendCheckKind
	{
		/// <summary>
		/// No other application waits for review, so the new one is sent.
		/// </summary>
		Send,

		/// <summary>
		/// The application the profile holds still waits for review, so nothing is sent and its status is shown.
		/// </summary>
		ShowTracked,

		/// <summary>
		/// An application that the profile does not hold waits for review, so it is taken into the profile and its status is
		/// shown, instead of sending a second one.
		/// </summary>
		Adopt
	}
}
