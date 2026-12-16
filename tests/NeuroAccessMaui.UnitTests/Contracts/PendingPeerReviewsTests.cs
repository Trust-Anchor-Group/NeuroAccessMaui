using NeuroAccessMaui.UI.Pages.Contracts.MyContracts.Model;

namespace NeuroAccessMaui.UnitTests.Contracts;

/// <summary>Checks which accepted peer reviews are kept until the user adds them to their ID application.</summary>
[TestClass, TestCategory("Unit")]
public sealed class PendingPeerReviewsTests
{
	/// <summary>Keeps a review the user put off, didn't confirm, wasn't asked about, or that failed on the way, and drops one
	/// that was added, refused by the server, or can't be used.</summary>
	[TestMethod]
	public void Test_01_Keeps_OnlyWhatCanStillBeAdded()
	{
		Assert.IsTrue(PendingPeerReviews.Keeps(PeerReviewOutcome.Later));
		Assert.IsTrue(PendingPeerReviews.Keeps(PeerReviewOutcome.NotConfirmed));
		Assert.IsTrue(PendingPeerReviews.Keeps(PeerReviewOutcome.Failed));
		Assert.IsTrue(PendingPeerReviews.Keeps(PeerReviewOutcome.Offline));
		Assert.IsTrue(PendingPeerReviews.Keeps(PeerReviewOutcome.NotShown));
		Assert.IsFalse(PendingPeerReviews.Keeps(PeerReviewOutcome.Added));
		Assert.IsFalse(PendingPeerReviews.Keeps(PeerReviewOutcome.AlreadyAdded));
		Assert.IsFalse(PendingPeerReviews.Keeps(PeerReviewOutcome.Refused));
		Assert.IsFalse(PendingPeerReviews.Keeps(PeerReviewOutcome.Unusable));
		Assert.IsFalse(PendingPeerReviews.Keeps(PeerReviewOutcome.Discarded));
	}

	/// <summary>Treats only the server's refusals as final, and keeps the review after any other error, such as a failed upload.</summary>
	[TestMethod]
	public void Test_01a_OutcomeOfError_OnlyServerRefusalsAreFinal()
	{
		Assert.AreEqual(PeerReviewOutcome.Refused, PendingPeerReviews.OutcomeOfError(true, "The reviewer is not approved."));
		Assert.AreEqual(PeerReviewOutcome.Refused, PendingPeerReviews.OutcomeOfError(true, null));
		Assert.AreEqual(PeerReviewOutcome.Failed, PendingPeerReviews.OutcomeOfError(false, "Unable to upload attachment."));
		Assert.AreEqual(PeerReviewOutcome.Failed, PendingPeerReviews.OutcomeOfError(false, null));
		Assert.IsTrue(PendingPeerReviews.Keeps(PendingPeerReviews.OutcomeOfError(false, "Service unavailable")));
		Assert.IsFalse(PendingPeerReviews.Keeps(PendingPeerReviews.OutcomeOfError(true, "Forbidden")));
	}

	/// <summary>Reads the refusal of a second review from the same reviewer as the review already being on the server.</summary>
	[TestMethod]
	public void Test_01b_OutcomeOfError_OnlyOnceMeansAlreadyAdded()
	{
		Assert.AreEqual(PeerReviewOutcome.AlreadyAdded,
			PendingPeerReviews.OutcomeOfError(true, "A reviewer can only review the application once."));
		Assert.AreEqual(PeerReviewOutcome.AlreadyAdded,
			PendingPeerReviews.OutcomeOfError(true, "A REVIEWER CAN ONLY REVIEW THE APPLICATION ONCE"));
		Assert.AreEqual(PeerReviewOutcome.Failed,
			PendingPeerReviews.OutcomeOfError(false, "A reviewer can only review the application once."));
	}

	/// <summary>Starts the quiet period only when the user chose Later, keeps it when the user wasn't asked, and ends it otherwise.</summary>
	[TestMethod]
	public void Test_01c_QuietPeriod_OnlyAfterLater()
	{
		Assert.IsTrue(PendingPeerReviews.StartsQuietPeriod(PeerReviewOutcome.Later));
		Assert.IsFalse(PendingPeerReviews.StartsQuietPeriod(PeerReviewOutcome.Failed));
		Assert.IsFalse(PendingPeerReviews.StartsQuietPeriod(PeerReviewOutcome.Offline));
		Assert.IsFalse(PendingPeerReviews.StartsQuietPeriod(PeerReviewOutcome.NotConfirmed));

		Assert.IsTrue(PendingPeerReviews.KeepsQuietPeriod(PeerReviewOutcome.NotShown));
		Assert.IsFalse(PendingPeerReviews.KeepsQuietPeriod(PeerReviewOutcome.Failed));
		Assert.IsFalse(PendingPeerReviews.KeepsQuietPeriod(PeerReviewOutcome.Offline));
		Assert.IsFalse(PendingPeerReviews.KeepsQuietPeriod(PeerReviewOutcome.NotConfirmed));
	}

	/// <summary>Stops a batch of offers after the user put one off, didn't confirm, was offline, or adding it failed.</summary>
	[TestMethod]
	public void Test_01d_StopsBatch_AfterPutOffOrFailure()
	{
		Assert.IsTrue(PendingPeerReviews.StopsBatch(PeerReviewOutcome.Later));
		Assert.IsTrue(PendingPeerReviews.StopsBatch(PeerReviewOutcome.NotConfirmed));
		Assert.IsTrue(PendingPeerReviews.StopsBatch(PeerReviewOutcome.Offline));
		Assert.IsTrue(PendingPeerReviews.StopsBatch(PeerReviewOutcome.Failed));
		Assert.IsFalse(PendingPeerReviews.StopsBatch(PeerReviewOutcome.Added));
		Assert.IsFalse(PendingPeerReviews.StopsBatch(PeerReviewOutcome.AlreadyAdded));
		Assert.IsFalse(PendingPeerReviews.StopsBatch(PeerReviewOutcome.Refused));
		Assert.IsFalse(PendingPeerReviews.StopsBatch(PeerReviewOutcome.Unusable));
	}

	/// <summary>Drops a review the server refused, so it isn't offered again behind a PIN.</summary>
	[TestMethod]
	public void Test_04a_Apply_DropsRefusedReview()
	{
		PendingPeerReview Refused = Review("app1", "reviewer1");

		IReadOnlyList<PendingPeerReview> Pending = PendingPeerReviews.Apply([Refused], Refused, PeerReviewOutcome.Refused);

		Assert.AreEqual(0, Pending.Count);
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

	/// <summary>Offers a review by itself only once while the app runs, also across resumes.</summary>
	[TestMethod]
	public void Test_06_ToOffer_AutomaticOfferOncePerRun()
	{
		DateTime Now = new(2026, 11, 19, 12, 0, 0, DateTimeKind.Utc);
		PendingPeerReview First = Review("app1", "reviewer1");
		PendingPeerReview Second = Review("app1", "reviewer2");
		Dictionary<string, DateTime> Offered = new() { [PendingPeerReviews.Key(First)] = Now.AddDays(-1) };

		IReadOnlyList<PendingPeerReview> ToOffer = PendingPeerReviews.ToOffer([First, Second], Offered, Now, null);

		Assert.AreEqual(1, ToOffer.Count);
		Assert.AreEqual("reviewer2", ToOffer[0].ReviewerId);
	}

	/// <summary>Offers a review again on the application page, but not right after the user was asked about it.</summary>
	[TestMethod]
	public void Test_06a_ToOffer_PageOfferAfterQuietPeriod()
	{
		DateTime Now = new(2026, 11, 19, 12, 0, 0, DateTimeKind.Utc);
		TimeSpan Quiet = TimeSpan.FromMinutes(5);
		PendingPeerReview Recent = Review("app1", "reviewer1");
		PendingPeerReview Earlier = Review("app1", "reviewer2");
		Dictionary<string, DateTime> Offered = new()
		{
			[PendingPeerReviews.Key(Recent)] = Now.AddMinutes(-1),
			[PendingPeerReviews.Key(Earlier)] = Now.AddMinutes(-10)
		};

		IReadOnlyList<PendingPeerReview> ToOffer = PendingPeerReviews.ToOffer([Recent, Earlier], Offered, Now, Quiet);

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
