namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// How the user confirmed who they are.
	/// </summary>
	public enum ConfirmationKind
	{
		/// <summary>
		/// The correct app PIN.
		/// </summary>
		Pin,

		/// <summary>
		/// The phone's fingerprint or face check at a level the app cannot tell is strong. Any check whose strength is unknown
		/// counts as this.
		/// </summary>
		WeakBiometrics,

		/// <summary>
		/// The phone's fingerprint or face check at the strong (class 3) level only.
		/// </summary>
		StrongBiometrics
	}
}
