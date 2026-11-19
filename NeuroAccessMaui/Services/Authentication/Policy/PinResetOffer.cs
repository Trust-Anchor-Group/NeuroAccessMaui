namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// What the page for a forgotten PIN offers the user.
	/// </summary>
	public enum PinResetOffer
	{
		/// <summary>
		/// Biometric unlock is off. A strong fingerprint or face check turns it on, and the user then sets a new PIN.
		/// </summary>
		TurnOnBiometricsAndReset,

		/// <summary>
		/// Biometric unlock is on. A strong fingerprint or face check lets the user set a new PIN.
		/// </summary>
		ResetWithBiometrics,

		/// <summary>
		/// The phone has no strong fingerprint or face set up, so the user must add one in the phone's settings first.
		/// </summary>
		AddBiometricsFirst
	}
}
