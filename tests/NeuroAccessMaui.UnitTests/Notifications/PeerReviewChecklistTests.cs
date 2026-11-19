using NeuroAccessMaui.UI.Pages.Petitions.PetitionPeerReview;

namespace NeuroAccessMaui.UnitTests.Notifications;

/// <summary>Checks that confirming someone's details has no partial answer: every detail, all three acknowledgements, then one signature.</summary>
[TestClass, TestCategory("Unit")]
public sealed class PeerReviewChecklistTests
{
	/// <summary>Asks only about the details the application holds, once each, in the fixed order.</summary>
	[TestMethod]
	public void Test_01_Details_InOrderOnce()
	{
		PeerReviewChecklist Checklist = new([ReviewStep.PersonalAddressInfo, ReviewStep.Name, ReviewStep.Photo, ReviewStep.Name, ReviewStep.Consent]);

		CollectionAssert.AreEqual(new[] { ReviewStep.Photo, ReviewStep.Name, ReviewStep.PersonalAddressInfo }, Checklist.Details.ToArray());
		Assert.AreEqual(3, Checklist.Total);
		Assert.AreEqual(ReviewStep.Photo, Checklist.Current);
	}

	/// <summary>Confirms only the detail asked about now, and moves on to the next.</summary>
	[TestMethod]
	public void Test_02_Confirm_OnlyCurrent()
	{
		PeerReviewChecklist Checklist = new([ReviewStep.Photo, ReviewStep.Name]);

		Assert.IsFalse(Checklist.Confirm(ReviewStep.Name), "A later detail can't be confirmed first.");
		Assert.IsTrue(Checklist.Confirm(ReviewStep.Photo));
		Assert.IsTrue(Checklist.IsConfirmed(ReviewStep.Photo));
		Assert.IsFalse(Checklist.IsConfirmed(ReviewStep.Name));
		Assert.AreEqual(ReviewStep.Name, Checklist.Current);
		Assert.AreEqual(1, Checklist.ConfirmedCount);
	}

	/// <summary>Refuses to sign until every detail is confirmed, even with all acknowledgements given.</summary>
	[TestMethod]
	public void Test_03_CanSign_NeedsEveryDetail()
	{
		PeerReviewChecklist Checklist = new([ReviewStep.Photo, ReviewStep.Name]);
		Acknowledge(Checklist);

		Checklist.Confirm(ReviewStep.Photo);

		Assert.IsFalse(Checklist.CanSign);
		Assert.IsFalse(Checklist.MarkSigned());
	}

	/// <summary>Refuses to sign until all three acknowledgements are given, each on its own.</summary>
	[TestMethod]
	public void Test_04_CanSign_NeedsAllAcknowledgements()
	{
		PeerReviewChecklist Checklist = new([ReviewStep.Name]);
		Checklist.Confirm(ReviewStep.Name);

		Assert.AreEqual(ReviewStep.Consent, Checklist.Current);
		Assert.IsFalse(Checklist.CanSign);

		Checklist.AcknowledgeResponsibility = true;
		Checklist.ConsentProcessing = true;
		Assert.IsFalse(Checklist.CanSign, "Two of three acknowledgements are not enough.");

		Checklist.ConfirmCorrect = true;
		Assert.IsTrue(Checklist.CanSign);
	}

	/// <summary>Counts the review as signed only once, and then asks nothing more.</summary>
	[TestMethod]
	public void Test_05_MarkSigned_Approved()
	{
		PeerReviewChecklist Checklist = new([ReviewStep.Name]);
		Checklist.Confirm(ReviewStep.Name);
		Acknowledge(Checklist);

		Assert.IsTrue(Checklist.MarkSigned());
		Assert.IsTrue(Checklist.IsSigned);
		Assert.AreEqual(ReviewStep.Approved, Checklist.Current);
		Assert.IsFalse(Checklist.CanSign);
		Assert.IsFalse(Checklist.StepBack());
	}

	/// <summary>Steps back to ask the last confirmed detail again, and stops at the first.</summary>
	[TestMethod]
	public void Test_06_StepBack_AsksAgain()
	{
		PeerReviewChecklist Checklist = new([ReviewStep.Photo, ReviewStep.Name]);
		Checklist.Confirm(ReviewStep.Photo);
		Checklist.Confirm(ReviewStep.Name);

		Assert.IsTrue(Checklist.StepBack());
		Assert.AreEqual(ReviewStep.Name, Checklist.Current);
		Assert.IsTrue(Checklist.StepBack());
		Assert.AreEqual(ReviewStep.Photo, Checklist.Current);
		Assert.IsFalse(Checklist.StepBack());
	}

	/// <summary>Goes straight to the acknowledgements when the application holds no detail to confirm.</summary>
	[TestMethod]
	public void Test_07_NoDetails_Consent()
	{
		PeerReviewChecklist Checklist = new([]);

		Assert.AreEqual(ReviewStep.Consent, Checklist.Current);
		Assert.IsTrue(Checklist.AllDetailsConfirmed);
	}

	/// <summary>Gives all three acknowledgements.</summary>
	private static void Acknowledge(PeerReviewChecklist Checklist)
	{
		Checklist.AcknowledgeResponsibility = true;
		Checklist.ConsentProcessing = true;
		Checklist.ConfirmCorrect = true;
	}
}
