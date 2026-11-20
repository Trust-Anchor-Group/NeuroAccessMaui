using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks when an application for a Personal ID may be withdrawn, the check that runs again after the PIN, and when
/// the submission on the phone is cleared afterwards.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycWithdrawRulesTests
{
	private const string sentId = "2f1c9a@legal.example.org";
	private const string otherId = "77b0e4@legal.example.org";
	private const string previewId = "a81d33@legal.example.org";

	/// <summary>Lets the user withdraw a sent application, or a sent preview, that the profile holds while it waits for review.</summary>
	[TestMethod]
	public void Test_01_MayWithdraw_SentAndWaitingForReview()
	{
		Assert.IsTrue(KycWithdrawRules.MayWithdraw(IdCardApplicationStatus.PendingReview, false, sentId));
		Assert.IsTrue(KycWithdrawRules.MayWithdraw(IdCardApplicationStatus.PreviewPendingReview, false, sentId));
	}

	/// <summary>Never withdraws while the approved preview is being made into the ID, the same guard for the form and the
	/// status page.</summary>
	[TestMethod]
	public void Test_02_MayWithdraw_NotWhileTheIdIsMade()
	{
		Assert.IsFalse(KycWithdrawRules.MayWithdraw(IdCardApplicationStatus.FinalizationInProgress, false, sentId));
		Assert.IsFalse(KycWithdrawRules.MayWithdraw(IdCardApplicationStatus.Finalizing, false, sentId));
		Assert.IsFalse(KycWithdrawRules.MayWithdraw(IdCardApplicationStatus.FinalPendingApproval, false, sentId));
	}

	/// <summary>Lets the user withdraw an application sent without a preview, which the provider still checks although the KYC
	/// service records it as a final application.</summary>
	[TestMethod]
	public void Test_03_MayWithdraw_DirectApplicationWaitsForReview()
	{
		Assert.IsTrue(KycWithdrawRules.MayWithdraw(IdCardApplicationStatus.FinalPendingApproval, true, sentId));
		Assert.AreEqual(IdCardApplicationStatus.PendingReview, KycStatusRules.StatusOf(IdCardApplicationStatus.FinalPendingApproval, true));
		Assert.AreEqual(IdCardApplicationStatus.FinalPendingApproval, KycStatusRules.StatusOf(IdCardApplicationStatus.FinalPendingApproval, false));
		Assert.AreEqual(IdCardApplicationStatus.FinalizationInProgress, KycStatusRules.StatusOf(IdCardApplicationStatus.FinalizationInProgress, true));
	}

	/// <summary>Offers nothing when the profile holds no application, or another one than the page shows.</summary>
	[TestMethod]
	public void Test_04_MayWithdraw_NotWithoutTheSentApplication()
	{
		Assert.IsFalse(KycWithdrawRules.MayWithdraw(IdCardApplicationStatus.PendingReview, false, null));
		Assert.IsFalse(KycWithdrawRules.MayWithdraw(IdCardApplicationStatus.PreviewPendingReview, false, " "));
	}

	/// <summary>Offers nothing for an application that ended or was never sent.</summary>
	[TestMethod]
	public void Test_05_MayWithdraw_NotWhenEndedOrNotSent()
	{
		Assert.IsFalse(KycWithdrawRules.MayWithdraw(IdCardApplicationStatus.None, false, sentId));
		Assert.IsFalse(KycWithdrawRules.MayWithdraw(IdCardApplicationStatus.ReservedPreview, false, sentId));
		Assert.IsFalse(KycWithdrawRules.MayWithdraw(IdCardApplicationStatus.Rejected, false, sentId));
		Assert.IsFalse(KycWithdrawRules.MayWithdraw(IdCardApplicationStatus.Approved, false, sentId));
	}

	/// <summary>Withdraws after the PIN when the application is the one confirmed and still waits for review, on the phone
	/// and on the server, or when the server could not be asked.</summary>
	[TestMethod]
	public void Test_06_CheckAfterConfirmation_SameAndWaiting_Withdraws()
	{
		Assert.AreEqual(KycWithdrawCheck.Withdraw,
			KycWithdrawRules.CheckAfterConfirmation(sentId, sentId, true, true, IdCardApplicationStatus.PreviewPendingReview, false));
		Assert.AreEqual(KycWithdrawCheck.Withdraw,
			KycWithdrawRules.CheckAfterConfirmation(sentId, sentId.ToUpperInvariant(), true, null, IdCardApplicationStatus.PendingReview, false));
	}

	/// <summary>Does nothing when the provider approved the preview during the PIN, so its ID is being made.</summary>
	[TestMethod]
	public void Test_07_CheckAfterConfirmation_ApprovedDuringPin_Changed()
	{
		Assert.AreEqual(KycWithdrawCheck.Changed,
			KycWithdrawRules.CheckAfterConfirmation(sentId, sentId, true, true, IdCardApplicationStatus.FinalizationInProgress, false));
	}

	/// <summary>Does nothing when the profile holds another application now, or none, such as after the final application of
	/// an approved preview replaced it.</summary>
	[TestMethod]
	public void Test_08_CheckAfterConfirmation_OtherApplication_Changed()
	{
		Assert.AreEqual(KycWithdrawCheck.Changed,
			KycWithdrawRules.CheckAfterConfirmation(sentId, otherId, true, true, IdCardApplicationStatus.PendingReview, false));
		Assert.AreEqual(KycWithdrawCheck.Changed,
			KycWithdrawRules.CheckAfterConfirmation(sentId, null, true, true, IdCardApplicationStatus.PendingReview, false));
		Assert.AreEqual(KycWithdrawCheck.Changed,
			KycWithdrawRules.CheckAfterConfirmation(null, sentId, true, true, IdCardApplicationStatus.PendingReview, false));
	}

	/// <summary>Does nothing when the application no longer waits for review, as the profile's copy or the server has it,
	/// even when the saved reference still says it does.</summary>
	[TestMethod]
	public void Test_09_CheckAfterConfirmation_DecidedOnPhoneOrServer_Changed()
	{
		Assert.AreEqual(KycWithdrawCheck.Changed,
			KycWithdrawRules.CheckAfterConfirmation(sentId, sentId, false, true, IdCardApplicationStatus.PendingReview, false));
		Assert.AreEqual(KycWithdrawCheck.Changed,
			KycWithdrawRules.CheckAfterConfirmation(sentId, sentId, true, false, IdCardApplicationStatus.PendingReview, false));
	}

	/// <summary>Clears the submission after the withdrawal unless the profile now holds another application. A profile the
	/// server's own update emptied meanwhile still clears it, so the reference never keeps an application the user
	/// withdrew.</summary>
	[TestMethod]
	public void Test_10_ClearsSubmissionAfterWithdraw_UnlessAnotherApplicationIsHeld()
	{
		Assert.IsTrue(KycWithdrawRules.ClearsSubmissionAfterWithdraw(sentId, sentId));
		Assert.IsTrue(KycWithdrawRules.ClearsSubmissionAfterWithdraw(sentId, null));
		Assert.IsFalse(KycWithdrawRules.ClearsSubmissionAfterWithdraw(sentId, otherId));
		Assert.IsFalse(KycWithdrawRules.ClearsSubmissionAfterWithdraw(null, null));
	}

	/// <summary>Compares application identifiers without regard to case or surrounding space, and never matches a missing one.</summary>
	[TestMethod]
	public void Test_11_SameApplication_IgnoresCaseAndSpace()
	{
		Assert.IsTrue(KycWithdrawRules.SameApplication(" " + sentId, sentId.ToUpperInvariant()));
		Assert.IsFalse(KycWithdrawRules.SameApplication(sentId, otherId));
		Assert.IsFalse(KycWithdrawRules.SameApplication(null, null));
		Assert.IsFalse(KycWithdrawRules.SameApplication(string.Empty, string.Empty));
	}

	/// <summary>Counts an application as direct only without a preview, a reserved preview or a link to a preview.</summary>
	[TestMethod]
	public void Test_12_IsDirectApplication_OnlyWithoutAnyPreview()
	{
		Assert.IsTrue(KycWithdrawRules.IsDirectApplication(null, null, null));
		Assert.IsFalse(KycWithdrawRules.IsDirectApplication(previewId, null, null));
		Assert.IsFalse(KycWithdrawRules.IsDirectApplication(null, previewId, null));
		Assert.IsFalse(KycWithdrawRules.IsDirectApplication(null, null, "a81d33"));
	}

	/// <summary>Never lets the user withdraw a final application made from a preview, which is the ID being made.</summary>
	[TestMethod]
	public void Test_13_FinalPendingApprovalWithPreview_IsNotWithdrawable()
	{
		bool IsDirect = KycWithdrawRules.IsDirectApplication(previewId, null, null);

		Assert.IsFalse(KycWithdrawRules.MayWithdraw(IdCardApplicationStatus.FinalPendingApproval, IsDirect, sentId));
		Assert.IsFalse(KycWithdrawRules.MayWithdraw(IdCardApplicationStatus.FinalPendingApproval,
			KycWithdrawRules.IsDirectApplication(null, null, "a81d33"), sentId));
	}
}
