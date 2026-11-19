namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// How the app asks the user to confirm who they are.
	/// </summary>
	public enum UnlockMethod
	{
		/// <summary>
		/// The phone's fingerprint or face check, at the level the phone allows for unlocking apps. It counts as weak.
		/// </summary>
		Biometrics,

		/// <summary>
		/// The phone's fingerprint or face check at the strong (class 3) level only, with no fallback to a weaker check or to
		/// the phone's own PIN, pattern or password.
		/// </summary>
		StrongBiometrics,

		/// <summary>
		/// The app PIN.
		/// </summary>
		Pin,

		/// <summary>
		/// Nothing can confirm who the user is now, so the request is refused.
		/// </summary>
		None
	}
}
