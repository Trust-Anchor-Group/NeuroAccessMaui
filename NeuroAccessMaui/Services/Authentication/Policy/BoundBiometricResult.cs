namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// The result of a fingerprint or face check that is bound to the fingerprints and faces the binding was made for.
	/// </summary>
	public enum BoundBiometricResult
	{
		/// <summary>
		/// A strong check succeeded, with a fingerprint or face the binding was made for.
		/// </summary>
		Verified,

		/// <summary>
		/// The check failed, was cancelled, or could not be shown.
		/// </summary>
		Failed,

		/// <summary>
		/// The fingerprints or faces on the phone have changed since the binding was made, so the check is not trusted, even if
		/// it succeeded.
		/// </summary>
		EnrolmentChanged
	}
}
