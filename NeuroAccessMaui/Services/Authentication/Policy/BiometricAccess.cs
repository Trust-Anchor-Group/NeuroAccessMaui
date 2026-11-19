namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// Which fingerprint or face check the app may use now, from the binding and what the phone can do.
	/// </summary>
	/// <param name="Available">If a check may be used for an ordinary purpose.</param>
	/// <param name="StrongAvailable">If a strong check may be used, also for a purpose that needs one.</param>
	/// <param name="IsBound">If the check is bound to the fingerprints and faces the binding was made for. A bound check is always
	/// strong.</param>
	public readonly record struct BiometricAccess(bool Available, bool StrongAvailable, bool IsBound)
	{
		/// <summary>
		/// No fingerprint or face check may be used now.
		/// </summary>
		public static BiometricAccess None => new(false, false, false);

		/// <summary>
		/// A strong check bound to the fingerprints and faces the binding was made for, for every purpose.
		/// </summary>
		public static BiometricAccess Bound => new(true, true, true);
	}
}
