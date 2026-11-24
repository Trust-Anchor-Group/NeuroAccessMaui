namespace NeuroAccessMaui.UI.Pages.Kyc
{
	/// <summary>
	/// How much of an application the automatic check confirmed, which picks the heading of the application status page
	/// while details are still open.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum KycConfirmedShare
	{
		/// <summary>
		/// No detail was confirmed.
		/// </summary>
		None,

		/// <summary>
		/// Some details were confirmed, but no more than are still open.
		/// </summary>
		Some,

		/// <summary>
		/// More details were confirmed than are still open.
		/// </summary>
		Most
	}
}
