namespace NeuroAccessMaui.UI.Pages.Contracts
{
	/// <summary>
	/// How the app checks that it is the user, named as the phone names its check, for texts that say how the user
	/// confirms something. Chosen by <see cref="UnlockCheckRules.Of"/>.
	/// </summary>
	/// <remarks>
	/// Plain .NET without MAUI, so unit tests can link it.
	/// </remarks>
	public enum UnlockCheck
	{
		/// <summary>
		/// Face ID, with the PIN as backup.
		/// </summary>
		FaceId,

		/// <summary>
		/// The face, with the PIN as backup.
		/// </summary>
		Face,

		/// <summary>
		/// The fingerprint, which covers Touch ID, with the PIN as backup.
		/// </summary>
		Fingerprint,

		/// <summary>
		/// The fingerprint or the face, on a phone that doesn't tell which it checks, as Android phones don't, with the PIN as
		/// backup.
		/// </summary>
		FingerprintOrFace,

		/// <summary>
		/// The PIN alone: the phone has no fingerprint or face check, or the user hasn't turned it on for the app.
		/// </summary>
		Pin
	}
}
