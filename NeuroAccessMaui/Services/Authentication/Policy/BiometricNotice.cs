namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// The note on the PIN sheet that tells a user with biometric unlock on why the PIN is asked for instead.
	/// </summary>
	public enum BiometricNotice
	{
		/// <summary>
		/// No note.
		/// </summary>
		None,

		/// <summary>
		/// The fingerprints or faces on the phone have changed, so the PIN is needed this time, and then they work again.
		/// </summary>
		EnrolmentChanged,

		/// <summary>
		/// The PIN is needed once to keep using the fingerprint or face, for example right after an update.
		/// </summary>
		ConfirmPinOnce
	}
}
