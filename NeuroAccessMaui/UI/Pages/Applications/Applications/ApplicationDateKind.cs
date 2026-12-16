namespace NeuroAccessMaui.UI.Pages.Applications.Applications
{
	/// <summary>
	/// Which date a row in the list of the user's applications shows, such as "Sent today at 18:20".
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum ApplicationDateKind
	{
		/// <summary>
		/// When the application was started on the phone.
		/// </summary>
		Started,

		/// <summary>
		/// When the application was sent.
		/// </summary>
		Sent,

		/// <summary>
		/// When the Personal ID was approved.
		/// </summary>
		Approved,

		/// <summary>
		/// When the basic ID was made, at sign-up.
		/// </summary>
		MadeAtSignUp
	}
}
