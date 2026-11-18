namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The states a <see cref="ConnectionBar"/> shows.
	/// </summary>
	public enum ConnectionBarState
	{
		/// <summary>
		/// The app is connected, and the bar is hidden.
		/// </summary>
		Connected,

		/// <summary>
		/// The phone has no internet, and the app shows what is saved on it.
		/// </summary>
		Offline,

		/// <summary>
		/// The app is connecting.
		/// </summary>
		Connecting,

		/// <summary>
		/// The app can't reach the server and will try again.
		/// </summary>
		Unreachable
	}
}
