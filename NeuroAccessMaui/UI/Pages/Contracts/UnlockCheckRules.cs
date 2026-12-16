using NeuroAccessMaui.Services;

namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// Names the check the app makes when the user confirms something, as the phone names it: Face ID, the face, the
	/// fingerprint, both where the phone doesn't tell which, or the PIN alone.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it. The one place that maps the phone's
	/// <see cref="BiometricMethod"/> to the words used for it.
	/// </remarks>
	public static class UnlockCheckRules
	{
		/// <summary>
		/// Names the check the app makes.
		/// </summary>
		/// <param name="Method">The fingerprint or face check the phone has.</param>
		/// <param name="IsBiometricUnlockOn">If the user has turned on the fingerprint or face for the app, and the phone can
		/// use it.</param>
		/// <returns>The check.</returns>
		public static UnlockCheck Of(BiometricMethod Method, bool IsBiometricUnlockOn)
		{
			if (!IsBiometricUnlockOn)
				return UnlockCheck.Pin;

			return Method switch
			{
				BiometricMethod.FaceId => UnlockCheck.FaceId,
				BiometricMethod.Face => UnlockCheck.Face,
				BiometricMethod.Fingerprint or BiometricMethod.TouchId => UnlockCheck.Fingerprint,
				BiometricMethod.None => UnlockCheck.Pin,
				_ => UnlockCheck.FingerprintOrFace
			};
		}
	}
}
