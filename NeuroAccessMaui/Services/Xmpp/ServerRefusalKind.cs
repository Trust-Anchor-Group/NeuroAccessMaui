namespace NeuroAccessMaui.Services.Xmpp
{
	/// <summary>
	/// Why the server said no to a connection, when it answered at all.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum ServerRefusalKind
	{
		/// <summary>
		/// The server didn't say no.
		/// </summary>
		None,

		/// <summary>
		/// Too many failed attempts from this network, so the server takes no attempts from it for a while. Attempts during
		/// the pause are turned away before they are checked, so they don't count as failed.
		/// </summary>
		Paused,

		/// <summary>
		/// Too many failed attempts from this network, so the server takes no attempts from it until support lifts the block.
		/// Attempts are turned away before they are checked, so they don't count as failed.
		/// </summary>
		Blocked,

		/// <summary>
		/// The account is turned off. Every attempt to connect counts as a failed one.
		/// </summary>
		TurnedOff,

		/// <summary>
		/// The server doesn't take this phone's password: the account was moved to another phone, or removed. Every attempt
		/// to connect counts as a failed one.
		/// </summary>
		LostAccess
	}
}
