using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Kyc;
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

	/// <summary>Allows withdrawal only while a sent application is still eligible.</summary>
	/// <param name="Status">The application's status, as the KYC service resolves it.</param>
	/// <param name="IsDirectApplication">Whether the application was sent without a preview.</param>
	/// <param name="SentApplicationId">The sent application ID if it matches the one being viewed.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(KycApplicationStatusKind.PendingReview, false, sentId, true)]
	[DataRow(KycApplicationStatusKind.PreviewPendingReview, false, sentId, true)]
	[DataRow(KycApplicationStatusKind.FinalizationInProgress, false, sentId, false)]
	[DataRow(KycApplicationStatusKind.Finalizing, false, sentId, false)]
	[DataRow(KycApplicationStatusKind.FinalPendingApproval, false, sentId, false)]
	[DataRow(KycApplicationStatusKind.PendingReview, false, null, false)]
	[DataRow(KycApplicationStatusKind.PreviewPendingReview, false, " ", false)]
	[DataRow(KycApplicationStatusKind.None, false, sentId, false)]
	[DataRow(KycApplicationStatusKind.ReservedPreview, false, sentId, false)]
	[DataRow(KycApplicationStatusKind.Rejected, false, sentId, false)]
	[DataRow(KycApplicationStatusKind.Approved, false, sentId, false)]
	public void Test_01_MayWithdraw(KycApplicationStatusKind Status, bool IsDirectApplication, string? SentApplicationId, bool Expected)
	{
		Assert.AreEqual(Expected, KycWithdrawRules.MayWithdraw(Status, IsDirectApplication, SentApplicationId));
	}

	/// <summary>Lets the user withdraw an application sent without a preview, which the provider still checks although the KYC
	/// service records it as a final application.</summary>
	[TestMethod]
	public void Test_03_MayWithdraw_DirectApplicationWaitsForReview()
	{
		Assert.IsTrue(KycWithdrawRules.MayWithdraw(KycApplicationStatusKind.FinalPendingApproval, true, sentId));
		Assert.AreEqual(KycApplicationStatusKind.PendingReview, IdCardStateMapper.StatusOfDirect(KycApplicationStatusKind.FinalPendingApproval, true));
		Assert.AreEqual(KycApplicationStatusKind.FinalPendingApproval, IdCardStateMapper.StatusOfDirect(KycApplicationStatusKind.FinalPendingApproval, false));
		Assert.AreEqual(KycApplicationStatusKind.FinalizationInProgress, IdCardStateMapper.StatusOfDirect(KycApplicationStatusKind.FinalizationInProgress, true));
	}

	/// <summary>Withdraws after the PIN when the application is the one confirmed and still waits for review, on the phone
	/// and on the server, or when the server could not be asked.</summary>
	[TestMethod]
	public void Test_06_CheckAfterConfirmation_SameAndWaiting_Withdraws()
	{
		Assert.AreEqual(KycWithdrawCheck.Withdraw,
			KycWithdrawRules.CheckAfterConfirmation(sentId, sentId, true, true, KycApplicationStatusKind.PreviewPendingReview, false));
		Assert.AreEqual(KycWithdrawCheck.Withdraw,
			KycWithdrawRules.CheckAfterConfirmation(sentId, sentId.ToUpperInvariant(), true, null, KycApplicationStatusKind.PendingReview, false));
	}

	/// <summary>Does nothing when the provider approved the preview during the PIN, so its ID is being made.</summary>
	[TestMethod]
	public void Test_07_CheckAfterConfirmation_ApprovedDuringPin_Changed()
	{
		Assert.AreEqual(KycWithdrawCheck.Changed,
			KycWithdrawRules.CheckAfterConfirmation(sentId, sentId, true, true, KycApplicationStatusKind.FinalizationInProgress, false));
	}

	/// <summary>Does nothing when the profile holds another application now, or none, such as after the final application of
	/// an approved preview replaced it.</summary>
	[TestMethod]
	public void Test_08_CheckAfterConfirmation_OtherApplication_Changed()
	{
		Assert.AreEqual(KycWithdrawCheck.Changed,
			KycWithdrawRules.CheckAfterConfirmation(sentId, otherId, true, true, KycApplicationStatusKind.PendingReview, false));
		Assert.AreEqual(KycWithdrawCheck.Changed,
			KycWithdrawRules.CheckAfterConfirmation(sentId, null, true, true, KycApplicationStatusKind.PendingReview, false));
		Assert.AreEqual(KycWithdrawCheck.Changed,
			KycWithdrawRules.CheckAfterConfirmation(null, sentId, true, true, KycApplicationStatusKind.PendingReview, false));
	}

	/// <summary>Does nothing when the application no longer waits for review, as the profile's copy or the server has it,
	/// even when the saved reference still says it does.</summary>
	[TestMethod]
	public void Test_09_CheckAfterConfirmation_DecidedOnPhoneOrServer_Changed()
	{
		Assert.AreEqual(KycWithdrawCheck.Changed,
			KycWithdrawRules.CheckAfterConfirmation(sentId, sentId, false, true, KycApplicationStatusKind.PendingReview, false));
		Assert.AreEqual(KycWithdrawCheck.Changed,
			KycWithdrawRules.CheckAfterConfirmation(sentId, sentId, true, false, KycApplicationStatusKind.PendingReview, false));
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

		Assert.IsFalse(KycWithdrawRules.MayWithdraw(KycApplicationStatusKind.FinalPendingApproval, IsDirect, sentId));
		Assert.IsFalse(KycWithdrawRules.MayWithdraw(KycApplicationStatusKind.FinalPendingApproval,
			KycWithdrawRules.IsDirectApplication(null, null, "a81d33"), sentId));
	}
}
