using System;
using NeuroAccessMaui.Services.Tag;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// Decides how the binding of fingerprint or face checks to the phone's fingerprints and faces is used: which check unlocks,
	/// what the PIN sheet tells the user, when the PIN makes a new binding, and when a forgotten PIN may be reset.
	/// </summary>
	/// <remarks>
	/// The rules are:
	/// <list type="bullet">
	/// <item>A binding is made at a moment the PIN proves who the user is: when a PIN is set, when the correct PIN is entered and
	/// there is no binding yet, when the user was told the fingerprints or faces changed, and when the user turns biometric
	/// unlock on. On Android it is a Keystore key that the phone deletes for good when a fingerprint or face is added; on an
	/// iPhone it is the state of Touch ID or Face ID at that moment, kept in the Keychain for the stored profile.</item>
	/// <item>The binding lives in the phone's own secure storage, never in the app's database, so it cannot be removed to make
	/// the app think it was never bound. Nothing there means never bound: after a fresh install, or an update from a version
	/// without binding.</item>
	/// <item>With biometric unlock on and a stored PIN, the fingerprint or face only unlocks, and only resets a forgotten PIN,
	/// through a strong check bound to that binding. When the fingerprints or faces have changed, the PIN is asked for instead,
	/// with a note that says why, and the correct PIN makes a new binding.</item>
	/// <item>With biometric unlock on and no binding yet, as right after an update from a version that did not bind, biometric
	/// unlock stays on: the first strong check that succeeds binds the fingerprints and faces on the phone, which are the ones
	/// the earlier version trusted. Until then, a forgotten PIN can be reset with a fresh strong check, which binds too.</item>
	/// <item>With biometric unlock off, the owner's choice stands: a forgotten PIN can be reset by turning biometric unlock on
	/// with a fresh strong check, whatever the binding says.</item>
	/// <item>A phone without hardware for a strong check can never bind, so its weaker check keeps unlocking for ordinary
	/// purposes, as before, but never resets a PIN or signs.</item>
	/// <item>Without a stored PIN nothing can make a binding, so the checks stay as they were, unless a binding was made
	/// before.</item>
	/// </list>
	/// The class holds no state and has no platform code, so it can be unit tested.
	/// </remarks>
	public static class BiometricBindingPolicy
	{
		private const char noteSeparator = '|';

		/// <summary>
		/// Gets the state of the binding from what the phone says.
		/// </summary>
		/// <param name="Check">What the phone says about the binding.</param>
		/// <param name="IsBindingReadable">If what the phone keeps about the binding could be read. When it could not, a phone
		/// that then says it holds no binding counts as changed, not as never bound.</param>
		/// <returns>The state.</returns>
		public static BiometricBindingState GetState(BiometricBindingCheck Check, bool IsBindingReadable)
		{
			return Check switch
			{
				BiometricBindingCheck.Valid => BiometricBindingState.Valid,
				BiometricBindingCheck.Changed => BiometricBindingState.Changed,
				BiometricBindingCheck.NotBound => IsBindingReadable ? BiometricBindingState.Missing : BiometricBindingState.Changed,
				_ => BiometricBindingState.Unavailable
			};
		}

		/// <summary>
		/// Writes the note that keeps a binding for a profile in the phone's secure storage.
		/// </summary>
		/// <param name="ProfileId">The id of the stored profile, or null when none is stored yet.</param>
		/// <param name="Binding">The binding the phone made.</param>
		/// <returns>The note.</returns>
		public static string FormatNote(string? ProfileId, string Binding)
		{
			return (ProfileId ?? string.Empty) + noteSeparator + Binding;
		}

		/// <summary>
		/// Reads the binding from a note, if it was made for the profile stored now. A note made for another profile, as after
		/// the app is installed again on an iPhone, whose Keychain outlives the app, counts as no binding.
		/// </summary>
		/// <param name="Note">The note, or null when there is none.</param>
		/// <param name="ProfileId">The id of the profile stored now, or null when none is stored.</param>
		/// <returns>The binding, or null.</returns>
		public static string? ReadNote(string? Note, string? ProfileId)
		{
			if (string.IsNullOrEmpty(Note))
				return null;

			int Split = Note.IndexOf(noteSeparator);
			if (Split < 0)
				return null;

			string NotedProfile = Note[..Split];
			string Binding = Note[(Split + 1)..];

			if (Binding.Length == 0 || !string.Equals(NotedProfile, ProfileId ?? string.Empty, StringComparison.Ordinal))
				return null;

			return Binding;
		}

		/// <summary>
		/// Gets which fingerprint or face check the app may use now.
		/// </summary>
		/// <param name="Binding">The state of the binding.</param>
		/// <param name="HasPin">If an app PIN is stored.</param>
		/// <param name="BiometricsAvailable">If the phone can check a fingerprint or face now, at any level.</param>
		/// <param name="StrongBiometricsAvailable">If the phone can do a strong check now.</param>
		/// <param name="HasStrongBiometricHardware">If the phone has hardware for a strong check, set up or not.</param>
		/// <returns>The checks that may be used.</returns>
		public static BiometricAccess GetAccess(BiometricBindingState Binding, bool HasPin, bool BiometricsAvailable,
			bool StrongBiometricsAvailable, bool HasStrongBiometricHardware)
		{
			if (Binding == BiometricBindingState.Valid && StrongBiometricsAvailable)
				return BiometricAccess.Bound;

			if (!HasPin)
			{
				// Without a PIN, nothing could make a binding. The checks stay as they were, unless a binding was made before.
				if (Binding != BiometricBindingState.Missing)
					return BiometricAccess.None;

				return new BiometricAccess(BiometricsAvailable, StrongBiometricsAvailable, false);
			}

			if (Binding == BiometricBindingState.Missing)
			{
				// Never bound, as right after an update: biometric unlock stays on, and the first strong check binds.
				if (StrongBiometricsAvailable)
					return BiometricAccess.BindsOnFirstCheck;

				if (!HasStrongBiometricHardware)
					return new BiometricAccess(BiometricsAvailable, false, false);
			}

			return BiometricAccess.None;
		}

		/// <summary>
		/// Gets the note the PIN sheet shows a user with biometric unlock on, when the fingerprint or face cannot be used because
		/// the fingerprints or faces on the phone have changed. A binding the phone cannot check right now gets no note: nothing
		/// is known to have changed. No binding yet gets none either, since the fingerprint or face still works then.
		/// </summary>
		/// <param name="Method">How the user has chosen to unlock the app.</param>
		/// <param name="Binding">The state of the binding.</param>
		/// <param name="HasPin">If an app PIN is stored.</param>
		/// <param name="CanBindNow">If the phone has a strong fingerprint or face set up now, so the PIN can make a new
		/// binding.</param>
		/// <returns>The note, or <see cref="BiometricNotice.None"/>.</returns>
		public static BiometricNotice GetNotice(AuthenticationMethod Method, BiometricBindingState Binding, bool HasPin, bool CanBindNow)
		{
			if (Method != AuthenticationMethod.Fingerprint || !HasPin || !CanBindNow)
				return BiometricNotice.None;

			return Binding == BiometricBindingState.Changed ? BiometricNotice.EnrolmentChanged : BiometricNotice.None;
		}

		/// <summary>
		/// Gets if the correct PIN, or a PIN that was just set, makes a new binding to the fingerprints and faces on the phone
		/// now.
		/// </summary>
		/// <param name="Binding">The state of the binding, read after the PIN was accepted.</param>
		/// <param name="WasToldOfChange">If the user was told, before entering the PIN, that the fingerprints or faces have
		/// changed. It also covers a phone whose key refused a check that succeeded, while the key still looks valid.</param>
		/// <param name="TurnsOnBiometrics">If the PIN confirms turning biometric unlock on or off, or completes a reset that
		/// turned it on.</param>
		/// <param name="CanBindNow">If the phone has a strong fingerprint or face set up now.</param>
		/// <returns>If a new binding is made.</returns>
		public static bool ShouldBindAfterPin(BiometricBindingState Binding, bool WasToldOfChange, bool TurnsOnBiometrics, bool CanBindNow)
		{
			if (!CanBindNow)
				return false;

			if (WasToldOfChange || TurnsOnBiometrics)
				return true;

			return Binding == BiometricBindingState.Missing;
		}

		/// <summary>
		/// Gets if a forgotten PIN may be reset with the fingerprint or face. With biometric unlock on, only with a strong check
		/// bound to fingerprints and faces that have not changed, or, while nothing was bound yet, with a fresh strong check.
		/// With it off, the reset turns it on, and a fresh strong check is enough, whatever the binding says: that is the
		/// owner's choice.
		/// </summary>
		/// <param name="Method">How the user has chosen to unlock the app.</param>
		/// <param name="StrongBiometricsAvailable">If the phone can do a strong check now.</param>
		/// <param name="Binding">The state of the binding.</param>
		/// <returns>If the reset may be offered and started.</returns>
		public static bool MayResetWithBiometrics(AuthenticationMethod Method, bool StrongBiometricsAvailable, BiometricBindingState Binding)
		{
			if (!StrongBiometricsAvailable)
				return false;

			return !UsesBoundCheckForReset(Method) || Binding is BiometricBindingState.Valid or BiometricBindingState.Missing;
		}

		/// <summary>
		/// Gets if the binding decides whether a forgotten PIN may be reset: only while biometric unlock is on.
		/// </summary>
		/// <param name="Method">How the user has chosen to unlock the app.</param>
		/// <returns>If the binding is read before a reset; otherwise a plain strong check is used.</returns>
		public static bool UsesBoundCheckForReset(AuthenticationMethod Method)
		{
			return Method == AuthenticationMethod.Fingerprint;
		}

		/// <summary>
		/// Gets if the strong check that resets a forgotten PIN is bound to the binding: while biometric unlock is on and a
		/// binding was made. Without one yet, as right after an update, it is a plain strong check, and the new PIN binds.
		/// </summary>
		/// <param name="Method">How the user has chosen to unlock the app.</param>
		/// <param name="Binding">The state of the binding.</param>
		/// <returns>If the check is bound; otherwise it is a plain strong check.</returns>
		public static bool UsesBoundCheckForReset(AuthenticationMethod Method, BiometricBindingState Binding)
		{
			return UsesBoundCheckForReset(Method) && Binding != BiometricBindingState.Missing;
		}
	}
}
