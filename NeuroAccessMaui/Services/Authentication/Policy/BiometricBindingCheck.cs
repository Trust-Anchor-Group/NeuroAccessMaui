namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// What the phone says about a stored binding, without asking for a fingerprint or face.
	/// </summary>
	public enum BiometricBindingCheck
	{
		/// <summary>
		/// The fingerprints and faces on the phone are the ones the binding was made for.
		/// </summary>
		Valid,

		/// <summary>
		/// They have changed since the binding was made, or the binding no longer exists on the phone.
		/// </summary>
		Changed,

		/// <summary>
		/// The phone cannot tell now, for example because no strong fingerprint or face is set up.
		/// </summary>
		Unavailable,

		/// <summary>
		/// No binding was ever made on this phone for the stored profile: no Keystore key on Android, and no binding kept for
		/// the profile on iOS.
		/// </summary>
		NotBound
	}
}
