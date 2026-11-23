using NeuroAccessMaui.Services.Authentication.Policy;

namespace NeuroAccessMaui.UnitTests.Authentication;

/// <summary>
/// Checks how the PIN sheet and the fingerprint or face prompt word their request: a payment as a payment, only a
/// signature as a signature that can't be taken back, and everything else in plain words.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class PromptWordingTests
{
	/// <summary>The wording each purpose must have. A new purpose must be added here, so its wording is decided.</summary>
	private static readonly Dictionary<AuthenticationPurpose, PromptWording.Kind> expected = new()
	{
		[AuthenticationPurpose.Start] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.Resume] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.PetitionForSignatureReceived] = PromptWording.Kind.Signature,
		[AuthenticationPurpose.TagSignature] = PromptWording.Kind.Signature,
		[AuthenticationPurpose.SignApplication] = PromptWording.Kind.Signature,
		[AuthenticationPurpose.RevokeApplication] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.SignContract] = PromptWording.Kind.Signature,
		[AuthenticationPurpose.ObsoleteContract] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.DeleteContract] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.SignPetition] = PromptWording.Kind.Signature,
		[AuthenticationPurpose.ChangeAuthenticationMethod] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.PermitScreenCapture] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.ProhibitScreenCapture] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.RevokeIdentity] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.ReportAsCompromized] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.TransferIdentity] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.AcceptPetitionRequest] = PromptWording.Kind.Signature,
		[AuthenticationPurpose.AuthenticateReviewer] = PromptWording.Kind.Signature,
		[AuthenticationPurpose.AcceptPeerReview] = PromptWording.Kind.Signature,
		[AuthenticationPurpose.DeclinePeerReview] = PromptWording.Kind.Signature,
		[AuthenticationPurpose.ClaimThing] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.DeleteRules] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.DisownThing] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.AddToListOfThings] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.RemoveFromListOfThings] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.AcceptEDalerUri] = PromptWording.Kind.Payment,
		[AuthenticationPurpose.PayOnline] = PromptWording.Kind.Payment,
		[AuthenticationPurpose.PayOffline] = PromptWording.Kind.Payment,
		[AuthenticationPurpose.SubmitEDalerUri] = PromptWording.Kind.Payment,
		[AuthenticationPurpose.ShowUriAsQr] = PromptWording.Kind.Payment,
		[AuthenticationPurpose.SendPayment] = PromptWording.Kind.Payment,
		[AuthenticationPurpose.ProposeContract] = PromptWording.Kind.Signature,
		[AuthenticationPurpose.NfcTagDetected] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.ViewId] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.PetitionIdentity] = PromptWording.Kind.Signature,
		[AuthenticationPurpose.ApplyForOrganizationalId] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.ApplyForPersonalId] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.ChangePassword] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.RequestPeerReview] = PromptWording.Kind.Signature,
		[AuthenticationPurpose.AnswerThingAccess] = PromptWording.Kind.Unlock,
		[AuthenticationPurpose.ShareIdentity] = PromptWording.Kind.Unlock
	};

	/// <summary>Decides a wording for every purpose there is, so no purpose is worded by chance.</summary>
	[TestMethod]
	public void Test_01_EveryPurposeHasDecidedWording()
	{
		foreach (AuthenticationPurpose Purpose in Enum.GetValues<AuthenticationPurpose>())
			Assert.IsTrue(expected.ContainsKey(Purpose), $"No wording decided for {Purpose}.");
	}

	/// <summary>Words each purpose as decided.</summary>
	[TestMethod]
	public void Test_02_EachPurpose_DecidedWording()
	{
		foreach (KeyValuePair<AuthenticationPurpose, PromptWording.Kind> Entry in expected)
			Assert.AreEqual(Entry.Value, PromptWording.For(Entry.Key), Entry.Key.ToString());
	}

	/// <summary>Words adding money, cashing out and paying as a payment, never as a signature.</summary>
	[TestMethod]
	public void Test_03_MoneyPurposes_Payment()
	{
		foreach (AuthenticationPurpose Purpose in new[] { AuthenticationPurpose.PayOnline, AuthenticationPurpose.PayOffline,
			AuthenticationPurpose.SendPayment, AuthenticationPurpose.AcceptEDalerUri, AuthenticationPurpose.SubmitEDalerUri,
			AuthenticationPurpose.ShowUriAsQr })
		{
			Assert.AreEqual(PromptWording.Kind.Payment, PromptWording.For(Purpose), Purpose.ToString());
		}
	}

	/// <summary>
	/// Speaks of a signature for every purpose the app signs for, and only for those: each one confirmed as a signature is
	/// one the app treats as signing, except a payment and asking for someone's ID, which signs a petition.
	/// </summary>
	[TestMethod]
	public void Test_04_Signatures_FollowSigningPurposes()
	{
		foreach (AuthenticationPurpose Purpose in Enum.GetValues<AuthenticationPurpose>())
		{
			bool Signs = UnlockPolicy.GetPromptKind(Purpose) == AuthenticationPromptKind.Sign;
			PromptWording.Kind Wording = PromptWording.For(Purpose);

			if (Wording == PromptWording.Kind.Signature && Purpose != AuthenticationPurpose.PetitionIdentity)
				Assert.IsTrue(Signs, Purpose.ToString());

			if (Signs && Wording != PromptWording.Kind.Payment)
				Assert.AreEqual(PromptWording.Kind.Signature, Wording, Purpose.ToString());
		}
	}
}
