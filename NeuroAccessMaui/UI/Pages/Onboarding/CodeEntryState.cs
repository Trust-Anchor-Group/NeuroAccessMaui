namespace NeuroAccessMaui.UI.Pages.Onboarding
{
	/// <summary>
	/// Where the entry of a code sent by text message or email stands.
	/// </summary>
	public enum CodeEntryState
	{
		/// <summary>
		/// The user types the code.
		/// </summary>
		Entering,

		/// <summary>
		/// The code is being checked.
		/// </summary>
		Checking,

		/// <summary>
		/// The code was right.
		/// </summary>
		Accepted,

		/// <summary>
		/// The code was wrong. A code counts as used once it has been tried, so a new code is needed.
		/// </summary>
		Wrong,

		/// <summary>
		/// No code was waiting: it was too old, or had already been used. A new code is needed.
		/// </summary>
		Expired,

		/// <summary>
		/// The code couldn't be checked, for example without a connection. The user can try again.
		/// </summary>
		Failed
	}
}
