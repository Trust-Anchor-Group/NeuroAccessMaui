using NeuroAccessMaui.Services.Notification;

namespace NeuroAccessMaui.UnitTests.Notifications;

/// <summary>Checks which notifications the list shows, what removing one does, and when a request stops waiting by itself.</summary>
[TestClass, TestCategory("Unit")]
public sealed class NotificationClearingTests
{
	private static readonly DateTime received = new(2026, 11, 23, 12, 0, 0, DateTimeKind.Utc);

	/// <summary>The bytes of a website's sign-in, in Base64, as the request's extras keep them.</summary>
	private const string signInContent = "++//ECA=";

	/// <summary>The same bytes in Base64 for URLs, which a server's sign-in uses as the petition ID.</summary>
	private const string signInPetitionId = "--__ECA";

	private static readonly NotificationRequestKind[] requestKinds =
	[
		NotificationRequestKind.IdRequest,
		NotificationRequestKind.Signature,
		NotificationRequestKind.PeerReview,
		NotificationRequestKind.ContractAccess,
		NotificationRequestKind.ContractInvitation,
		NotificationRequestKind.ContactRequest,
		NotificationRequestKind.ThingAccess
	];

	/// <summary>A notice is listed until the user removes it, read or not.</summary>
	[TestMethod]
	public void Test_01_IsListed_NoticeUntilRemoved()
	{
		Assert.IsTrue(NotificationRequests.IsListed(NotificationRequestKind.None, NotificationState.Delivered, false));
		Assert.IsTrue(NotificationRequests.IsListed(NotificationRequestKind.None, NotificationState.Consumed, false), "An opened notice stays listed.");
		Assert.IsFalse(NotificationRequests.IsListed(NotificationRequestKind.None, NotificationState.Delivered, true));
	}

	/// <summary>A request is listed while it waits, and goes once it is answered, declined or has expired, or the user removed it.</summary>
	[TestMethod]
	public void Test_02_IsListed_RequestWhileWaiting()
	{
		foreach (NotificationRequestKind Kind in requestKinds)
		{
			Assert.IsTrue(NotificationRequests.IsListed(Kind, NotificationState.New, false), Kind.ToString());
			Assert.IsTrue(NotificationRequests.IsListed(Kind, NotificationState.Read, false), Kind + " stays listed once read.");
			Assert.IsFalse(NotificationRequests.IsListed(Kind, NotificationState.Consumed, false), Kind + " goes once answered.");
			Assert.IsFalse(NotificationRequests.IsListed(Kind, NotificationState.Read, true), Kind + " goes once removed.");
		}
	}

	/// <summary>Removing deletes a notice, and only hides a request, so it is not answered and its record is kept.</summary>
	[TestMethod]
	public void Test_03_DismissalOf_DeleteNoticeHideRequest()
	{
		Assert.AreEqual(NotificationDismissal.Delete, NotificationRequests.DismissalOf(NotificationRequestKind.None));

		foreach (NotificationRequestKind Kind in requestKinds)
			Assert.AreEqual(NotificationDismissal.Hide, NotificationRequests.DismissalOf(Kind), Kind.ToString());
	}

	/// <summary>Removing a request that still waits asks first; a notice, or a request no longer waiting, goes at once.</summary>
	[TestMethod]
	public void Test_04_AsksBeforeDismissing_OnlyWaitingRequests()
	{
		foreach (NotificationRequestKind Kind in requestKinds)
		{
			Assert.IsTrue(NotificationRequests.AsksBeforeDismissing(Kind, NotificationState.Delivered), Kind.ToString());
			Assert.IsTrue(NotificationRequests.AsksBeforeDismissing(Kind, NotificationState.Read), Kind.ToString());
			Assert.IsFalse(NotificationRequests.AsksBeforeDismissing(Kind, NotificationState.Consumed), Kind.ToString());
		}

		Assert.IsFalse(NotificationRequests.AsksBeforeDismissing(NotificationRequestKind.None, NotificationState.New));
	}

	/// <summary>A removed request can still be answered where it lives; ID, signature and peer review requests live nowhere else.</summary>
	[TestMethod]
	public void Test_05_PlaceOf_WhereARemovedRequestIsAnswered()
	{
		Assert.AreEqual(NotificationRequestPlace.Contracts, NotificationRequests.PlaceOf(NotificationRequestKind.ContractInvitation));
		Assert.AreEqual(NotificationRequestPlace.Contracts, NotificationRequests.PlaceOf(NotificationRequestKind.ContractAccess));
		Assert.AreEqual(NotificationRequestPlace.Contacts, NotificationRequests.PlaceOf(NotificationRequestKind.ContactRequest));
		Assert.AreEqual(NotificationRequestPlace.Things, NotificationRequests.PlaceOf(NotificationRequestKind.ThingAccess));
		Assert.AreEqual(NotificationRequestPlace.NotificationsOnly, NotificationRequests.PlaceOf(NotificationRequestKind.IdRequest));
		Assert.AreEqual(NotificationRequestPlace.NotificationsOnly, NotificationRequests.PlaceOf(NotificationRequestKind.Signature));
		Assert.AreEqual(NotificationRequestPlace.NotificationsOnly, NotificationRequests.PlaceOf(NotificationRequestKind.PeerReview));
	}

	/// <summary>A copy of a removed request that still waits, from the same sender, such as its push or a contact request sent again on connecting, does not bring it back.</summary>
	[TestMethod]
	public void Test_06_StaysHiddenWhenRepeated_WaitingCopyFromSameSender()
	{
		NotificationRequest? Contact = Request("OpenPresenceRequest", "Messages", "johan@example.org", "ContactRequest:johan@example.org", "{}");
		NotificationRequest? Thing = Request("OpenPresenceRequest", "Provisioning", "alice@example.org", "Read|k1|alice@example.org", "{}");
		NotificationRequest? IdRequest = Request("OpenPetition", "Petitions", "erik@example.org/phone", "p1",
			"{\"petitionId\":\"p1\",\"requestedIdentityId\":\"id1\"}");
		NotificationRequest? IdRequestPush = Request("OpenPetition", "Petitions", null, "p1",
			"{\"petitionId\":\"p1\",\"requestedIdentityId\":\"id1\",\"from\":\"Erik@Example.org\"}");

		Assert.IsTrue(NotificationRequests.StaysHiddenWhenRepeated(Contact, NotificationState.Read, Contact));
		Assert.IsTrue(NotificationRequests.StaysHiddenWhenRepeated(Thing, NotificationState.Delivered, Thing));
		Assert.IsTrue(NotificationRequests.StaysHiddenWhenRepeated(IdRequest, NotificationState.Read, IdRequestPush),
			"The push names the same sender, without the resource.");
	}

	/// <summary>Once a removed request is answered, the same person asking again is a new request, which shows and waits again.</summary>
	[TestMethod]
	public void Test_06a_StaysHiddenWhenRepeated_AnsweredThenAskedAgain_Shows()
	{
		NotificationRequest? Thing = Request("OpenPresenceRequest", "Provisioning", "alice@example.org", "Read|k1|alice@example.org", "{}");
		NotificationRequest? Contact = Request("OpenPresenceRequest", "Messages", "johan@example.org", "ContactRequest:johan@example.org", "{}");

		Assert.IsFalse(NotificationRequests.StaysHiddenWhenRepeated(Thing, NotificationState.Consumed, Thing),
			"Answered in My things, then asked again.");
		Assert.IsFalse(NotificationRequests.StaysHiddenWhenRepeated(Contact, NotificationState.Consumed, Contact),
			"Marked answered on a tap, then asked again.");
	}

	/// <summary>A real invitation to a contract shows after a forged one to the same contract, from someone else, was removed.</summary>
	[TestMethod]
	public void Test_06b_StaysHiddenWhenRepeated_InvitationFromOtherSender_Shows()
	{
		NotificationRequest? Forged = Request("OpenContract", "Contracts", "c1", "c1",
			"{\"contractId\":\"c1\",\"kind\":\"invitation\",\"fromJid\":\"mallory@evil.example\"}");
		NotificationRequest? Real = Request("OpenContract", "Contracts", "c1", "c1",
			"{\"contractId\":\"c1\",\"kind\":\"invitation\",\"fromJid\":\"lucas@example.org\"}");
		NotificationRequest? RealPush = Request("OpenContract", "Contracts", "c1", "c1",
			"{\"contractId\":\"c1\",\"kind\":\"invitation\",\"fromJid\":\"lucas@example.org/phone\"}");

		Assert.IsFalse(NotificationRequests.StaysHiddenWhenRepeated(Forged, NotificationState.Delivered, Real));
		Assert.IsTrue(NotificationRequests.StaysHiddenWhenRepeated(Real, NotificationState.Delivered, RealPush),
			"A copy of the same invitation, from the same sender, stays hidden.");
	}

	/// <summary>A copy whose sender can't be shown to be the same, of another kind, or of a notice, is never dropped.</summary>
	[TestMethod]
	public void Test_06c_StaysHiddenWhenRepeated_UnknownOrOther_Shows()
	{
		NotificationRequest? NoSender = Request("OpenContract", "Contracts", "c1", "c1", "{\"contractId\":\"c1\",\"kind\":\"invitation\"}");
		NotificationRequest? Real = Request("OpenContract", "Contracts", "c1", "c1",
			"{\"contractId\":\"c1\",\"kind\":\"invitation\",\"fromJid\":\"lucas@example.org\"}");
		NotificationRequest? Contact = Request("OpenPresenceRequest", "Messages", "johan@example.org", "x", "{}");
		NotificationRequest? Thing = Request("OpenPresenceRequest", "Provisioning", "johan@example.org", "x", "{}");

		Assert.IsFalse(NotificationRequests.StaysHiddenWhenRepeated(NoSender, NotificationState.Delivered, NoSender));
		Assert.IsFalse(NotificationRequests.StaysHiddenWhenRepeated(NoSender, NotificationState.Delivered, Real));
		Assert.IsFalse(NotificationRequests.StaysHiddenWhenRepeated(Contact, NotificationState.Delivered, Thing), "Another kind of request.");
		Assert.IsFalse(NotificationRequests.StaysHiddenWhenRepeated(null, NotificationState.Delivered, null), "A notice is deleted, never hidden.");
	}

	/// <summary>A waiting request is never pruned while it can still be answered somewhere; anything else may be.</summary>
	[TestMethod]
	public void Test_07_IsPrunable_WaitingRequestsKept()
	{
		Assert.IsFalse(NotificationRequests.IsPrunable(NotificationRequestKind.IdRequest, NotificationState.Read, false));
		Assert.IsTrue(NotificationRequests.IsPrunable(NotificationRequestKind.IdRequest, NotificationState.Read, true),
			"A removed ID request can't be answered anywhere else.");
		Assert.IsFalse(NotificationRequests.IsPrunable(NotificationRequestKind.ContactRequest, NotificationState.Read, true),
			"A removed contact request still waits in Contacts, and keeps a sent-again copy hidden.");
		Assert.IsFalse(NotificationRequests.IsPrunable(NotificationRequestKind.ContractAccess, NotificationState.Read, true));
		Assert.IsTrue(NotificationRequests.IsPrunable(NotificationRequestKind.IdRequest, NotificationState.Consumed, false));
		Assert.IsTrue(NotificationRequests.IsPrunable(NotificationRequestKind.None, NotificationState.New, false));
	}

	/// <summary>A signature request whose petition ID is its content in Base64 for URLs is a website's sign-in, as the server's quick login makes it.</summary>
	[TestMethod]
	public void Test_08_IsWebsiteSignIn_ServerForm()
	{
		Assert.IsTrue(NotificationRequests.IsWebsiteSignIn("OpenPetition", "Petitions", signInPetitionId, SignInExtras(signInPetitionId)));
		Assert.IsTrue(NotificationRequests.IsWebsiteSignIn("OpenPetition", "Petitions", signInPetitionId,
			"{\"signatoryId\":\"id1\",\"contentToSign\":\"" + signInContent + "\"}"), "The petition ID may come from the correlation ID.");
	}

	/// <summary>Other requests are not sign-ins: an ordinary signature request, another kind in the same form, a push without the content.</summary>
	[TestMethod]
	public void Test_09_IsWebsiteSignIn_OtherRequests()
	{
		Assert.IsFalse(NotificationRequests.IsWebsiteSignIn("OpenPetition", "Petitions", "p1",
			"{\"signatoryId\":\"id1\",\"petitionId\":\"p1\",\"contentToSign\":\"" + signInContent + "\"}"), "An ordinary signature request.");
		Assert.IsFalse(NotificationRequests.IsWebsiteSignIn("OpenPetition", "Petitions", signInPetitionId,
			"{\"kind\":\"peerReview\",\"signatoryId\":\"id1\",\"petitionId\":\"" + signInPetitionId + "\",\"contentToSign\":\"" + signInContent + "\"}"),
			"A peer review is never a sign-in.");
		Assert.IsFalse(NotificationRequests.IsWebsiteSignIn("OpenPetition", "Petitions", signInPetitionId,
			"{\"petitionId\":\"" + signInPetitionId + "\",\"requestedIdentityId\":\"id1\"}"), "A request to see the ID.");
		Assert.IsFalse(NotificationRequests.IsWebsiteSignIn("OpenProfile", "Petitions", signInPetitionId,
			"{\"petitionId\":\"" + signInPetitionId + "\"}"), "A stored push has no content and asks nothing.");
		Assert.IsFalse(NotificationRequests.IsWebsiteSignIn("OpenPetition", "Petitions", signInContent, SignInExtras(signInContent)),
			"The petition ID must be in Base64 for URLs, without padding.");
		Assert.IsFalse(NotificationRequests.IsWebsiteSignIn(null, null, null, null));
	}

	/// <summary>A website's sign-in request expires five minutes after it came, as the server forgets it; other requests wait until answered.</summary>
	[TestMethod]
	public void Test_10_ExpiresAt_SignInOnly()
	{
		Assert.AreEqual(received.AddMinutes(5), NotificationRequests.ExpiresAt("OpenPetition", "Petitions", signInPetitionId,
			SignInExtras(signInPetitionId), received));
		Assert.IsNull(NotificationRequests.ExpiresAt("OpenPetition", "Petitions", "p1",
			"{\"signatoryId\":\"id1\",\"petitionId\":\"p1\",\"contentToSign\":\"AA==\"}", received));
		Assert.IsNull(NotificationRequests.ExpiresAt("OpenContract", "Contracts", "c1",
			"{\"contractId\":\"c1\",\"kind\":\"invitation\"}", received));
		Assert.AreEqual(DateTime.MaxValue, NotificationRequests.ExpiresAt("OpenPetition", "Petitions", signInPetitionId,
			SignInExtras(signInPetitionId), DateTime.MaxValue), "A time at the end of the calendar does not overflow.");
	}

	/// <summary>A sign-in left unanswered, as after a scan that did not end in a signature, stops waiting once it has expired, and is no longer listed.</summary>
	[TestMethod]
	public void Test_11_HasExpired_LeftoverSignInLeavesNeedsYou()
	{
		string Extras = SignInExtras(signInPetitionId);
		NotificationRequestKind Kind = NotificationRequests.Classify("OpenPetition", "Petitions", Extras);

		Assert.AreEqual(NotificationRequestKind.Signature, Kind);
		Assert.IsFalse(NotificationRequests.HasExpired("OpenPetition", "Petitions", signInPetitionId, Extras, received, received.AddMinutes(4)));
		Assert.IsTrue(NotificationRequests.HasExpired("OpenPetition", "Petitions", signInPetitionId, Extras, received, received.AddMinutes(5)));
		Assert.IsFalse(NotificationRequests.HasExpired("OpenPetition", "Petitions", signInPetitionId, Extras, received, received.AddMinutes(-1)),
			"A clock that went back does not expire it.");

		// Expired, it is marked answered, and leaves the list and Needs you.
		Assert.IsTrue(NotificationRequests.IsListed(Kind, NotificationState.Read, false));
		Assert.IsFalse(NotificationRequests.IsListed(Kind, NotificationState.Consumed, false));
	}

	/// <summary>An ordinary signature request never expires by itself; it waits until it is answered.</summary>
	[TestMethod]
	public void Test_12_HasExpired_OrdinaryRequestNever()
	{
		string Extras = "{\"signatoryId\":\"id1\",\"petitionId\":\"p1\",\"contentToSign\":\"AA==\"}";

		Assert.IsFalse(NotificationRequests.HasExpired("OpenPetition", "Petitions", "p1", Extras, received, received.AddYears(1)));
	}

	/// <summary>Describes a notification as the notification service stores it.</summary>
	private static NotificationRequest? Request(string Action, string Channel, string? EntityId, string? CorrelationId, string Extras) =>
		NotificationRequests.Describe(Action, Channel, EntityId, CorrelationId, Extras);

	/// <summary>The extras the app stores for a signature request in the form of a website's sign-in.</summary>
	private static string SignInExtras(string PetitionId) =>
		"{\"signatoryId\":\"id1\",\"petitionId\":\"" + PetitionId + "\",\"requestorIdentityId\":\"\",\"purpose\":\"Log in\",\"contentToSign\":\"" + signInContent + "\"}";
}
