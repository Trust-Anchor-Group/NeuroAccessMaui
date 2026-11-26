namespace NeuroAccessMaui.Services.Xmpp
{
	/// <summary>
	/// How the server answered a request to change the account's password.
	/// </summary>
	public enum PasswordChangeAnswer
	{
		/// <summary>
		/// The server changed the password.
		/// </summary>
		Accepted,

		/// <summary>
		/// The server refused the change, so it still uses the earlier password.
		/// </summary>
		Refused,

		/// <summary>
		/// The request was never sent, because the client was not logged in.
		/// </summary>
		NotSent,

		/// <summary>
		/// No answer came: the request may or may not have reached the server, so either password may be the one it uses.
		/// </summary>
		Unknown
	}
}
