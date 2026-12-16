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
		Unreachable,

		/// <summary>
		/// The server paused connections from this network for a while, after too many failed attempts.
		/// </summary>
		Paused,

		/// <summary>
		/// The server blocked connections from this network until support lifts the block.
		/// </summary>
		Blocked,

		/// <summary>
		/// The server turned the account off.
		/// </summary>
		TurnedOff,

		/// <summary>
		/// The server no longer takes this phone's password: the account was moved to another phone, or removed.
		/// </summary>
		LostAccess
	}
}
