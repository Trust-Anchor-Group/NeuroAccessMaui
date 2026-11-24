using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Identity.Card;
using NeuroAccessMaui.Services.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks what a review message from the server is taken for, by who sends it and what the app knows, and what a
/// review means for the application: a service that could not confirm the user never replaces the automatic result or turns
/// the application down, and nothing from another address is taken for either.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycReviewRoutingTests
{
	private const string applicationId = "2f1c9a@legal.example.org";
	private const string olderApplicationId = "77b0e4@legal.example.org";

	/// <summary>Takes the first message from the legal component about a recorded application, with no review stored, for its
	/// automatic result.</summary>
	[TestMethod]
	public void Test_01_FirstMessageFromComponent_IsAutomaticResult()
	{
		Assert.AreEqual(KycReviewRoute.AutomaticResult, KycReviewRouting.Route(Facts()));
		Assert.AreEqual(KycReviewRoute.AutomaticResult, KycReviewRouting.Route(Facts(Code: "ServiceFailed")),
			"An automatic result with a service error still leaves details open.");
	}

	/// <summary>Holds the first result of an application the app has not yet recorded as sent, so it is never lost.</summary>
	[TestMethod]
	public void Test_02_UnrecordedApplication_IsHeld()
	{
		Assert.AreEqual(KycReviewRoute.Held, KycReviewRouting.Route(Facts(HasReference: false)));
	}

	/// <summary>Takes a message from the service that works on the application, once the automatic result is stored, for the
	/// service's answer, also when it lists details as wrong.</summary>
	[TestMethod]
	public void Test_03_FromWaitingService_IsServiceResult()
	{
		Assert.AreEqual(KycReviewRoute.ServiceResult,
			KycReviewRouting.Route(Facts(FromLegalComponent: false, FromWaitingService: true, HasStoredReview: true, Code: "UnableReview")));
		Assert.AreEqual(KycReviewRoute.ServiceResult,
			KycReviewRouting.Route(Facts(FromLegalComponent: false, FromWaitingService: true, HasStoredReview: true, Code: "PNrMismatch")));
		Assert.AreEqual(KycReviewRoute.Ignored,
			KycReviewRouting.Route(Facts(FromLegalComponent: false, FromWaitingService: true, HasStoredReview: false)),
			"A service is offered only after the automatic result.");
	}

	/// <summary>Never replaces a stored review, also one an earlier version of the app stored, and never takes a message after
	/// a service was used, or an UnableReview, for a new automatic result.</summary>
	[TestMethod]
	public void Test_04_LaterOrServiceMessages_AreIgnored()
	{
		Assert.AreEqual(KycReviewRoute.Ignored, KycReviewRouting.Route(Facts(HasStoredReview: true)));
		Assert.AreEqual(KycReviewRoute.Ignored, KycReviewRouting.Route(Facts(ServiceWasUsed: true)));
		Assert.AreEqual(KycReviewRoute.Ignored, KycReviewRouting.Route(Facts(Code: "unablereview")));
		Assert.AreEqual(KycReviewRoute.Ignored, KycReviewRouting.Route(Facts(HasReference: false, Code: "UnableReview")));
	}

	/// <summary>Takes nothing from another address: not an automatic result unless it comes from the legal component, and not
	/// a service's answer unless it comes from the address that holds the service's legal ID.</summary>
	[TestMethod]
	public void Test_04a_OtherSenders_AreIgnored()
	{
		Assert.AreEqual(KycReviewRoute.Ignored, KycReviewRouting.Route(Facts(FromLegalComponent: false)));
		Assert.AreEqual(KycReviewRoute.Ignored, KycReviewRouting.Route(Facts(FromLegalComponent: false, HasReference: false)));
		Assert.AreEqual(KycReviewRoute.Ignored,
			KycReviewRouting.Route(Facts(FromLegalComponent: false, FromWaitingService: false, HasStoredReview: true)));
	}

	/// <summary>Drops a message that names no application.</summary>
	[TestMethod]
	public void Test_04b_NoApplication_IsIgnored()
	{
		Assert.AreEqual(KycReviewRoute.Ignored, KycReviewRouting.Route(Facts(ApplicationId: "")));
		Assert.AreEqual(KycReviewRoute.Ignored, KycReviewRouting.Route(Facts(ApplicationId: null)));
	}

	/// <summary>Turns an application down only for wrong details or photos, or a mistake in what the user sent; never for a
	/// service or server error, whatever the code says.</summary>
	[TestMethod]
	public void Test_05_IsInvalid_OnlyForTheUsersMistakes()
	{
		ApplicationReview ServiceError = new()
		{
			Code = "ServiceFailed",
			Errors = [new ApplicationReviewError("Service", "Service failed to process request", "ServiceFailed", null, "en")],
			UnvalidatedClaims = ["ADDR"]
		};
		ApplicationReview ClientError = new()
		{
			Code = "MissingPNr",
			Errors = [new ApplicationReviewError("Client", "Application does not contain a personal number", "MissingPNr", null, "en")]
		};
		ApplicationReview Unable = new() { Code = "UnableReview", Message = "Unable to validate the review." };

		Assert.IsFalse(IdCardStateMapper.IsInvalid(ServiceError));
		Assert.IsFalse(IdCardStateMapper.IsInvalid(Unable));
		Assert.IsTrue(IdCardStateMapper.IsInvalid(ClientError));
		Assert.IsTrue(IdCardStateMapper.IsInvalid(new ApplicationReview { InvalidPhotos = ["ProfilePhoto"] }));
		Assert.IsFalse(IdCardStateMapper.IsInvalid(null));
	}

	/// <summary>Leaves details open only when nothing is wrong and some details or photos could not be confirmed.</summary>
	[TestMethod]
	public void Test_06_LeavesDetailsOpen_NothingWrongSomethingOpen()
	{
		Assert.IsTrue(IdCardStateMapper.LeavesDetailsOpen(new ApplicationReview { Code = "ManualReview", UnvalidatedClaims = ["ADDR"] }));
		Assert.IsTrue(IdCardStateMapper.LeavesDetailsOpen(new ApplicationReview { UnvalidatedPhotos = ["ProfilePhoto.jpg"] }));
		Assert.IsFalse(IdCardStateMapper.LeavesDetailsOpen(new ApplicationReview { Code = "ManualReview" }), "Nothing open.");
		Assert.IsFalse(IdCardStateMapper.LeavesDetailsOpen(new ApplicationReview { UnvalidatedClaims = ["ADDR"], InvalidClaims = ["PNR"] }));
		Assert.IsFalse(IdCardStateMapper.LeavesDetailsOpen(null));
		Assert.IsFalse(IdCardStateMapper.LeavesDetailsOpen(new ApplicationReview { UnvalidatedClaims = ["JID", "DEVICE_ID"] }),
			"The chat address and the device are not details the user gave.");
	}

	/// <summary>Reads a review only against the application it names; a review kept by an earlier version names none and
	/// stays with the application it is stored with.</summary>
	[TestMethod]
	public void Test_07_IsFor_TheApplicationItNames()
	{
		ApplicationReview Named = new() { ApplicationId = applicationId };

		Assert.IsTrue(IdCardStateMapper.IsFor(Named, applicationId.ToUpperInvariant()));
		Assert.IsFalse(IdCardStateMapper.IsFor(Named, olderApplicationId));
		Assert.IsFalse(IdCardStateMapper.IsFor(Named, null));
		Assert.IsTrue(IdCardStateMapper.IsFor(new ApplicationReview(), olderApplicationId));
		Assert.IsFalse(IdCardStateMapper.IsFor(null, applicationId));
	}

	private static KycReviewFacts Facts(string? ApplicationId = applicationId, string? Code = "ManualReview", bool FromLegalComponent = true,
		bool FromWaitingService = false, bool HasReference = true, bool HasStoredReview = false, bool ServiceWasUsed = false)
	{
		return new KycReviewFacts
		{
			ApplicationId = ApplicationId,
			Code = Code,
			FromLegalComponent = FromLegalComponent,
			FromWaitingService = FromWaitingService,
			HasReference = HasReference,
			HasStoredReview = HasStoredReview,
			ServiceWasUsed = ServiceWasUsed
		};
	}
}
