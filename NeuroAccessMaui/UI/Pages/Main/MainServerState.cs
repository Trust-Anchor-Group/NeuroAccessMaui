namespace NeuroAccessMaui.UI.Pages.Main
{
	/// <summary>
	/// The state of the connection to the server, as the connection bar above the tabs sees it.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum MainServerState
	{
		/// <summary>
		/// Not connected and not trying: before the first attempt, after the app closed the connection, after the connection
		/// dropped, or after an attempt that ended without an error.
		/// </summary>
		Offline,

		/// <summary>
		/// On the way to connecting.
		/// </summary>
		Connecting,

		/// <summary>
		/// Connected.
		/// </summary>
		Connected,

		/// <summary>
		/// The latest attempt ended in an error.
		/// </summary>
		Failed
	}
}
