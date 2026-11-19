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
	/// <remarks>
	/// With a stored PIN, the fingerprint or face only counts when it is one of those that were on the phone when the PIN last
	/// bound them, see <see cref="BiometricBindingPolicy"/>. When they have changed, the PIN is asked for instead, with a note
	/// that says why, and the correct PIN binds them again.
	/// </remarks>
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
		/// the fingerprint or face is asked for first, with the PIN as backup. Signing, sharing, transferring or revoking the
		/// identity, withdrawing or deleting a contract, and setting a new PIN, always need a fresh PIN or a fresh strong
		/// fingerprint or face check, whatever <paramref name="Force"/> says. One prompt runs at a time; a request that waits
		/// more than two minutes is refused.
		/// </summary>
		/// <param name="Purpose">Why the user is asked. It decides the texts, and whether only the PIN or a strong check is
		/// accepted.</param>
		/// <param name="Force">If the user is asked even if a prompt succeeded in the last few minutes.</param>
		/// <returns>If the user confirmed who they are.</returns>
		Task<bool> AuthenticateUserAsync(AuthenticationPurpose Purpose, bool Force = false);

		/// <summary>
		/// Asks the user to confirm who they are, as <see cref="AuthenticateUserAsync(AuthenticationPurpose, bool)"/> does, and
		/// shows what they confirm: the PIN sheet shows <paramref name="Details"/> under its title, and the phone's fingerprint
		/// or face prompt shows it too. Callers that move money pass it for every such action.
		/// </summary>
		/// <param name="Purpose">Why the user is asked. It decides the texts, and whether only the PIN or a strong check is
		/// accepted.</param>
		/// <param name="Force">If the user is asked even if a prompt succeeded in the last few minutes.</param>
		/// <param name="Details">One short localized line, written by the caller, that says what the user confirms, such as
		/// "Send 1 250,50 EUR to Alice". It is cleaned before it is shown (see <see cref="ConfirmationDetails"/>): line breaks
		/// and control characters become spaces, characters that change the direction of text are removed, and it is cut at
		/// <see cref="ConfirmationDetails.MaxLength"/> characters. With null, or only white space, nothing more is shown.</param>
		/// <returns>If the user confirmed who they are.</returns>
		Task<bool> AuthenticateUserAsync(AuthenticationPurpose Purpose, bool Force, string? Details);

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
		/// Gets whether the app is locked, or else what more wrong PINs lead to if the user keeps trying now, for the message
		/// shown after a wrong PIN.
		/// </summary>
		/// <returns>The outlook.</returns>
		Task<PinAttemptOutlook> GetPinAttemptOutlookAsync();

		/// <summary>
		/// Gets what the page for a forgotten PIN offers right now. It needs a phone that can do a strong check. With biometric
		/// unlock off, turning it on to reset is always offered; with it on, a reset only while the fingerprints and faces are
		/// the ones the PIN last bound.
		/// </summary>
		/// <returns>The offer.</returns>
		Task<PinResetOffer> GetPinResetOfferAsync();

		/// <summary>
		/// Gets if the PIN sheet links to the page for a forgotten PIN.
		/// </summary>
		bool OffersForgotPin { get; }

		/// <summary>
		/// Gets if the phone unlocks with the face rather than a fingerprint, as far as it can tell, so texts can name it.
		/// </summary>
		bool UsesFaceBiometrics { get; }

		/// <summary>
		/// Resets a forgotten PIN: verifies the user with a strong fingerprint or face check at this moment, closes open popups
		/// and takes the user to define a new PIN. With biometric unlock on, the check is bound to the fingerprints and faces the
		/// PIN last bound; with it off, a plain strong check turns it on. When the new PIN is set, biometric unlock is turned on,
		/// the fingerprints and faces on the phone are bound, and the wrong PINs and lock, also a lock for good, are cleared.
		/// Until then nothing changes. The user's identity is kept.
		/// </summary>
		/// <returns>true if the user was verified and is being taken to define a new PIN; otherwise false.</returns>
		Task<bool> ResetForgottenPinAsync();

		/// <summary>
		/// Completes a pending reset of a forgotten PIN, and binds the fingerprints and faces on the phone if they were never
		/// bound. The step that defines a PIN calls it right after the new PIN is set, whatever its value: biometric unlock is
		/// turned on and saved together with the new PIN, the stored profile is read back to check that it holds the new PIN, and
		/// only then is the lock cleared. Without a pending reset it only binds. It never throws; a failure leaves the lock in
		/// place, and a later lock check finishes the reset once the PIN is stored.
		/// </summary>
		/// <returns>A task that completes when the reset is completed, or found not pending.</returns>
		Task CompletePinResetAsync();
	}
}
