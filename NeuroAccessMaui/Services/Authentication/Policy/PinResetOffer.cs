namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// What the page for a forgotten PIN offers the user.
	/// </summary>
	public enum PinResetOffer
	{
		/// <summary>
		/// Biometric unlock is off. A fresh strong fingerprint or face check turns it on, and the user then sets a new PIN. The
		/// binding does not matter here.
		/// </summary>
		TurnOnBiometricsAndReset,

		/// <summary>
		/// Biometric unlock is on. A strong fingerprint or face check bound to the fingerprints and faces the PIN last bound lets
		/// the user set a new PIN.
		/// </summary>
		ResetWithBiometrics,

		/// <summary>
		/// The phone has no strong fingerprint or face set up, so the user must add one in the phone's settings first.
		/// </summary>
		AddBiometricsFirst,

		/// <summary>
		/// Biometric unlock is on, and the fingerprints or faces on the phone have changed since the PIN last bound them, so
		/// they cannot set a new PIN.
		/// </summary>
		BiometricsChanged,

		/// <summary>
		/// Biometric unlock is on, and the fingerprints and faces on the phone have not been bound by the PIN yet, for example
		/// right after an update, so they cannot set a new PIN until the app has been unlocked with the PIN once.
		/// </summary>
		UnlockWithPinFirst
	}
}
