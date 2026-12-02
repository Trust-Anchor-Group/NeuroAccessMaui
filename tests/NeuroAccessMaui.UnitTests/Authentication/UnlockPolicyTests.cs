using NeuroAccessMaui.Services.Authentication.Policy;
using NeuroAccessMaui.Services.Tag;

namespace NeuroAccessMaui.UnitTests.Authentication;

/// <summary>Checks the decisions behind unlocking, signing and resetting a forgotten PIN.</summary>
[TestClass, TestCategory("Unit")]
public sealed class UnlockPolicyTests
{
	private static readonly AuthenticationPurpose[] strongPurposes =
	[
		AuthenticationPurpose.SignContract,
		AuthenticationPurpose.SignPetition,
		AuthenticationPurpose.SignApplication,
		AuthenticationPurpose.RequestPeerReview,
		AuthenticationPurpose.AnswerThingAccess,
		AuthenticationPurpose.ShareIdentity,
		AuthenticationPurpose.TagSignature,
		AuthenticationPurpose.PetitionForSignatureReceived,
		AuthenticationPurpose.AcceptPeerReview,
		AuthenticationPurpose.DeclinePeerReview,
		AuthenticationPurpose.AuthenticateReviewer,
		AuthenticationPurpose.AcceptPetitionRequest,
		AuthenticationPurpose.ProposeContract,
		AuthenticationPurpose.PetitionIdentity,
		AuthenticationPurpose.TransferIdentity,
		AuthenticationPurpose.PayOnline,
		AuthenticationPurpose.PayOffline,
		AuthenticationPurpose.SendPayment,
		AuthenticationPurpose.ShowUriAsQr,
		AuthenticationPurpose.ChangePassword,
		AuthenticationPurpose.RevokeIdentity,
		AuthenticationPurpose.ReportAsCompromized,
		AuthenticationPurpose.RevokeApplication,
		AuthenticationPurpose.ObsoleteContract,
		AuthenticationPurpose.DeleteContract
	];

	/// <summary>Asks for the fingerprint or face first when biometric unlock is on.</summary>
	[TestMethod]
	public void Test_01_ChooseMethod_BiometricsOn_UsesBiometrics()
	{
		Assert.AreEqual(UnlockMethod.Biometrics, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, true, false, true, false));
		Assert.AreEqual(UnlockMethod.Biometrics, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, true, true, true, false));
	}

	/// <summary>Asks for the PIN when biometric unlock is off, or the phone cannot check biometrics right now.</summary>
	[TestMethod]
	public void Test_02_ChooseMethod_BiometricsOffOrUnavailable_UsesPin()
	{
		Assert.AreEqual(UnlockMethod.Pin, UnlockPolicy.ChooseMethod(AuthenticationMethod.Password, true, true, true, false));
		Assert.AreEqual(UnlockMethod.Pin, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, false, false, true, false));
	}

	/// <summary>Signing, sharing or transferring the identity and a new PIN accept only the PIN or a strong check, never a weak one.</summary>
	[TestMethod]
	public void Test_03_ChooseMethod_StrongPurposes_NeverWeakBiometrics()
	{
		Assert.AreEqual(UnlockMethod.StrongBiometrics, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, true, true, true, true));
		Assert.AreEqual(UnlockMethod.Pin, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, true, false, true, true));
		Assert.AreEqual(UnlockMethod.Pin, UnlockPolicy.ChooseMethod(AuthenticationMethod.Password, true, true, true, true));
	}

	/// <summary>Without a stored PIN, uses a strong check where there is one, and otherwise refuses, whatever the unlock method.</summary>
	[TestMethod]
	public void Test_04_ChooseMethod_NoPin_StrongOrNothing()
	{
		Assert.AreEqual(UnlockMethod.StrongBiometrics, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, true, true, false, false));
		Assert.AreEqual(UnlockMethod.StrongBiometrics, UnlockPolicy.ChooseMethod(AuthenticationMethod.Password, true, true, false, true));
		Assert.AreEqual(UnlockMethod.Biometrics, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, true, false, false, false));
		Assert.AreEqual(UnlockMethod.None, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, true, false, false, true));
		Assert.AreEqual(UnlockMethod.None, UnlockPolicy.ChooseMethod(AuthenticationMethod.Password, true, false, false, false));
		Assert.AreEqual(UnlockMethod.None, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, false, false, false, false));
	}

	/// <summary>An identity transfer without a stored PIN never gets a PIN: only a strong check, which leads to defining one, or nothing.</summary>
	[TestMethod]
	public void Test_05_NoPinIdentityTransfer_NeverGranted()
	{
		Assert.IsTrue(UnlockPolicy.RequiresStrongConfirmation(AuthenticationPurpose.TransferIdentity));
		Assert.AreEqual(UnlockMethod.Pin, UnlockPolicy.ChoosePinEntryMethod(true, false));
		Assert.AreEqual(UnlockMethod.None, UnlockPolicy.ChoosePinEntryMethod(false, false));
		Assert.AreEqual(UnlockMethod.StrongBiometrics, UnlockPolicy.ChoosePinEntryMethod(false, true));
		Assert.AreEqual(UnlockOutcome.DefineNewPin, UnlockPolicy.AfterBiometrics(true, true, false));
		Assert.AreEqual(UnlockOutcome.Denied, UnlockPolicy.AfterBiometrics(false, true, false));
		Assert.IsFalse(UnlockPolicy.IsUsablePin(string.Empty));
		Assert.IsFalse(UnlockPolicy.IsUsablePin(null));
		Assert.IsTrue(UnlockPolicy.IsUsablePin("482913"));
	}

	/// <summary>A cancelled or failed check with no stored PIN is refused, and never leads to defining a new PIN.</summary>
	[TestMethod]
	public void Test_06_AfterBiometrics_CancelWithNoPin_Denied()
	{
		Assert.AreEqual(UnlockOutcome.Denied, UnlockPolicy.AfterBiometrics(false, true, false));
		Assert.AreEqual(UnlockOutcome.Denied, UnlockPolicy.AfterBiometrics(false, false, false));
	}

	/// <summary>With a stored PIN, a successful check is granted and a failed one asks for the PIN.</summary>
	[TestMethod]
	public void Test_07_AfterBiometrics_WithPin()
	{
		Assert.AreEqual(UnlockOutcome.Granted, UnlockPolicy.AfterBiometrics(true, false, true));
		Assert.AreEqual(UnlockOutcome.Granted, UnlockPolicy.AfterBiometrics(true, true, true));
		Assert.AreEqual(UnlockOutcome.AskPin, UnlockPolicy.AfterBiometrics(false, false, true));
	}

	/// <summary>A weak check never clears wrong PINs or a timed lock; only the PIN or a strong check does.</summary>
	[TestMethod]
	public void Test_08_ClearsFailures_NeverAfterWeakBiometrics()
	{
		Assert.IsFalse(UnlockPolicy.ClearsFailures(ConfirmationKind.WeakBiometrics));
		Assert.IsTrue(UnlockPolicy.ClearsFailures(ConfirmationKind.Pin));
		Assert.IsTrue(UnlockPolicy.ClearsFailures(ConfirmationKind.StrongBiometrics));
	}

	/// <summary>No PIN is compared, and the window is not used, while the app is locked in any way.</summary>
	[TestMethod]
	public void Test_09_LockEnforcedBeforePinCompare()
	{
		PinLockoutStatus Timed = PinLockoutStatus.Until(new DateTime(2026, 11, 19, 9, 0, 0, DateTimeKind.Utc));

		Assert.IsTrue(UnlockPolicy.MayComparePin(PinLockoutStatus.NotLocked));
		Assert.IsFalse(UnlockPolicy.MayComparePin(Timed));
		Assert.IsFalse(UnlockPolicy.MayComparePin(PinLockoutStatus.Forever));
		Assert.IsFalse(UnlockPolicy.MayComparePin(PinLockoutStatus.Unreadable));

		Assert.IsTrue(UnlockPolicy.MayRideWindow(PinLockoutStatus.NotLocked));
		Assert.IsFalse(UnlockPolicy.MayRideWindow(Timed));
		Assert.IsFalse(UnlockPolicy.MayRideWindow(PinLockoutStatus.Unreadable));
	}

	/// <summary>A lock for good, or a lock record that cannot be read, offers no biometrics either; a timed lock still does.</summary>
	[TestMethod]
	public void Test_10_MayUseBiometrics()
	{
		PinLockoutStatus Timed = PinLockoutStatus.Until(new DateTime(2026, 11, 19, 9, 0, 0, DateTimeKind.Utc));

		Assert.IsFalse(UnlockPolicy.MayUseBiometrics(PinLockoutStatus.Forever));
		Assert.IsFalse(UnlockPolicy.MayUseBiometrics(PinLockoutStatus.Unreadable), "An unreadable record never gives more than a lock for good.");
		Assert.IsTrue(UnlockPolicy.MayUseBiometrics(Timed));
		Assert.IsTrue(UnlockPolicy.MayUseBiometrics(PinLockoutStatus.NotLocked));
	}

	/// <summary>Of two lock records, a lock for good wins, then an unreadable record, then the later end of a timed lock.</summary>
	[TestMethod]
	public void Test_10a_StricterOf()
	{
		PinLockoutStatus Early = PinLockoutStatus.Until(new DateTime(2026, 11, 19, 9, 0, 0, DateTimeKind.Utc));
		PinLockoutStatus Late = PinLockoutStatus.Until(new DateTime(2026, 11, 19, 15, 0, 0, DateTimeKind.Utc));
		PinLockoutStatus NotLocked = PinLockoutStatus.NotLocked;

		Assert.AreEqual(PinLockoutStatus.Forever, UnlockPolicy.StricterOf(PinLockoutStatus.Unreadable, PinLockoutStatus.Forever));
		Assert.AreEqual(PinLockoutStatus.Forever, UnlockPolicy.StricterOf(Late, PinLockoutStatus.Forever));
		Assert.AreEqual(PinLockoutStatus.Unreadable, UnlockPolicy.StricterOf(Late, PinLockoutStatus.Unreadable));
		Assert.AreEqual(PinLockoutStatus.Unreadable, UnlockPolicy.StricterOf(PinLockoutStatus.Unreadable, NotLocked));
		Assert.AreEqual(Late, UnlockPolicy.StricterOf(Early, Late));
		Assert.AreEqual(Late, UnlockPolicy.StricterOf(Late, Early));
		Assert.AreEqual(Early, UnlockPolicy.StricterOf(NotLocked, Early));
		Assert.AreEqual(Early, UnlockPolicy.StricterOf(Early, NotLocked));
		Assert.AreEqual(NotLocked, UnlockPolicy.StricterOf(NotLocked, NotLocked));
	}

	/// <summary>Exactly signing, paying, sharing, transferring or revoking the identity, reporting it as compromised, revoking an
	/// application, withdrawing or deleting a contract, and setting a new PIN, need a strong confirmation.</summary>
	[TestMethod]
	public void Test_11_RequiresStrongConfirmation()
	{
		foreach (AuthenticationPurpose Purpose in Enum.GetValues<AuthenticationPurpose>())
			Assert.AreEqual(strongPurposes.Contains(Purpose), UnlockPolicy.RequiresStrongConfirmation(Purpose), Purpose.ToString());
	}

	/// <summary>Offers the fingerprint on the PIN sheet only when biometric unlock is on, and only a strong one for a strong purpose.</summary>
	[TestMethod]
	public void Test_12_OffersBiometricsOnPinSheet()
	{
		Assert.IsTrue(UnlockPolicy.OffersBiometricsOnPinSheet(AuthenticationMethod.Fingerprint, true, false, false));
		Assert.IsFalse(UnlockPolicy.OffersBiometricsOnPinSheet(AuthenticationMethod.Password, true, true, false));
		Assert.IsFalse(UnlockPolicy.OffersBiometricsOnPinSheet(AuthenticationMethod.Fingerprint, false, false, false));
		Assert.IsTrue(UnlockPolicy.OffersBiometricsOnPinSheet(AuthenticationMethod.Fingerprint, true, true, true));
		Assert.IsFalse(UnlockPolicy.OffersBiometricsOnPinSheet(AuthenticationMethod.Fingerprint, true, false, true));
	}

	/// <summary>Turns biometric unlock on to reset the PIN when it is off, asks for a fingerprint first without one, and offers no
	/// reset while the fingerprints or faces have changed.</summary>
	[TestMethod]
	public void Test_13_ChooseResetOffer()
	{
		BiometricBindingState Valid = BiometricBindingState.Valid;

		Assert.AreEqual(PinResetOffer.TurnOnBiometricsAndReset, UnlockPolicy.ChooseResetOffer(AuthenticationMethod.Password, true, Valid));
		Assert.AreEqual(PinResetOffer.ResetWithBiometrics, UnlockPolicy.ChooseResetOffer(AuthenticationMethod.Fingerprint, true, Valid));
		Assert.AreEqual(PinResetOffer.AddBiometricsFirst, UnlockPolicy.ChooseResetOffer(AuthenticationMethod.Password, false, Valid));
		Assert.AreEqual(PinResetOffer.AddBiometricsFirst, UnlockPolicy.ChooseResetOffer(AuthenticationMethod.Fingerprint, false, BiometricBindingState.Changed));

		Assert.AreEqual(PinResetOffer.BiometricsChanged, UnlockPolicy.ChooseResetOffer(AuthenticationMethod.Fingerprint, true, BiometricBindingState.Changed));
		Assert.AreEqual(PinResetOffer.BiometricsChanged, UnlockPolicy.ChooseResetOffer(AuthenticationMethod.Fingerprint, true, BiometricBindingState.Unavailable));
		Assert.AreEqual(PinResetOffer.ResetWithBiometrics, UnlockPolicy.ChooseResetOffer(AuthenticationMethod.Fingerprint, true, BiometricBindingState.Missing),
			"Nothing bound yet, as right after an update: a fresh strong check resets, and the new PIN binds.");

		// With biometric unlock off, turning it on to reset is always offered: the owner's choice.
		Assert.AreEqual(PinResetOffer.TurnOnBiometricsAndReset, UnlockPolicy.ChooseResetOffer(AuthenticationMethod.Password, true, BiometricBindingState.Changed));
		Assert.AreEqual(PinResetOffer.TurnOnBiometricsAndReset, UnlockPolicy.ChooseResetOffer(AuthenticationMethod.Password, true, BiometricBindingState.Unavailable));
		Assert.AreEqual(PinResetOffer.TurnOnBiometricsAndReset, UnlockPolicy.ChooseResetOffer(AuthenticationMethod.Password, true, BiometricBindingState.Missing));
	}

	/// <summary>Allows a PIN reset only after a strong biometric check that succeeded just now.</summary>
	[TestMethod]
	public void Test_14_MayResetPin_OnlyAfterStrongCheckNow()
	{
		Assert.IsTrue(UnlockPolicy.MayResetPin(true, true));
		Assert.IsFalse(UnlockPolicy.MayResetPin(true, false));
		Assert.IsFalse(UnlockPolicy.MayResetPin(false, true));
	}

	/// <summary>Links to the forgotten PIN page only on phones with hardware for a strong check, enrolled or not.</summary>
	[TestMethod]
	public void Test_15_OffersForgotPin_OnlyWithStrongHardware()
	{
		Assert.IsTrue(UnlockPolicy.OffersForgotPin(true, true));
		Assert.IsTrue(UnlockPolicy.OffersForgotPin(false, true));
		Assert.IsFalse(UnlockPolicy.OffersForgotPin(false, false));
	}

	/// <summary>Uses the signing texts for every purpose that signs something, and the unlock texts otherwise.</summary>
	[TestMethod]
	public void Test_16_GetPromptKind()
	{
		AuthenticationPurpose[] Signing =
		[
			AuthenticationPurpose.SignContract,
			AuthenticationPurpose.SignPetition,
			AuthenticationPurpose.SignApplication,
			AuthenticationPurpose.RequestPeerReview,
			AuthenticationPurpose.TagSignature,
			AuthenticationPurpose.PetitionForSignatureReceived,
			AuthenticationPurpose.AcceptPeerReview,
			AuthenticationPurpose.DeclinePeerReview,
			AuthenticationPurpose.AuthenticateReviewer,
			AuthenticationPurpose.AcceptPetitionRequest,
			AuthenticationPurpose.ProposeContract,
			AuthenticationPurpose.PayOnline,
			AuthenticationPurpose.PayOffline,
			AuthenticationPurpose.SendPayment
		];

		foreach (AuthenticationPurpose Purpose in Enum.GetValues<AuthenticationPurpose>())
		{
			AuthenticationPromptKind Expected = Signing.Contains(Purpose) ? AuthenticationPromptKind.Sign : AuthenticationPromptKind.Unlock;
			Assert.AreEqual(Expected, UnlockPolicy.GetPromptKind(Purpose), Purpose.ToString());
		}
	}

	/// <summary>Asks again after the window, when forced, and when the clock went back.</summary>
	[TestMethod]
	public void Test_17_NeedsAuthentication()
	{
		DateTime Last = new(2026, 11, 18, 12, 0, 0, DateTimeKind.Utc);
		TimeSpan Window = TimeSpan.FromMinutes(5);

		Assert.IsFalse(UnlockPolicy.NeedsAuthentication(Last.AddMinutes(4), Last, Window, false, AuthenticationPurpose.ViewId));
		Assert.IsTrue(UnlockPolicy.NeedsAuthentication(Last.AddMinutes(4), Last, Window, true, AuthenticationPurpose.ViewId));
		Assert.IsTrue(UnlockPolicy.NeedsAuthentication(Last.AddMinutes(6), Last, Window, false, AuthenticationPurpose.ViewId));
		Assert.IsTrue(UnlockPolicy.NeedsAuthentication(Last.AddMinutes(-1), Last, Window, false, AuthenticationPurpose.ViewId));
		Assert.IsTrue(UnlockPolicy.NeedsAuthentication(Last, DateTime.MinValue, Window, false, AuthenticationPurpose.ViewId));
	}

	/// <summary>Never uses the window for a strong purpose, such as a new PIN, a signature or an identity transfer.</summary>
	[TestMethod]
	public void Test_18_NeedsAuthentication_StrongPurposes_NeverRideTheWindow()
	{
		DateTime Last = new(2026, 11, 18, 12, 0, 0, DateTimeKind.Utc);
		TimeSpan Window = TimeSpan.FromMinutes(5);

		foreach (AuthenticationPurpose Purpose in strongPurposes)
			Assert.IsTrue(UnlockPolicy.NeedsAuthentication(Last.AddSeconds(10), Last, Window, false, Purpose), Purpose.ToString());
	}

	/// <summary>Tells apart no lock, a lock until later today, until tomorrow, until a later date and for good.</summary>
	[TestMethod]
	public void Test_19_DescribeLock()
	{
		DateTime Today = new(2026, 11, 18);

		Assert.AreEqual(PinLockState.NotLocked, UnlockPolicy.DescribeLock(null, Today));
		Assert.AreEqual(PinLockState.LockedForever, UnlockPolicy.DescribeLock(DateTime.MaxValue, Today));
		Assert.AreEqual(PinLockState.LockedUntilLaterToday, UnlockPolicy.DescribeLock(Today.AddHours(15), Today));
		Assert.AreEqual(PinLockState.LockedUntilTomorrow, UnlockPolicy.DescribeLock(Today.AddDays(1).AddHours(9), Today));
		Assert.AreEqual(PinLockState.LockedUntilLaterDate, UnlockPolicy.DescribeLock(Today.AddDays(3), Today));
		Assert.AreEqual(PinLockState.LockedUntilLaterToday, UnlockPolicy.DescribeLock(Today.AddDays(-1), Today));
	}
}
