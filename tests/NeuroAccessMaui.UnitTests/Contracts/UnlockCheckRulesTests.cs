using NeuroAccessMaui.Services;
using NeuroAccessMaui.UI.Pages.Contracts;

namespace NeuroAccessMaui.UnitTests.Contracts;

/// <summary>Checks how the check the app makes when the user confirms something is named after the phone's own check.</summary>
[TestClass, TestCategory("Unit")]
public sealed class UnlockCheckRulesTests
{
	/// <summary>Names Face ID, the face or the fingerprint after the phone, both where the phone doesn't tell which, and the
	/// PIN on a phone without a fingerprint or face check.</summary>
	[TestMethod]
	public void Test_01_Of_BiometricsOn_NamesPhoneCheck()
	{
		Assert.AreEqual(UnlockCheck.FaceId, UnlockCheckRules.Of(BiometricMethod.FaceId, true));
		Assert.AreEqual(UnlockCheck.Face, UnlockCheckRules.Of(BiometricMethod.Face, true));
		Assert.AreEqual(UnlockCheck.Fingerprint, UnlockCheckRules.Of(BiometricMethod.Fingerprint, true));
		Assert.AreEqual(UnlockCheck.Fingerprint, UnlockCheckRules.Of(BiometricMethod.TouchId, true));
		Assert.AreEqual(UnlockCheck.FingerprintOrFace, UnlockCheckRules.Of(BiometricMethod.Unknown, true));
		Assert.AreEqual(UnlockCheck.Pin, UnlockCheckRules.Of(BiometricMethod.None, true));
	}

	/// <summary>Names the PIN alone while the user hasn't turned on the fingerprint or face for the app.</summary>
	[TestMethod]
	public void Test_02_Of_BiometricsOff_Pin()
	{
		foreach (BiometricMethod Method in Enum.GetValues<BiometricMethod>())
			Assert.AreEqual(UnlockCheck.Pin, UnlockCheckRules.Of(Method, false), Method.ToString());
	}
}
