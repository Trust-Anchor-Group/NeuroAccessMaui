using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model;

namespace NeuroAccessMaui.UnitTests.Contracts;

/// <summary>Checks which accepted peer reviews are kept until the user adds them to their ID application.</summary>
[TestClass, TestCategory("Unit")]
public sealed class PendingPeerReviewsTests
{
	/// <summary>Keeps a review the user put off, didn't confirm, or that couldn't be added, and drops one that was added or can't be used.</summary>
	[TestMethod]
	public void Test_01_Keeps_UnlessAddedOrDiscarded()
	{
		Assert.IsTrue(PendingPeerReviews.Keeps(PeerReviewOutcome.Later));
		Assert.IsTrue(PendingPeerReviews.Keeps(PeerReviewOutcome.NotConfirmed));
		Assert.IsTrue(PendingPeerReviews.Keeps(PeerReviewOutcome.Failed));
		Assert.IsFalse(PendingPeerReviews.Keeps(PeerReviewOutcome.Added));
		Assert.IsFalse(PendingPeerReviews.Keeps(PeerReviewOutcome.Discarded));
	}

	/// <summary>Keeps a new review the user didn't add.</summary>
	[TestMethod]
	public void Test_02_Apply_KeepsNewReview()
	{
		IReadOnlyList<PendingPeerReview> Pending = PendingPeerReviews.Apply([], Review("app1", "reviewer1"), PeerReviewOutcome.Later);

		Assert.AreEqual(1, Pending.Count);
		Assert.AreEqual("reviewer1", Pending[0].ReviewerId);
	}

	/// <summary>Replaces an older review from the same reviewer of the same application, ignoring case, instead of keeping both.</summary>
	[TestMethod]
	public void Test_03_Apply_ReplacesSameReviewerAndApplication()
	{
		PendingPeerReview Older = Review("app1", "reviewer1", "old");
		PendingPeerReview Newer = Review("APP1", "Reviewer1", "new");
		PendingPeerReview Other = Review("app1", "reviewer2");

		IReadOnlyList<PendingPeerReview> Pending = PendingPeerReviews.Apply([Older, Other], Newer, PeerReviewOutcome.NotConfirmed);

		Assert.AreEqual(2, Pending.Count);
		Assert.IsTrue(Pending.Any(Kept => Kept.Signature == "new"));
		Assert.IsFalse(Pending.Any(Kept => Kept.Signature == "old"));
	}

	/// <summary>Drops a review once it was added, and keeps the others.</summary>
	[TestMethod]
	public void Test_04_Apply_DropsAddedReview()
	{
		PendingPeerReview Added = Review("app1", "reviewer1");
		PendingPeerReview Other = Review("app1", "reviewer2");

		IReadOnlyList<PendingPeerReview> Pending = PendingPeerReviews.Apply([Added, Other], Added, PeerReviewOutcome.Added);

		Assert.AreEqual(1, Pending.Count);
		Assert.AreEqual("reviewer2", Pending[0].ReviewerId);
	}

	/// <summary>Keeps only the reviews of the current application, and none when there is no application.</summary>
	[TestMethod]
	public void Test_05_ForApplication_DropsOtherApplications()
	{
		PendingPeerReview[] Pending = [Review("app1", "reviewer1"), Review("app2", "reviewer1"), Review("App1", "reviewer2")];

		Assert.AreEqual(2, PendingPeerReviews.ForApplication(Pending, "app1").Count);
		Assert.AreEqual(1, PendingPeerReviews.ForApplication(Pending, "app2").Count);
		Assert.AreEqual(0, PendingPeerReviews.ForApplication(Pending, "app3").Count);
		Assert.AreEqual(0, PendingPeerReviews.ForApplication(Pending, null).Count);
	}

	/// <summary>Offers a review by itself only once while the app is open.</summary>
	[TestMethod]
	public void Test_06_NotYetOffered_SkipsOffered()
	{
		PendingPeerReview First = Review("app1", "reviewer1");
		PendingPeerReview Second = Review("app1", "reviewer2");
		HashSet<string> Offered = [PendingPeerReviews.Key(First)];

		IReadOnlyList<PendingPeerReview> ToOffer = PendingPeerReviews.NotYetOffered([First, Second], Offered);

		Assert.AreEqual(1, ToOffer.Count);
		Assert.AreEqual("reviewer2", ToOffer[0].ReviewerId);
	}

	/// <summary>Saves and reads kept reviews, and reads nothing from missing, broken or incomplete JSON.</summary>
	[TestMethod]
	public void Test_07_Serialize_RoundTripsAndToleratesBadJson()
	{
		PendingPeerReview Kept = Review("app1", "reviewer1");
		IReadOnlyList<PendingPeerReview> Read = PendingPeerReviews.Deserialize(PendingPeerReviews.Serialize([Kept]));

		Assert.AreEqual(1, Read.Count);
		Assert.AreEqual(Kept.ApplicationId, Read[0].ApplicationId);
		Assert.AreEqual(Kept.ApplicationXml, Read[0].ApplicationXml);
		Assert.AreEqual(Kept.ReviewerId, Read[0].ReviewerId);
		Assert.AreEqual(Kept.ReviewerXml, Read[0].ReviewerXml);
		Assert.AreEqual(Kept.Signature, Read[0].Signature);
		Assert.AreEqual(Kept.Received, Read[0].Received);

		Assert.AreEqual(0, PendingPeerReviews.Deserialize(null).Count);
		Assert.AreEqual(0, PendingPeerReviews.Deserialize("not json").Count);
		Assert.AreEqual(0, PendingPeerReviews.Deserialize("[{\"ApplicationId\":\"app1\"}]").Count);
	}

	private static PendingPeerReview Review(string ApplicationId, string ReviewerId, string Signature = "c2lnbmF0dXJl")
	{
		return new PendingPeerReview()
		{
			ApplicationId = ApplicationId,
			ApplicationXml = "<identity id='" + ApplicationId + "'/>",
			ReviewerId = ReviewerId,
			ReviewerXml = "<identity id='" + ReviewerId + "'/>",
			Signature = Signature,
			Received = new DateTime(2026, 11, 19, 10, 0, 0, DateTimeKind.Utc)
		};
	}
}
