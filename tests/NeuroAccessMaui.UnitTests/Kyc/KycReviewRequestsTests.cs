using NeuroAccessMaui.Services.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks the rules for the people and review services the user asked to confirm an application: which are kept,
/// which service works now, and how answers and pushed addresses change them.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycReviewRequestsTests
{
	private const string applicationId = "2f1c9a@legal.example.org";
	private const string otherApplicationId = "77b0e4@legal.example.org";
	private static readonly DateTime asked = new(2025, 3, 12, 18, 30, 0, DateTimeKind.Utc);

	/// <summary>Keeps every request through saving and reading, with its kind and state by name.</summary>
	[TestMethod]
	public void Test_01_Serialize_RoundTrips()
	{
		IReadOnlyList<KycReviewRequest> Requests =
		[
			Request("p1", KycReviewRequestKind.Person, "Johan Ek"),
			Request("s1", KycReviewRequestKind.Service, "Example check")
		];

		string Json = KycReviewRequests.Serialize(Requests);
		IReadOnlyList<KycReviewRequest> Read = KycReviewRequests.Deserialize(Json);

		StringAssert.Contains(Json, "\"Service\"");
		StringAssert.Contains(Json, "\"Waiting\"");
		Assert.AreEqual(2, Read.Count);
		Assert.AreEqual("Johan Ek", Read[0].Name);
		Assert.AreEqual(KycReviewRequestKind.Service, Read[1].Kind);
	}

	/// <summary>Reads nothing from broken JSON, and drops requests without a petition or an application.</summary>
	[TestMethod]
	public void Test_02_Deserialize_DropsBrokenAndIncomplete()
	{
		Assert.AreEqual(0, KycReviewRequests.Deserialize("{ not json").Count);
		Assert.AreEqual(0, KycReviewRequests.Deserialize(null).Count);
		Assert.AreEqual(0, KycReviewRequests.Deserialize("[{\"PetitionId\":\"\",\"ApplicationId\":\"a\"}]").Count);
		Assert.AreEqual(0, KycReviewRequests.Deserialize("[{\"PetitionId\":\"p\",\"ApplicationId\":\"\"}]").Count);
	}

	/// <summary>Keeps only the requests for the application that waits for review, and none once it has ended or the
	/// profile holds none.</summary>
	[TestMethod]
	public void Test_03_KeepFor_OnlyTheWaitingApplication()
	{
		KycReviewRequest Other = Request("o1", KycReviewRequestKind.Person, "Sara Lind");
		Other.ApplicationId = otherApplicationId;
		IReadOnlyList<KycReviewRequest> Requests = [Request("p1", KycReviewRequestKind.Person, "Johan Ek"), Other];

		Assert.AreEqual(1, KycReviewRequests.KeepFor(Requests, applicationId.ToUpperInvariant(), true).Count);
		Assert.AreEqual(0, KycReviewRequests.KeepFor(Requests, applicationId, false).Count, "Approved, withdrawn or turned down.");
		Assert.AreEqual(0, KycReviewRequests.KeepFor(Requests, null, true).Count, "The profile holds no application.");
	}

	/// <summary>Keeps at most the newest requests, in the order they were sent.</summary>
	[TestMethod]
	public void Test_03a_KeepFor_Bounded()
	{
		List<KycReviewRequest> Requests = [];
		for (int i = 0; i < KycReviewRequests.MaxCount + 5; i++)
		{
			KycReviewRequest Item = Request("p" + i, KycReviewRequestKind.Person, "Person " + i);
			Item.AskedUtc = asked.AddMinutes(i);
			Requests.Add(Item);
		}

		IReadOnlyList<KycReviewRequest> Kept = KycReviewRequests.KeepFor(Requests, applicationId, true);

		Assert.AreEqual(KycReviewRequests.MaxCount, Kept.Count);
		Assert.AreEqual("p5", Kept[0].PetitionId);
		Assert.AreEqual("p" + (KycReviewRequests.MaxCount + 4), Kept[^1].PetitionId);
	}

	/// <summary>Lets only one review service work at a time: choosing another stops waiting for the first and lets go of its
	/// address.</summary>
	[TestMethod]
	public void Test_04_Add_OneServiceAtATime()
	{
		KycReviewRequest First = Request("s1", KycReviewRequestKind.Service, "First check");
		First.LastUrl = "https://first.example.org/";
		IReadOnlyList<KycReviewRequest> Requests = [First, Request("p1", KycReviewRequestKind.Person, "Johan Ek")];

		IReadOnlyList<KycReviewRequest> After = KycReviewRequests.Add(Requests, Request("s2", KycReviewRequestKind.Service, "Second check"));

		Assert.AreEqual(KycReviewRequestState.Cancelled, KycReviewRequests.Find(After, "s1")?.State);
		Assert.IsNull(KycReviewRequests.Find(After, "s1")?.LastUrl);
		Assert.AreEqual(KycReviewRequestState.Waiting, KycReviewRequests.Find(After, "p1")?.State);
		Assert.AreEqual("s2", KycReviewRequests.PendingService(After, applicationId)?.PetitionId);
		Assert.AreEqual(KycReviewRequestState.Waiting, First.State, "The list that was read is never changed.");
	}

	/// <summary>Records a no from a person as declined, and from a service as failed; a yes is accepted, and confirmed only
	/// once it was added to the application.</summary>
	[TestMethod]
	public void Test_05_Answer_DeclinedOrFailedOrConfirmed()
	{
		IReadOnlyList<KycReviewRequest> Requests =
		[
			Request("p1", KycReviewRequestKind.Person, "Johan Ek"),
			Request("s1", KycReviewRequestKind.Service, "Example check")
		];

		IReadOnlyList<KycReviewRequest> After = KycReviewRequests.Answer(Requests, "p1", false, asked.AddMinutes(5));
		After = KycReviewRequests.Answer(After, "S1", false, asked.AddMinutes(6));

		Assert.AreEqual(KycReviewRequestState.Declined, KycReviewRequests.Find(After, "p1")?.State);
		Assert.AreEqual(KycReviewRequestState.Failed, KycReviewRequests.Find(After, "s1")?.State);
		Assert.AreEqual(asked.AddMinutes(5), KycReviewRequests.Find(After, "p1")?.AnsweredUtc);

		IReadOnlyList<KycReviewRequest> Fresh = [Request("p2", KycReviewRequestKind.Person, "Sara Lind")];
		Fresh = KycReviewRequests.Answer(Fresh, "p2", true, asked.AddMinutes(7));
		Assert.AreEqual(KycReviewRequestState.Accepted, KycReviewRequests.Find(Fresh, "p2")?.State, "Not counted until added.");

		Fresh = KycReviewRequests.Added(Fresh, applicationId, "p2@legal.example.org", asked.AddMinutes(8));
		Assert.AreEqual(KycReviewRequestState.Confirmed, KycReviewRequests.Find(Fresh, "p2")?.State);

		Fresh = KycReviewRequests.Answer(Fresh, "p2", false, asked.AddMinutes(9));
		Assert.AreEqual(KycReviewRequestState.Confirmed, KycReviewRequests.Find(Fresh, "p2")?.State, "An added confirmation stays.");
		Assert.AreEqual(KycReviewRequestState.Failed,
			KycReviewRequests.Find(KycReviewRequests.Added(After, applicationId, "s1@legal.example.org", asked), "s1")?.State,
			"A service that failed is not confirmed by a later review from the same legal ID.");
	}

	/// <summary>Keeps a pushed address only for a request to a service that still waits, and lets it go when the service
	/// fails or is cancelled.</summary>
	[TestMethod]
	public void Test_06_Address_OnlyWhileServiceWaits()
	{
		IReadOnlyList<KycReviewRequest> Requests =
		[
			Request("p1", KycReviewRequestKind.Person, "Johan Ek"),
			Request("s1", KycReviewRequestKind.Service, "Example check")
		];

		IReadOnlyList<KycReviewRequest> After = KycReviewRequests.SetAddress(Requests, "p1", "https://evil.example.com/", asked);
		Assert.IsNull(KycReviewRequests.Find(After, "p1")?.LastUrl, "A person never pushes an address.");

		After = KycReviewRequests.SetAddress(After, "s1", "https://check.example.org/", asked);
		Assert.AreEqual("https://check.example.org/", KycReviewRequests.Find(After, "s1")?.LastUrl);

		IReadOnlyList<KycReviewRequest> Failed = KycReviewRequests.FailService(After, applicationId, asked.AddMinutes(1));
		Assert.AreEqual(KycReviewRequestState.Failed, KycReviewRequests.Find(Failed, "s1")?.State);
		Assert.IsNull(KycReviewRequests.Find(Failed, "s1")?.LastUrl);
		Assert.IsNull(KycReviewRequests.Find(KycReviewRequests.SetAddress(Failed, "s1", "https://late.example.org/", asked), "s1")?.LastUrl);

		IReadOnlyList<KycReviewRequest> Cancelled = KycReviewRequests.Cancel(After, "s1");
		Assert.AreEqual(KycReviewRequestState.Cancelled, KycReviewRequests.Find(Cancelled, "s1")?.State);
		Assert.IsNull(KycReviewRequests.Find(Cancelled, "s1")?.LastUrl);
		Assert.IsFalse(KycReviewRequests.WaitsForService(KycReviewRequests.Find(Cancelled, "s1")));
	}

	/// <summary>Shows a service on its own while it works, and after it failed until the user has seen that; otherwise the
	/// ways to choose from.</summary>
	[TestMethod]
	public void Test_07_ActiveService_WaitingOrUnseenFailure()
	{
		IReadOnlyList<KycReviewRequest> Requests = [Request("s1", KycReviewRequestKind.Service, "Example check")];
		Assert.AreEqual("s1", KycReviewRequests.ActiveService(Requests, applicationId)?.PetitionId);

		IReadOnlyList<KycReviewRequest> Failed = KycReviewRequests.FailService(Requests, applicationId, asked);
		Assert.AreEqual(KycReviewRequestState.Failed, KycReviewRequests.ActiveService(Failed, applicationId)?.State);

		IReadOnlyList<KycReviewRequest> Seen = KycReviewRequests.SeeFailure(Failed, "s1");
		Assert.IsNull(KycReviewRequests.ActiveService(Seen, applicationId));
		Assert.IsNull(KycReviewRequests.ActiveService(KycReviewRequests.Cancel(Requests, "s1"), applicationId));
		Assert.IsNull(KycReviewRequests.ActiveService(Requests, otherApplicationId));
	}

	/// <summary>Lists who was asked, newest first, without the services the user stopped waiting for.</summary>
	[TestMethod]
	public void Test_08_Listed_NewestFirstWithoutCancelled()
	{
		KycReviewRequest Later = Request("p2", KycReviewRequestKind.Person, "Sara Lind");
		Later.AskedUtc = asked.AddHours(1);
		IReadOnlyList<KycReviewRequest> Requests = KycReviewRequests.Cancel(
			[Request("p1", KycReviewRequestKind.Person, "Johan Ek"), Later, Request("s1", KycReviewRequestKind.Service, "Example check")], "s1");

		IReadOnlyList<KycReviewRequest> Listed = KycReviewRequests.Listed(Requests, applicationId);

		CollectionAssert.AreEqual(new[] { "p2", "p1" }, Listed.Select(Request => Request.PetitionId).ToArray());
	}

	/// <summary>Names a review after the service whose legal ID signed it.</summary>
	[TestMethod]
	public void Test_09_ServiceOfReviewer_ByLegalId()
	{
		KycReviewRequest Service = Request("s1", KycReviewRequestKind.Service, "Example check");
		Service.ReviewerId = "neuron@legal.example.org";
		IReadOnlyList<KycReviewRequest> Requests = [Request("p1", KycReviewRequestKind.Person, "Johan Ek"), Service];

		Assert.AreEqual("Example check", KycReviewRequests.ServiceOfReviewer(Requests, applicationId, "NEURON@legal.example.org")?.Name);
		Assert.IsNull(KycReviewRequests.ServiceOfReviewer(Requests, applicationId, "p1@legal.example.org"));
		Assert.IsNull(KycReviewRequests.ServiceOfReviewer(Requests, applicationId, null));
	}

	/// <summary>Opens a service's first address by itself only shortly after the user chose to continue, and only while the
	/// application's page shows.</summary>
	[TestMethod]
	public void Test_10_OpensByItself_ShortlyAndOnThePage()
	{
		Assert.IsTrue(KycReviewRequests.OpensByItself(asked, asked.AddSeconds(30), true));
		Assert.IsTrue(KycReviewRequests.OpensByItself(asked, asked + KycReviewRequests.AutoOpenWindow, true));
		Assert.IsFalse(KycReviewRequests.OpensByItself(asked, asked + KycReviewRequests.AutoOpenWindow + TimeSpan.FromSeconds(1), true));
		Assert.IsFalse(KycReviewRequests.OpensByItself(asked, asked.AddSeconds(30), false), "The page doesn't show.");
		Assert.IsFalse(KycReviewRequests.OpensByItself(asked, asked.AddSeconds(-1), true));
	}

	/// <summary>Tells a service as used once it answered or was cancelled, never while it works or for a person.</summary>
	[TestMethod]
	public void Test_11_ServiceWasUsed_AnsweredOrCancelled()
	{
		IReadOnlyList<KycReviewRequest> Requests =
		[
			Request("s1", KycReviewRequestKind.Service, "Example check"),
			Request("p1", KycReviewRequestKind.Person, "Johan Ek")
		];

		Assert.IsFalse(KycReviewRequests.ServiceWasUsed(Requests, applicationId));
		Assert.IsFalse(KycReviewRequests.ServiceWasUsed(KycReviewRequests.Answer(Requests, "p1", false, asked), applicationId));
		Assert.IsTrue(KycReviewRequests.ServiceWasUsed(KycReviewRequests.Cancel(Requests, "s1"), applicationId));
		Assert.IsTrue(KycReviewRequests.ServiceWasUsed(KycReviewRequests.FailService(Requests, applicationId, asked), applicationId));
		Assert.IsFalse(KycReviewRequests.ServiceWasUsed(KycReviewRequests.Cancel(Requests, "s1"), otherApplicationId));
	}

	/// <summary>Compares chat addresses without their resources and case, and never matches a missing one.</summary>
	[TestMethod]
	public void Test_12_SameAddress_BareAndCaseless()
	{
		Assert.IsTrue(KycReviewRequests.SameAddress("Neuron@Example.org/abc", "neuron@example.org"));
		Assert.IsFalse(KycReviewRequests.SameAddress("neuron@example.org", "legal.example.org"));
		Assert.IsFalse(KycReviewRequests.SameAddress(null, "neuron@example.org"));
		Assert.IsFalse(KycReviewRequests.SameAddress(null, null));
	}

	/// <summary>Opens a service's questions or page, once they were read, only while the request still waits at the same
	/// address for the current application, on the page, and the first address only shortly after Continue.</summary>
	[TestMethod]
	public void Test_13_MayOpenAfterFetch_StillWaitingOnThePage()
	{
		const string Url = "https://review.example.org/check?jwt=abc";
		KycReviewRequest Service = Request("s1", KycReviewRequestKind.Service, "Example check");
		Service.LastUrl = Url;
		KycReviewRequest Person = Request("p1", KycReviewRequestKind.Person, "Johan Ek");
		Person.LastUrl = Url;
		KycReviewRequest Cancelled = KycReviewRequests.Cancel([Service], "s1")[0];

		Assert.IsTrue(KycReviewRequests.MayOpenAfterFetch(Service, Url, true, true, null, asked.AddHours(1)));
		Assert.IsTrue(KycReviewRequests.MayOpenAfterFetch(Service, Url, true, true, asked, asked.AddMinutes(2)));
		Assert.IsFalse(KycReviewRequests.MayOpenAfterFetch(Service, Url, true, true, asked, asked.AddMinutes(2).AddSeconds(1)));
		Assert.IsFalse(KycReviewRequests.MayOpenAfterFetch(Service, Url, true, false, null, asked));
		Assert.IsFalse(KycReviewRequests.MayOpenAfterFetch(Service, Url, false, true, null, asked));
		Assert.IsFalse(KycReviewRequests.MayOpenAfterFetch(Service, "https://review.example.org/other", true, true, null, asked));
		Assert.IsFalse(KycReviewRequests.MayOpenAfterFetch(Cancelled, Url, true, true, null, asked));
		Assert.IsFalse(KycReviewRequests.MayOpenAfterFetch(Person, Url, true, true, null, asked));
		Assert.IsFalse(KycReviewRequests.MayOpenAfterFetch(null, Url, true, true, null, asked));
	}

	/// <summary>Continues in the browser from a service's questions only while the request still waits, for the current
	/// application, and the address is still the last one the service pushed.</summary>
	[TestMethod]
	public void Test_14_MayContinueInBrowser_LastAddressWhileWaiting()
	{
		const string Url = "https://review.example.org/check?jwt=abc";
		KycReviewRequest Service = Request("s1", KycReviewRequestKind.Service, "Example check");
		Service.LastUrl = Url;
		KycReviewRequest Newer = KycReviewRequests.SetAddress([Service], "s1", "https://review.example.org/check?jwt=def", asked)[0];
		KycReviewRequest Cancelled = KycReviewRequests.Cancel([Service], "s1")[0];
		KycReviewRequest Failed = KycReviewRequests.Answer([Service], "s1", false, asked)[0];

		Assert.IsTrue(KycReviewRequests.MayContinueInBrowser(Service, Url, true));
		Assert.IsFalse(KycReviewRequests.MayContinueInBrowser(Service, Url, false));
		Assert.IsFalse(KycReviewRequests.MayContinueInBrowser(Newer, Url, true));
		Assert.IsFalse(KycReviewRequests.MayContinueInBrowser(Cancelled, Url, true));
		Assert.IsFalse(KycReviewRequests.MayContinueInBrowser(Failed, Url, true));
		Assert.IsFalse(KycReviewRequests.MayContinueInBrowser(null, Url, true));
	}

	private static KycReviewRequest Request(string PetitionId, KycReviewRequestKind Kind, string Name)
	{
		return new KycReviewRequest
		{
			PetitionId = PetitionId,
			ApplicationId = applicationId,
			Kind = Kind,
			Name = Name,
			ReviewerId = PetitionId + "@legal.example.org",
			AskedUtc = asked,
			State = KycReviewRequestState.Waiting
		};
	}
}
