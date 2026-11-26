namespace NeuroAccessMaui.Services.Xmpp
{
	/// <summary>
	/// The server's answer to a request to change the account's password, and why, for the log.
	/// </summary>
	/// <param name="Answer">How the server answered.</param>
	/// <param name="Reason">The error the answer carried, or an empty string. It never holds a password.</param>
	public sealed class PasswordChangeResult(PasswordChangeAnswer Answer, string Reason)
	{
		/// <summary>
		/// How the server answered.
		/// </summary>
		public PasswordChangeAnswer Answer { get; } = Answer;

		/// <summary>
		/// The error the answer carried, or an empty string.
		/// </summary>
		public string Reason { get; } = Reason;
	}
}
