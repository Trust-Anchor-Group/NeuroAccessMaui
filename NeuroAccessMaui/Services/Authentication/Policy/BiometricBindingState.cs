namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// Whether the app's fingerprint or face checks are bound to the fingerprints and faces that were on the phone when the user
	/// last proved who they are with the PIN, so a fingerprint or face added later cannot unlock the app or set a new PIN.
	/// </summary>
	public enum BiometricBindingState
	{
		/// <summary>
		/// Bound, and the phone says its fingerprints and faces have not changed since.
		/// </summary>
		Valid,

		/// <summary>
		/// Never bound on this phone, for example right after an update from a version of the app that did not bind.
		/// </summary>
		Missing,

		/// <summary>
		/// Bound, but a fingerprint or face was added since, all were removed, or, on an iPhone, any was added or removed. A
		/// binding that cannot be read counts as this too.
		/// </summary>
		Changed,

		/// <summary>
		/// Bound, but the phone cannot check the binding now, for example because no strong fingerprint or face is set up.
		/// </summary>
		Unavailable
	}
}
