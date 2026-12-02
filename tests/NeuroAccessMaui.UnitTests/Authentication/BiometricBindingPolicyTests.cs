using NeuroAccessMaui.Services.Authentication.Policy;
using NeuroAccessMaui.Services.Tag;

namespace NeuroAccessMaui.UnitTests.Authentication;

/// <summary>
/// Checks that fingerprint or face checks only unlock and reset the PIN while the phone's fingerprints and faces are the ones the
/// PIN last bound, that the PIN binds them again only when it should, that an update or a fresh install locks no one out, and
/// that a user with biometric unlock off can still turn it on to reset a forgotten PIN.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class BiometricBindingPolicyTests
{
	private const string profile = "profile-1";
	private const string binding = "ios-domain-state:1:abc";

	/// <summary>The state follows what the phone says; no binding is "never bound", unless what the phone keeps could not be read.</summary>
	[TestMethod]
	public void Test_01_GetState()
	{
		Assert.AreEqual(BiometricBindingState.Missing, BiometricBindingPolicy.GetState(BiometricBindingCheck.NotBound, true));
		Assert.AreEqual(BiometricBindingState.Changed, BiometricBindingPolicy.GetState(BiometricBindingCheck.NotBound, false));
		Assert.AreEqual(BiometricBindingState.Valid, BiometricBindingPolicy.GetState(BiometricBindingCheck.Valid, true));
		Assert.AreEqual(BiometricBindingState.Valid, BiometricBindingPolicy.GetState(BiometricBindingCheck.Valid, false), "An Android key needs no note.");
		Assert.AreEqual(BiometricBindingState.Changed, BiometricBindingPolicy.GetState(BiometricBindingCheck.Changed, true));
		Assert.AreEqual(BiometricBindingState.Unavailable, BiometricBindingPolicy.GetState(BiometricBindingCheck.Unavailable, true));
	}

	/// <summary>A valid binding gives a strong, bound check for every purpose, so biometric unlock and signing work as before.</summary>
	[TestMethod]
	public void Test_02_ValidBinding_BoundStrongCheck()
	{
		BiometricAccess Access = BiometricBindingPolicy.GetAccess(BiometricBindingState.Valid, true, true, true, true);

		Assert.AreEqual(BiometricAccess.Bound, Access);
		Assert.AreEqual(UnlockMethod.Biometrics, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, Access.Available, Access.StrongAvailable, true, false));
		Assert.AreEqual(UnlockMethod.StrongBiometrics, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, Access.Available, Access.StrongAvailable, true, true));
		Assert.AreEqual(BiometricNotice.None, BiometricBindingPolicy.GetNotice(AuthenticationMethod.Fingerprint, BiometricBindingState.Valid, true, true));
		Assert.IsTrue(BiometricBindingPolicy.MayResetWithBiometrics(AuthenticationMethod.Fingerprint, true, BiometricBindingState.Valid));
	}

	/// <summary>A binding the phone cannot check now gives no check, and the PIN is asked for without a note: nothing is known to
	/// have changed.</summary>
	[TestMethod]
	public void Test_03_CannotCheckNow_NoCheckNoNote()
	{
		Assert.AreEqual(BiometricAccess.None, BiometricBindingPolicy.GetAccess(BiometricBindingState.Valid, true, true, false, true));
		Assert.AreEqual(BiometricAccess.None, BiometricBindingPolicy.GetAccess(BiometricBindingState.Unavailable, true, true, true, true));
		Assert.AreEqual(BiometricNotice.None, BiometricBindingPolicy.GetNotice(AuthenticationMethod.Fingerprint, BiometricBindingState.Valid, true, false));
		Assert.AreEqual(BiometricNotice.None, BiometricBindingPolicy.GetNotice(AuthenticationMethod.Fingerprint, BiometricBindingState.Unavailable, true, true));
		Assert.IsFalse(BiometricBindingPolicy.MayResetWithBiometrics(AuthenticationMethod.Fingerprint, false, BiometricBindingState.Valid));
	}

	/// <summary>With biometric unlock on and changed fingerprints or faces, no check is used, the PIN sheet says why, and a reset
	/// is refused.</summary>
	[TestMethod]
	public void Test_04_EnrolmentChanged_PinWithNote_ResetRefused()
	{
		BiometricAccess Access = BiometricBindingPolicy.GetAccess(BiometricBindingState.Changed, true, true, true, true);

		Assert.AreEqual(BiometricAccess.None, Access);
		Assert.AreEqual(UnlockMethod.Pin, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, Access.Available, Access.StrongAvailable, true, false));
		Assert.IsFalse(UnlockPolicy.OffersBiometricsOnPinSheet(AuthenticationMethod.Fingerprint, Access.Available, Access.StrongAvailable, false));
		Assert.AreEqual(BiometricNotice.EnrolmentChanged, BiometricBindingPolicy.GetNotice(AuthenticationMethod.Fingerprint, BiometricBindingState.Changed, true, true));
		Assert.IsFalse(BiometricBindingPolicy.MayResetWithBiometrics(AuthenticationMethod.Fingerprint, true, BiometricBindingState.Changed));
		Assert.IsFalse(BiometricBindingPolicy.MayResetWithBiometrics(AuthenticationMethod.Fingerprint, true, BiometricBindingState.Unavailable));
		Assert.IsTrue(BiometricBindingPolicy.UsesBoundCheckForReset(AuthenticationMethod.Fingerprint));
	}

	/// <summary>A phone with hardware for a strong check, whose strong fingerprints were all removed and a weaker face added, never
	/// falls back to the weaker check once a binding was made.</summary>
	[TestMethod]
	public void Test_05_EnrolmentChanged_NoDowngradeToWeakCheck()
	{
		BiometricAccess Access = BiometricBindingPolicy.GetAccess(BiometricBindingState.Changed, true, true, false, true);

		Assert.AreEqual(BiometricAccess.None, Access);
		Assert.AreEqual(UnlockMethod.Pin, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, Access.Available, Access.StrongAvailable, true, false));
	}

	/// <summary>No binding yet with biometric unlock on, as right after the update: biometric unlock stays on, through a strong
	/// check that binds when it succeeds, the PIN sheet shows no note, and a forgotten PIN can be reset with a plain strong
	/// check.</summary>
	[TestMethod]
	public void Test_06_NoBindingYet_BiometricsStayOnAndBind()
	{
		BiometricAccess Access = BiometricBindingPolicy.GetAccess(BiometricBindingState.Missing, true, true, true, true);

		Assert.AreEqual(BiometricAccess.BindsOnFirstCheck, Access);
		Assert.IsTrue(Access.BindsWhenVerified);
		Assert.IsFalse(Access.IsBound);
		Assert.AreEqual(UnlockMethod.Biometrics, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, Access.Available, Access.StrongAvailable, true, false));
		Assert.AreEqual(UnlockMethod.StrongBiometrics, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, Access.Available, Access.StrongAvailable, true, true));
		Assert.IsTrue(UnlockPolicy.OffersBiometricsOnPinSheet(AuthenticationMethod.Fingerprint, Access.Available, Access.StrongAvailable, true));
		Assert.AreEqual(BiometricNotice.None, BiometricBindingPolicy.GetNotice(AuthenticationMethod.Fingerprint, BiometricBindingState.Missing, true, true));
		Assert.IsTrue(BiometricBindingPolicy.MayResetWithBiometrics(AuthenticationMethod.Fingerprint, true, BiometricBindingState.Missing));
		Assert.AreEqual(PinResetOffer.ResetWithBiometrics, UnlockPolicy.ChooseResetOffer(AuthenticationMethod.Fingerprint, true, BiometricBindingState.Missing));
		Assert.IsFalse(BiometricBindingPolicy.UsesBoundCheckForReset(AuthenticationMethod.Fingerprint, BiometricBindingState.Missing),
			"Nothing is bound yet, so the reset check is a plain strong one.");
	}

	/// <summary>No binding yet with biometric unlock off: the PIN is used, and nothing binds before the user turns biometric unlock
	/// on.</summary>
	[TestMethod]
	public void Test_06a_NoBindingYet_BiometricsOff_PinAsBefore()
	{
		BiometricAccess Access = BiometricBindingPolicy.GetAccess(BiometricBindingState.Missing, true, true, true, true);

		Assert.AreEqual(UnlockMethod.Pin, UnlockPolicy.ChooseMethod(AuthenticationMethod.Password, Access.Available, Access.StrongAvailable, true, false));
		Assert.AreEqual(UnlockMethod.Pin, UnlockPolicy.ChooseMethod(AuthenticationMethod.Password, Access.Available, Access.StrongAvailable, true, true));
		Assert.IsFalse(UnlockPolicy.OffersBiometricsOnPinSheet(AuthenticationMethod.Password, Access.Available, Access.StrongAvailable, false));
		Assert.AreEqual(BiometricNotice.None, BiometricBindingPolicy.GetNotice(AuthenticationMethod.Password, BiometricBindingState.Missing, true, true));
	}

	/// <summary>No binding yet on a phone that has hardware for a strong check but cannot do one now: no check is used, so nothing
	/// can bind through a weaker one.</summary>
	[TestMethod]
	public void Test_06b_NoBindingYet_StrongNotAvailableNow_Pin()
	{
		BiometricAccess Access = BiometricBindingPolicy.GetAccess(BiometricBindingState.Missing, true, true, false, true);

		Assert.AreEqual(BiometricAccess.None, Access);
		Assert.AreEqual(UnlockMethod.Pin, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, Access.Available, Access.StrongAvailable, true, false));
	}

	/// <summary>The correct PIN binds when there is no binding yet, when the user was told the fingerprints or faces changed, also
	/// while the key still looks valid, and when biometric unlock is turned on; never otherwise over a valid binding, and never
	/// without a strong fingerprint or face set up.</summary>
	[TestMethod]
	public void Test_07_ShouldBindAfterPin()
	{
		Assert.IsTrue(BiometricBindingPolicy.ShouldBindAfterPin(BiometricBindingState.Missing, false, false, true));
		Assert.IsTrue(BiometricBindingPolicy.ShouldBindAfterPin(BiometricBindingState.Changed, true, false, true));
		Assert.IsTrue(BiometricBindingPolicy.ShouldBindAfterPin(BiometricBindingState.Changed, false, true, true));
		Assert.IsTrue(BiometricBindingPolicy.ShouldBindAfterPin(BiometricBindingState.Valid, true, false, true), "A key that refused a check that succeeded is replaced.");
		Assert.IsTrue(BiometricBindingPolicy.ShouldBindAfterPin(BiometricBindingState.Valid, false, true, true));
		Assert.IsFalse(BiometricBindingPolicy.ShouldBindAfterPin(BiometricBindingState.Changed, false, false, true), "A change the user was not told about stands.");
		Assert.IsFalse(BiometricBindingPolicy.ShouldBindAfterPin(BiometricBindingState.Unavailable, false, false, true));
		Assert.IsFalse(BiometricBindingPolicy.ShouldBindAfterPin(BiometricBindingState.Valid, false, false, true));
		Assert.IsFalse(BiometricBindingPolicy.ShouldBindAfterPin(BiometricBindingState.Missing, true, true, false));
	}

	/// <summary>The note is only for users with biometric unlock on, a stored PIN, and a strong fingerprint or face set up now.</summary>
	[TestMethod]
	public void Test_08_Notice_OnlyWhenItHelps()
	{
		Assert.AreEqual(BiometricNotice.None, BiometricBindingPolicy.GetNotice(AuthenticationMethod.Password, BiometricBindingState.Changed, true, true));
		Assert.AreEqual(BiometricNotice.None, BiometricBindingPolicy.GetNotice(AuthenticationMethod.Fingerprint, BiometricBindingState.Changed, false, true));
		Assert.AreEqual(BiometricNotice.None, BiometricBindingPolicy.GetNotice(AuthenticationMethod.Fingerprint, BiometricBindingState.Changed, true, false));
		Assert.AreEqual(BiometricNotice.None, BiometricBindingPolicy.GetNotice(AuthenticationMethod.Fingerprint, BiometricBindingState.Missing, true, false));
	}

	/// <summary>A phone without hardware for a strong check can never bind, so its weaker check keeps unlocking for ordinary purposes
	/// as before, but never for a strong purpose or a reset, and shows no note.</summary>
	[TestMethod]
	public void Test_09_WeakOnlyPhone_KeepsWeakUnlock()
	{
		BiometricAccess Access = BiometricBindingPolicy.GetAccess(BiometricBindingState.Missing, true, true, false, false);

		Assert.AreEqual(new BiometricAccess(true, false, false), Access);
		Assert.AreEqual(UnlockMethod.Biometrics, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, Access.Available, Access.StrongAvailable, true, false));
		Assert.AreEqual(UnlockMethod.Pin, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, Access.Available, Access.StrongAvailable, true, true));
		Assert.AreEqual(BiometricNotice.None, BiometricBindingPolicy.GetNotice(AuthenticationMethod.Fingerprint, BiometricBindingState.Missing, true, false));
		Assert.AreEqual(PinResetOffer.AddBiometricsFirst, UnlockPolicy.ChooseResetOffer(AuthenticationMethod.Fingerprint, false, BiometricBindingState.Missing));
	}

	/// <summary>Without a stored PIN nothing can bind, so the checks stay as they were, unless a binding was made before.</summary>
	[TestMethod]
	public void Test_10_NoPin_AsBeforeUnlessBound()
	{
		Assert.AreEqual(new BiometricAccess(true, true, false), BiometricBindingPolicy.GetAccess(BiometricBindingState.Missing, false, true, true, true));
		Assert.AreEqual(BiometricAccess.None, BiometricBindingPolicy.GetAccess(BiometricBindingState.Changed, false, true, true, true));
		Assert.AreEqual(BiometricAccess.None, BiometricBindingPolicy.GetAccess(BiometricBindingState.Unavailable, false, true, true, true));
		Assert.AreEqual(BiometricAccess.Bound, BiometricBindingPolicy.GetAccess(BiometricBindingState.Valid, false, true, true, true));
	}

	/// <summary>The update path: a user with biometric unlock on and no binding keeps unlocking with the fingerprint or face, whose
	/// first strong check binds, and from then on the check is bound and can reset the PIN. The PIN also still unlocks, and binds
	/// when it is used first. Nobody is locked out, and nobody has to enter the PIN.</summary>
	[TestMethod]
	public void Test_11_UpdatePath_BiometricsStayOnThenBound()
	{
		BiometricBindingState Binding = BiometricBindingPolicy.GetState(BiometricBindingCheck.NotBound, true);
		BiometricAccess Before = BiometricBindingPolicy.GetAccess(Binding, true, true, true, true);

		Assert.AreEqual(BiometricBindingState.Missing, Binding);
		Assert.AreEqual(UnlockMethod.Biometrics, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, Before.Available, Before.StrongAvailable, true, false),
			"The fingerprint or face still unlocks.");
		Assert.IsTrue(Before.BindsWhenVerified, "Its first strong check binds.");
		Assert.AreEqual(UnlockOutcome.Granted, UnlockPolicy.AfterBiometrics(true, false, true));
		Assert.IsTrue(BiometricBindingPolicy.ShouldBindAfterPin(Binding, false, false, true), "The PIN still unlocks, and binds.");

		Binding = BiometricBindingPolicy.GetState(BiometricBindingCheck.Valid, true);
		BiometricAccess After = BiometricBindingPolicy.GetAccess(Binding, true, true, true, true);

		Assert.AreEqual(BiometricAccess.Bound, After);
		Assert.AreEqual(UnlockMethod.Biometrics, UnlockPolicy.ChooseMethod(AuthenticationMethod.Fingerprint, After.Available, After.StrongAvailable, true, false));
		Assert.AreEqual(BiometricNotice.None, BiometricBindingPolicy.GetNotice(AuthenticationMethod.Fingerprint, Binding, true, true));
		Assert.AreEqual(PinResetOffer.ResetWithBiometrics, UnlockPolicy.ChooseResetOffer(AuthenticationMethod.Fingerprint, true, Binding));
		Assert.IsTrue(BiometricBindingPolicy.UsesBoundCheckForReset(AuthenticationMethod.Fingerprint, Binding));
	}

	/// <summary>A fingerprint added later with biometric unlock on: unlock and reset are off, the user is told and enters the PIN,
	/// which binds again, and biometric unlock works again.</summary>
	[TestMethod]
	public void Test_12_EnrolmentChanged_PinRebinds()
	{
		BiometricBindingState Binding = BiometricBindingPolicy.GetState(BiometricBindingCheck.Changed, true);
		BiometricNotice Notice = BiometricBindingPolicy.GetNotice(AuthenticationMethod.Fingerprint, Binding, true, true);

		Assert.AreEqual(PinResetOffer.BiometricsChanged, UnlockPolicy.ChooseResetOffer(AuthenticationMethod.Fingerprint, true, Binding));
		Assert.AreEqual(BiometricNotice.EnrolmentChanged, Notice);
		Assert.IsTrue(BiometricBindingPolicy.ShouldBindAfterPin(Binding, Notice == BiometricNotice.EnrolmentChanged, false, true));

		Binding = BiometricBindingPolicy.GetState(BiometricBindingCheck.Valid, true);
		Assert.AreEqual(BiometricAccess.Bound, BiometricBindingPolicy.GetAccess(Binding, true, true, true, true));
		Assert.IsTrue(BiometricBindingPolicy.MayResetWithBiometrics(AuthenticationMethod.Fingerprint, true, Binding));
	}

	/// <summary>A user with biometric unlock off whose fingerprints or faces changed is never told, so the PIN does not bind again,
	/// until they turn biometric unlock on with the PIN.</summary>
	[TestMethod]
	public void Test_13_BiometricsOff_ChangeStandsUntilTurnedOn()
	{
		BiometricBindingState Binding = BiometricBindingState.Changed;
		BiometricNotice Notice = BiometricBindingPolicy.GetNotice(AuthenticationMethod.Password, Binding, true, true);

		Assert.AreEqual(BiometricNotice.None, Notice);
		Assert.IsFalse(BiometricBindingPolicy.ShouldBindAfterPin(Binding, false, false, true));
		Assert.IsTrue(BiometricBindingPolicy.ShouldBindAfterPin(Binding, false, true, true), "Turning biometric unlock on with the PIN binds again.");
	}

	/// <summary>The owner's choice: with biometric unlock off, Forgot PIN's "turn on and reset" works with a fresh, plain strong
	/// check, whether or not a binding exists and whether or not the fingerprints or faces changed, also right after an update
	/// before any PIN was entered. Completing that reset binds what is on the phone now.</summary>
	[TestMethod]
	public void Test_14_BiometricsOff_TurnOnAndResetAlwaysOffered()
	{
		foreach (BiometricBindingState Binding in Enum.GetValues<BiometricBindingState>())
		{
			Assert.AreEqual(PinResetOffer.TurnOnBiometricsAndReset, UnlockPolicy.ChooseResetOffer(AuthenticationMethod.Password, true, Binding), Binding.ToString());
			Assert.IsTrue(BiometricBindingPolicy.MayResetWithBiometrics(AuthenticationMethod.Password, true, Binding), Binding.ToString());
		}

		Assert.IsFalse(BiometricBindingPolicy.UsesBoundCheckForReset(AuthenticationMethod.Password), "The check is a plain strong one.");
		Assert.IsFalse(BiometricBindingPolicy.MayResetWithBiometrics(AuthenticationMethod.Password, false, BiometricBindingState.Valid),
			"A strong fingerprint or face must still be set up.");
		Assert.IsTrue(UnlockPolicy.MayResetPin(true, true));
		Assert.IsTrue(BiometricBindingPolicy.ShouldBindAfterPin(BiometricBindingState.Changed, false, true, true),
			"The reset turned biometric unlock on, so the new PIN binds what is on the phone now.");
	}

	/// <summary>A fresh install, or an update from the version before binding, has nothing kept for the stored profile: never bound,
	/// so nobody is locked out, and the PIN is enough to bind.</summary>
	[TestMethod]
	public void Test_15_FreshInstallOrUpdate_NotBound()
	{
		Assert.IsNull(BiometricBindingPolicy.ReadNote(null, profile));
		Assert.AreEqual(BiometricBindingState.Missing, BiometricBindingPolicy.GetState(BiometricBindingCheck.NotBound, true));
		Assert.AreEqual(PinResetOffer.TurnOnBiometricsAndReset, UnlockPolicy.ChooseResetOffer(AuthenticationMethod.Password, true, BiometricBindingState.Missing));
	}

	/// <summary>The kept binding is read only for the profile it was made for: a note left by an earlier install of the app, whose
	/// Keychain outlives it on an iPhone, counts as never bound.</summary>
	[TestMethod]
	public void Test_16_Note_TiedToProfile()
	{
		string Note = BiometricBindingPolicy.FormatNote(profile, binding);

		Assert.AreEqual(binding, BiometricBindingPolicy.ReadNote(Note, profile));
		Assert.IsNull(BiometricBindingPolicy.ReadNote(Note, "profile-2"));
		Assert.IsNull(BiometricBindingPolicy.ReadNote(Note, null));
		Assert.AreEqual(binding, BiometricBindingPolicy.ReadNote(BiometricBindingPolicy.FormatNote(null, binding), null));
		Assert.IsNull(BiometricBindingPolicy.ReadNote("damaged", profile));
		Assert.IsNull(BiometricBindingPolicy.ReadNote(profile + "|", profile));
	}
}
