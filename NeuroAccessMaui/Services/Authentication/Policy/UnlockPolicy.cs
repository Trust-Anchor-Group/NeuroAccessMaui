using System;
using NeuroAccessMaui.Services.Tag;

namespace NeuroAccessMaui.Services.Authentication.Policy
{
	/// <summary>
	/// Decides how the app confirms who the user is: which unlock method to use, what follows a biometric check, what a
	/// confirmation clears, what the PIN sheet offers, when a forgotten PIN may be reset, and how a lock is described.
	/// </summary>
	/// <remarks>
	/// The rules are:
	/// <list type="bullet">
	/// <item>When biometric unlock is on, the fingerprint or face is asked for first, with the PIN as backup. Which checks may be
	/// used depends on the binding to the phone's fingerprints and faces, see <see cref="BiometricBindingPolicy"/>.</item>
	/// <item>Everything that signs with the user's keys, shares, transfers or revokes the identity, pays, withdraws or deletes a
	/// contract, or sets a new PIN needs a fresh PIN or a fresh strong fingerprint or face check every time: never the few
	/// minutes after the last check, a weak check or a missing PIN.</item>
	/// <item>A check whose strength is not known counts as weak. A weak check may grant an ordinary purpose, also during a timed
	/// lock, but never a strong purpose, and it never clears wrong PINs or a lock. Only the PIN or a strong check clears wrong
	/// PINs and a timed lock; only a reset after a strong check clears a lock for good or a lock record that cannot be
	/// read.</item>
	/// <item>While the app is locked in any way, no PIN is compared. During a lock for good, or while the lock record cannot be
	/// read, no biometric check is offered either. Without a stored PIN there is no backup: only a strong check can lead to
	/// defining a new PIN, and nothing is granted.</item>
	/// </list>
	/// The lock after wrong PINs is decided by <see cref="PinLockoutRules"/>. The class holds no state and has no platform
	/// code, so it can be unit tested.
	/// </remarks>
	public static class UnlockPolicy
	{
		/// <summary>
		/// Gets if a purpose needs a fresh PIN or a fresh strong biometric check: anything that signs with the user's keys (contracts,
		/// petitions, applications, peer reviews, payments), lets someone connect to, read or control one of the user's things,
		/// shares or transfers the identity, hands out a signed payment, sets a new PIN, or can't be undone and affects the identity
		/// or other parties: revoking the identity, reporting it as compromised, revoking an ID application, and withdrawing or
		/// deleting a contract.
		/// </summary>
		/// <param name="Purpose">Why the user is asked to confirm who they are.</param>
		/// <returns>If only the PIN or a strong biometric check, asked for now, is accepted.</returns>
		public static bool RequiresStrongConfirmation(AuthenticationPurpose Purpose)
		{
			return Purpose switch
			{
				AuthenticationPurpose.SignContract or
				AuthenticationPurpose.SignPetition or
				AuthenticationPurpose.SignApplication or
				AuthenticationPurpose.RequestPeerReview or
				AuthenticationPurpose.AnswerThingAccess or
				AuthenticationPurpose.ShareIdentity or
				AuthenticationPurpose.TagSignature or
				AuthenticationPurpose.PetitionForSignatureReceived or
				AuthenticationPurpose.AcceptPeerReview or
				AuthenticationPurpose.DeclinePeerReview or
				AuthenticationPurpose.AuthenticateReviewer or
				AuthenticationPurpose.AcceptPetitionRequest or
				AuthenticationPurpose.ProposeContract or
				AuthenticationPurpose.PetitionIdentity or
				AuthenticationPurpose.TransferIdentity or
				AuthenticationPurpose.PayOnline or
				AuthenticationPurpose.PayOffline or
				AuthenticationPurpose.SendPayment or
				AuthenticationPurpose.ShowUriAsQr or
				AuthenticationPurpose.ChangePassword or
				AuthenticationPurpose.RevokeIdentity or
				AuthenticationPurpose.ReportAsCompromized or
				AuthenticationPurpose.RevokeApplication or
				AuthenticationPurpose.ObsoleteContract or
				AuthenticationPurpose.DeleteContract => true,
				_ => false
			};
		}

		/// <summary>
		/// Chooses how to ask the user to confirm who they are. A phone that cannot check a fingerprint or face right now, for
		/// example after too many tries, only changes this request; the user's chosen method stays as it is.
		/// </summary>
		/// <param name="Method">How the user has chosen to unlock the app.</param>
		/// <param name="BiometricsAvailable">If the phone can check a fingerprint or face now, at any level.</param>
		/// <param name="StrongBiometricsAvailable">If the phone can confirm a strong check now. Unknown counts as no.</param>
		/// <param name="HasPin">If an app PIN is stored.</param>
		/// <param name="RequiresStrongConfirmation">If the purpose only accepts the PIN or a strong check, see
		/// <see cref="RequiresStrongConfirmation(AuthenticationPurpose)"/>.</param>
		/// <returns>The method to use first.</returns>
		public static UnlockMethod ChooseMethod(AuthenticationMethod Method, bool BiometricsAvailable, bool StrongBiometricsAvailable,
			bool HasPin, bool RequiresStrongConfirmation)
		{
			if (HasPin)
			{
				if (Method != AuthenticationMethod.Fingerprint || !BiometricsAvailable)
					return UnlockMethod.Pin;

				if (!RequiresStrongConfirmation)
					return UnlockMethod.Biometrics;

				return StrongBiometricsAvailable ? UnlockMethod.StrongBiometrics : UnlockMethod.Pin;
			}

			// There is no PIN to fall back on, so only a strong check may lead to defining one.
			if (StrongBiometricsAvailable)
				return UnlockMethod.StrongBiometrics;

			if (Method == AuthenticationMethod.Fingerprint && BiometricsAvailable && !RequiresStrongConfirmation)
				return UnlockMethod.Biometrics;

			return UnlockMethod.None;
		}

		/// <summary>
		/// Chooses how to ask for the PIN itself, for a caller that needs it, such as an identity transfer. A biometric check
		/// cannot give the PIN, so without a stored PIN only a strong check is used, and only to define a new PIN.
		/// </summary>
		/// <param name="HasPin">If an app PIN is stored.</param>
		/// <param name="StrongBiometricsAvailable">If the phone can confirm a strong check now. Unknown counts as no.</param>
		/// <returns>The method.</returns>
		public static UnlockMethod ChoosePinEntryMethod(bool HasPin, bool StrongBiometricsAvailable)
		{
			if (HasPin)
				return UnlockMethod.Pin;

			return StrongBiometricsAvailable ? UnlockMethod.StrongBiometrics : UnlockMethod.None;
		}

		/// <summary>
		/// Gets if a PIN entry result may be handed to a caller that needs the PIN. An empty result never may.
		/// </summary>
		/// <param name="Result">The result.</param>
		/// <returns>If it is a PIN the user entered.</returns>
		public static bool IsUsablePin(string? Result)
		{
			return !string.IsNullOrEmpty(Result);
		}

		/// <summary>
		/// Decides what follows the phone's fingerprint or face check.
		/// </summary>
		/// <param name="Succeeded">If the check succeeded.</param>
		/// <param name="WasStrong">If the check was at the strong level only.</param>
		/// <param name="HasPin">If an app PIN is stored.</param>
		/// <returns>The outcome.</returns>
		public static UnlockOutcome AfterBiometrics(bool Succeeded, bool WasStrong, bool HasPin)
		{
			if (!Succeeded)
				return HasPin ? UnlockOutcome.AskPin : UnlockOutcome.Denied;

			if (HasPin || !WasStrong)
				return UnlockOutcome.Granted;

			return UnlockOutcome.DefineNewPin;
		}

		/// <summary>
		/// Gets if a confirmation clears the wrong PINs and a timed lock. A weak check may grant what was asked, but never
		/// clears them, or a weak face check would give unlimited PIN guesses.
		/// </summary>
		/// <param name="Kind">How the user confirmed who they are.</param>
		/// <returns>If the wrong PINs and a timed lock are cleared. A lock for good is never cleared by this.</returns>
		public static bool ClearsFailures(ConfirmationKind Kind)
		{
			return Kind is ConfirmationKind.Pin or ConfirmationKind.StrongBiometrics;
		}

		/// <summary>
		/// Gets if a PIN may be compared now. While the app is locked in any way, it never is, and the attempt is not counted.
		/// </summary>
		/// <param name="Lock">The lock status.</param>
		/// <returns>If the PIN may be compared.</returns>
		public static bool MayComparePin(PinLockoutStatus Lock)
		{
			return !Lock.IsLocked;
		}

		/// <summary>
		/// Gets if a fingerprint or face check may be offered now. During a lock for good, or while the lock record cannot be
		/// read, it is not: only a reset after a strong check, which writes a new record, ends those.
		/// </summary>
		/// <param name="Lock">The lock status.</param>
		/// <returns>If biometrics may be offered.</returns>
		public static bool MayUseBiometrics(PinLockoutStatus Lock)
		{
			return !Lock.IsBlockedForever && !Lock.IsUnreadable;
		}

		/// <summary>
		/// Gets the stricter of two lock statuses: a lock for good, then a record that cannot be read, then the later end of a
		/// timed lock. Used so no lock ends earlier than either record says.
		/// </summary>
		/// <param name="First">One status.</param>
		/// <param name="Second">The other status.</param>
		/// <returns>The stricter status.</returns>
		public static PinLockoutStatus StricterOf(PinLockoutStatus First, PinLockoutStatus Second)
		{
			if (First.IsBlockedForever || Second.IsBlockedForever)
				return PinLockoutStatus.Forever;

			if (First.IsUnreadable || Second.IsUnreadable)
				return PinLockoutStatus.Unreadable;

			if (!First.IsLocked)
				return Second;

			if (!Second.IsLocked)
				return First;

			return (First.LockedUntil ?? DateTime.MaxValue) >= (Second.LockedUntil ?? DateTime.MaxValue) ? First : Second;
		}

		/// <summary>
		/// Gets if the few minutes after the last confirmation may spare a new prompt. Never while the app is locked.
		/// </summary>
		/// <param name="Lock">The lock status.</param>
		/// <returns>If the window may be used.</returns>
		public static bool MayRideWindow(PinLockoutStatus Lock)
		{
			return !Lock.IsLocked;
		}

		/// <summary>
		/// Gets if the PIN sheet offers to use the fingerprint or face instead.
		/// </summary>
		/// <param name="Method">How the user has chosen to unlock the app.</param>
		/// <param name="BiometricsAvailable">If the phone can check a fingerprint or face now, at any level.</param>
		/// <param name="StrongBiometricsAvailable">If the phone can confirm a strong check now.</param>
		/// <param name="RequiresStrongConfirmation">If the purpose only accepts the PIN or a strong check.</param>
		/// <returns>If the sheet shows the biometric button.</returns>
		public static bool OffersBiometricsOnPinSheet(AuthenticationMethod Method, bool BiometricsAvailable, bool StrongBiometricsAvailable,
			bool RequiresStrongConfirmation)
		{
			if (Method != AuthenticationMethod.Fingerprint)
				return false;

			return RequiresStrongConfirmation ? StrongBiometricsAvailable : BiometricsAvailable;
		}

		/// <summary>
		/// Chooses what the page for a forgotten PIN offers. With biometric unlock off, turning it on with a fresh strong check
		/// is always offered, whatever the binding says: that is the owner's choice. With it on, a reset is only offered while
		/// the fingerprints and faces on the phone are the ones bound when the PIN last proved who the user is, see
		/// <see cref="BiometricBindingPolicy"/>.
		/// </summary>
		/// <param name="Method">How the user has chosen to unlock the app.</param>
		/// <param name="StrongBiometricsAvailable">If the phone can confirm a strong check now.</param>
		/// <param name="Binding">The state of the binding to the phone's fingerprints and faces.</param>
		/// <returns>The offer.</returns>
		public static PinResetOffer ChooseResetOffer(AuthenticationMethod Method, bool StrongBiometricsAvailable, BiometricBindingState Binding)
		{
			if (!StrongBiometricsAvailable)
				return PinResetOffer.AddBiometricsFirst;

			if (!BiometricBindingPolicy.UsesBoundCheckForReset(Method))
				return PinResetOffer.TurnOnBiometricsAndReset;

			return Binding switch
			{
				BiometricBindingState.Valid => PinResetOffer.ResetWithBiometrics,
				BiometricBindingState.Missing => PinResetOffer.UnlockWithPinFirst,
				_ => PinResetOffer.BiometricsChanged
			};
		}

		/// <summary>
		/// Gets if the PIN sheet links to the page for a forgotten PIN: only on phones with hardware for a strong check,
		/// whether or not a fingerprint or face is enrolled.
		/// </summary>
		/// <param name="StrongBiometricsAvailable">If the phone can confirm a strong check now.</param>
		/// <param name="HasStrongBiometricHardware">If the phone has hardware for a strong check, enrolled or not.</param>
		/// <returns>If the link is shown.</returns>
		public static bool OffersForgotPin(bool StrongBiometricsAvailable, bool HasStrongBiometricHardware)
		{
			return StrongBiometricsAvailable || HasStrongBiometricHardware;
		}

		/// <summary>
		/// Gets if a forgotten PIN may be reset. Only a strong biometric check that succeeded just now allows it, bound to the
		/// fingerprints and faces that were on the phone when the PIN last proved who the user is.
		/// </summary>
		/// <param name="StrongBiometricsAvailable">If the phone could confirm a strong check.</param>
		/// <param name="StrongBiometricsVerifiedNow">If a bound strong check succeeded just now, for this reset.</param>
		/// <returns>If the user may set a new PIN without the old one.</returns>
		public static bool MayResetPin(bool StrongBiometricsAvailable, bool StrongBiometricsVerifiedNow)
		{
			return StrongBiometricsAvailable && StrongBiometricsVerifiedNow;
		}

		/// <summary>
		/// Gets the kind of prompt for a purpose, which decides its texts.
		/// </summary>
		/// <param name="Purpose">Why the user is asked to confirm who they are.</param>
		/// <returns><see cref="AuthenticationPromptKind.Sign"/> when the user signs something, otherwise
		/// <see cref="AuthenticationPromptKind.Unlock"/>.</returns>
		public static AuthenticationPromptKind GetPromptKind(AuthenticationPurpose Purpose)
		{
			return Purpose switch
			{
				AuthenticationPurpose.SignContract or
				AuthenticationPurpose.SignPetition or
				AuthenticationPurpose.SignApplication or
				AuthenticationPurpose.RequestPeerReview or
				AuthenticationPurpose.TagSignature or
				AuthenticationPurpose.PetitionForSignatureReceived or
				AuthenticationPurpose.AcceptPeerReview or
				AuthenticationPurpose.DeclinePeerReview or
				AuthenticationPurpose.AuthenticateReviewer or
				AuthenticationPurpose.AcceptPetitionRequest or
				AuthenticationPurpose.ProposeContract or
				AuthenticationPurpose.PayOnline or
				AuthenticationPurpose.PayOffline or
				AuthenticationPurpose.SendPayment => AuthenticationPromptKind.Sign,
				_ => AuthenticationPromptKind.Unlock
			};
		}

		/// <summary>
		/// Gets if the user must confirm who they are again, or if the last confirmation still holds. The window is fixed: it
		/// starts when a prompt succeeds and is not moved by later requests.
		/// </summary>
		/// <param name="Now">The current time, in UTC.</param>
		/// <param name="LastAuthentication">When a prompt last succeeded, in UTC.</param>
		/// <param name="Window">How long a confirmation holds.</param>
		/// <param name="Force">If the caller always wants a new confirmation.</param>
		/// <param name="Purpose">Why the user is asked. A purpose that needs a strong confirmation is always asked.</param>
		/// <returns>If the user must be asked.</returns>
		public static bool NeedsAuthentication(DateTime Now, DateTime LastAuthentication, TimeSpan Window, bool Force,
			AuthenticationPurpose Purpose)
		{
			if (Force || RequiresStrongConfirmation(Purpose))
				return true;

			// A clock that went back never extends the window.
			if (Now < LastAuthentication)
				return true;

			return Now - LastAuthentication > Window;
		}

		/// <summary>
		/// Describes the lockout state, for the message that tells the user when they can try again.
		/// </summary>
		/// <param name="EarliestLogin">When the user may enter the PIN again, in local time, <see cref="DateTime.MaxValue"/> for
		/// never, or null if they may do so now.</param>
		/// <param name="Today">Today's date, in local time.</param>
		/// <returns>The state.</returns>
		public static PinLockState DescribeLock(DateTime? EarliestLogin, DateTime Today)
		{
			if (EarliestLogin is null)
				return PinLockState.NotLocked;

			if (EarliestLogin.Value == DateTime.MaxValue)
				return PinLockState.LockedForever;

			DateTime Day = EarliestLogin.Value.Date;
			DateTime TodayDate = Today.Date;

			if (Day <= TodayDate)
				return PinLockState.LockedUntilLaterToday;

			if (Day == TodayDate.AddDays(1))
				return PinLockState.LockedUntilTomorrow;

			return PinLockState.LockedUntilLaterDate;
		}
	}
}
