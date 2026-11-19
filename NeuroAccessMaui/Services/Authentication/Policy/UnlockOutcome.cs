namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// What happens after the phone's fingerprint or face check.
	/// </summary>
	public enum UnlockOutcome
	{
		/// <summary>
		/// The user has confirmed who they are.
		/// </summary>
		Granted,

		/// <summary>
		/// The check failed or was cancelled, so the app asks for the PIN.
		/// </summary>
		AskPin,

		/// <summary>
		/// A strong check succeeded and no PIN is stored, so the user defines a new PIN. The request itself is not granted.
		/// </summary>
		DefineNewPin,

		/// <summary>
		/// The check failed or was cancelled and there is no PIN to fall back on, so the request is refused.
		/// </summary>
		Denied
	}
}
