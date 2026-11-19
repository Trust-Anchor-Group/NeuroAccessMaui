using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NeuroAccessMaui.Services.Authentication.Policy;
using Waher.Runtime.Inventory;

namespace NeuroAccessMaui.Services.Authentication
{
	/// <summary>
	/// The one path for confirming who the user is, with the fingerprint or face or with the app PIN: before sensitive actions,
	/// when signing, and when a forgotten PIN is reset. It also counts wrong PINs and blocks the user after too many.
	/// </summary>
	[DefaultImplementation(typeof(AuthenticationService))]
	public interface IAuthenticationService : IDisposable, IAsyncDisposable
	{
		/// <summary>
		/// Asks the user for the app PIN, for a caller that needs the PIN itself, such as an identity transfer. The lock is
		/// checked first, and the fingerprint or face is never accepted instead. Without a stored PIN, nothing is returned: a
		/// strong fingerprint or face check, where the phone has one, leads to defining a new PIN, and otherwise the user is told
		/// what they can do.
		/// </summary>
		/// <param name="Purpose">Why the user is asked.</param>
		/// <returns>The PIN the user entered, or null if the user cancelled, the app is locked, or no PIN is stored. Never an
		/// empty string.</returns>
		Task<string?> InputPasswordAsync(AuthenticationPurpose Purpose);

		/// <summary>
		/// Asks the user to confirm who they are, unless a prompt succeeded in the last few minutes. When biometric unlock is on,
		/// the fingerprint or face is asked for first, with the PIN as backup. Signing, sharing or transferring the identity, and
		/// setting a new PIN, always need a fresh PIN or a fresh strong fingerprint or face check, whatever
		/// <paramref name="Force"/> says. One prompt runs at a time; a request that waits more than two minutes is refused.
		/// </summary>
		/// <param name="Purpose">Why the user is asked. It decides the texts, and whether only the PIN or a strong check is
		/// accepted.</param>
		/// <param name="Force">If the user is asked even if a prompt succeeded in the last few minutes.</param>
		/// <returns>If the user confirmed who they are.</returns>
		Task<bool> AuthenticateUserAsync(AuthenticationPurpose Purpose, bool Force = false);

		/// <summary>
		/// Checks if the user is blocked from authenticating after too many wrong PINs, and shows UI as needed: when they can
		/// try again, and a reset after a strong fingerprint or face check where the phone has one.
		/// </summary>
		/// <returns>true if the user is blocked; otherwise false.</returns>
		Task<bool> CheckUserBlockingAsync();

		/// <summary>
		/// Checks a PIN. A correct PIN resets the count of wrong PINs; a wrong one adds to it. While the app is locked, the PIN
		/// is not compared or counted, and false is returned.
		/// </summary>
		/// <param name="Password">The PIN the user entered.</param>
		/// <returns>If the PIN is correct.</returns>
		Task<bool> CheckPasswordAndUnblockUserAsync(string Password);

		/// <summary>
		/// Gets the number of wrong PINs entered since the PIN was last accepted.
		/// </summary>
		/// <returns>The number of wrong PINs.</returns>
		Task<long> GetCurrentPasswordCounterAsync();

		/// <summary>
		/// Asks for the fingerprint or face from the PIN sheet, when biometric unlock is on. Only a strong check is accepted
		/// when the purpose lets the user set a new PIN.
		/// </summary>
		/// <param name="Purpose">Why the user is asked.</param>
		/// <returns>If the user confirmed who they are.</returns>
		Task<bool> AuthenticateWithBiometricsAsync(AuthenticationPurpose Purpose);

		/// <summary>
		/// Gets whether the app is locked, or else what more wrong PINs lead to if the user keeps trying now, for the message
		/// shown after a wrong PIN.
		/// </summary>
		/// <returns>The outlook.</returns>
		Task<PinAttemptOutlook> GetPinAttemptOutlookAsync();

		/// <summary>
		/// Gets what the page for a forgotten PIN offers right now.
		/// </summary>
		/// <returns>The offer.</returns>
		PinResetOffer GetPinResetOffer();

		/// <summary>
		/// Gets if the PIN sheet links to the page for a forgotten PIN.
		/// </summary>
		bool OffersForgotPin { get; }

		/// <summary>
		/// Gets if the phone unlocks with the face rather than a fingerprint, as far as it can tell, so texts can name it.
		/// </summary>
		bool UsesFaceBiometrics { get; }

		/// <summary>
		/// Gets whether a forgotten PIN can be reset now, by verifying the user with a strong fingerprint or face check.
		/// </summary>
		/// <remarks>
		/// This only depends on the phone having a strong biometric set up, not on the user having turned on biometric unlock
		/// in the app.
		/// </remarks>
		bool CanResetPinWithBiometrics { get; }

		/// <summary>
		/// Resets a forgotten PIN: verifies the user with a strong fingerprint or face check at this moment, closes open popups
		/// and takes the user to define a new PIN. When the new PIN is set, biometric unlock is turned on and the wrong PINs and
		/// lock, also a lock for good, are cleared. Until then nothing changes. The user's identity is kept.
		/// </summary>
		/// <returns>true if the user was verified and is being taken to define a new PIN; otherwise false.</returns>
		Task<bool> ResetForgottenPinAsync();

		/// <summary>
		/// Completes a pending reset of a forgotten PIN. The step that defines a PIN calls it right after the new PIN is set,
		/// whatever its value: biometric unlock is turned on and saved together with the new PIN, the stored profile is read back
		/// to check that it holds the new PIN, and only then is the lock cleared. Without a pending reset it does nothing. It
		/// never throws; a failure leaves the lock in place, and a later lock check finishes the reset once the PIN is stored.
		/// </summary>
		/// <returns>A task that completes when the reset is completed, or found not pending.</returns>
		Task CompletePinResetAsync();
	}
}
