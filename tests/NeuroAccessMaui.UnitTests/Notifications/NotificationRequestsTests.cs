using NeuroAccessMaui.Services.Notification;

namespace NeuroAccessMaui.UnitTests.Notifications;

/// <summary>Checks what a stored notification asks the user, how long it waits for an answer, and where the list shows it.</summary>
[TestClass, TestCategory("Unit")]
public sealed class NotificationRequestsTests
{
	private static readonly DateTime today = new(2026, 11, 19);

	/// <summary>Reads a request to see the user's ID: who asks, why, and which petition answers it.</summary>
	[TestMethod]
	public void Test_01_IdentityPetition_IdRequest()
	{
		string Extras = "{\"petitionId\":\"p1\",\"requestedIdentityId\":\"id1\",\"requestorIdentityId\":\"id2\",\"purpose\":\" Rent a car \"}";

		NotificationRequest? Request = Describe(NotificationAction.OpenPetition, "Petitions", "erik@example.org/phone", "p1", Extras);

		Assert.IsNotNull(Request);
		Assert.AreEqual(NotificationRequestKind.IdRequest, Request.Kind);
		Assert.AreEqual("erik@example.org/phone", Request.RequestorAddress);
		Assert.AreEqual("p1", Request.PetitionId);
		Assert.AreEqual("Rent a car", Request.Purpose);
		Assert.AreEqual("id2", Request.RequestorIdentityId);
		Assert.IsNull(Request.ContractId);
		Assert.IsTrue(Request.StaysUntilAnswered);
	}

	/// <summary>Reads a stored push of a request to see the ID, which names the sender in its extras and the petition in its correlation ID.</summary>
	[TestMethod]
	public void Test_02_IdentityPush_RequestorAndPetitionFromFallbacks()
	{
		string Extras = "{\"requestedIdentityId\":\"id1\",\"purpose\":\"\",\"from\":\"erik@example.org\"}";

		NotificationRequest? Request = Describe(NotificationAction.OpenPetition, "Petitions", null, "p2", Extras);

		Assert.IsNotNull(Request);
		Assert.AreEqual(NotificationRequestKind.IdRequest, Request.Kind);
		Assert.AreEqual("erik@example.org", Request.RequestorAddress);
		Assert.AreEqual("p2", Request.PetitionId);
		Assert.IsNull(Request.Purpose, "A blank purpose counts as none.");
	}

	/// <summary>Reads a request to sign something with the user's ID.</summary>
	[TestMethod]
	public void Test_03_SignaturePetition_Signature()
	{
		string Extras = "{\"signatoryId\":\"id1\",\"petitionId\":\"p3\",\"contentToSign\":\"AA==\",\"purpose\":\"Log in\"}";

		NotificationRequest? Request = Describe(NotificationAction.OpenPetition, "Petitions", "shop@example.org/web", "p3", Extras);

		Assert.IsNotNull(Request);
		Assert.AreEqual(NotificationRequestKind.Signature, Request.Kind);
		Assert.AreEqual("p3", Request.PetitionId);
		Assert.AreEqual("Log in", Request.Purpose);
	}

	/// <summary>Reads a request to confirm someone's details as a peer review, although it is a signature petition too.</summary>
	[TestMethod]
	public void Test_04_PeerReviewPetition_PeerReview()
	{
		string Extras = "{\"kind\":\"peerReview\",\"signatoryId\":\"id1\",\"petitionId\":\"p4\",\"contentToSign\":\"AA==\",\"purpose\":\"Please\"}";

		NotificationRequest? Request = Describe(NotificationAction.OpenPetition, "Petitions", "johan@example.org/phone", "p4", Extras);

		Assert.IsNotNull(Request);
		Assert.AreEqual(NotificationRequestKind.PeerReview, Request.Kind);
		Assert.AreEqual("p4", Request.PetitionId);
		Assert.IsTrue(Request.StaysUntilAnswered);
	}

	/// <summary>Reads a request to see one of the user's contracts, with the contract it is about.</summary>
	[TestMethod]
	public void Test_05_ContractPetition_ContractAccess()
	{
		string Extras = "{\"contractId\":\"c1\",\"petitionId\":\"p5\",\"purpose\":\"Audit\"}";

		NotificationRequest? Request = Describe(NotificationAction.OpenPetition, "Petitions", "anna@example.org/phone", "p5", Extras);

		Assert.IsNotNull(Request);
		Assert.AreEqual(NotificationRequestKind.ContractAccess, Request.Kind);
		Assert.AreEqual("c1", Request.ContractId);
		Assert.AreEqual("Audit", Request.Purpose);
		Assert.IsTrue(Request.StaysUntilAnswered);
	}

	/// <summary>Reads a contract invitation: who invites, the message, and the contract; it waits under Needs you until answered.</summary>
	[TestMethod]
	public void Test_06_ContractInvitation_ContractInvitation()
	{
		string Extras = "{\"contractId\":\"c2\",\"kind\":\"invitation\",\"fromJid\":\"lucas@example.org\",\"message\":\"Please sign\"}";

		NotificationRequest? Request = Describe(NotificationAction.OpenContract, "Contracts", "c2", "c2", Extras);

		Assert.IsNotNull(Request);
		Assert.AreEqual(NotificationRequestKind.ContractInvitation, Request.Kind);
		Assert.AreEqual("lucas@example.org", Request.RequestorAddress);
		Assert.AreEqual("Please sign", Request.Purpose);
		Assert.AreEqual("c2", Request.ContractId);
		Assert.IsNull(Request.PetitionId);
		Assert.IsTrue(Request.StaysUntilAnswered);
	}

	/// <summary>A blank invitation message leaves the notification free to show the sender and role.</summary>
	[TestMethod]
	public void Test_06a_ContractInvitation_BlankMessageHasNoPurpose()
	{
		string Extras = "{\"kind\":\"invitation\",\"message\":\"  \"}";
		NotificationRequest? Request = Describe(NotificationAction.OpenContract, "Contracts", "c2", "c2", Extras);

		Assert.IsNotNull(Request);
		Assert.AreEqual(NotificationRequestKind.ContractInvitation, Request.Kind);
		Assert.IsNull(Request.Purpose);
	}

	/// <summary>Reads a contact request and an access request for a thing, which both wait until answered.</summary>
	[TestMethod]
	public void Test_07_PresenceRequests_ContactAndThing()
	{
		NotificationRequest? Contact = Describe(NotificationAction.OpenPresenceRequest, "Messages", "johan@example.org", "contact:johan", "{}");
		NotificationRequest? Thing = Describe(NotificationAction.OpenPresenceRequest, "provisioning", "door@example.org", null, null);

		Assert.IsNotNull(Contact);
		Assert.AreEqual(NotificationRequestKind.ContactRequest, Contact.Kind);
		Assert.AreEqual("johan@example.org", Contact.RequestorAddress);
		Assert.IsTrue(Contact.StaysUntilAnswered);

		Assert.IsNotNull(Thing);
		Assert.AreEqual(NotificationRequestKind.ThingAccess, Thing.Kind);
		Assert.IsTrue(Thing.StaysUntilAnswered);
	}

	/// <summary>Finds nothing to answer in notifications that only inform, or whose action it does not know.</summary>
	[TestMethod]
	public void Test_08_InformingNotifications_None()
	{
		NotificationAction[] Informing =
		[
			NotificationAction.Unknown,
			NotificationAction.OpenChat,
			NotificationAction.OpenProfile,
			NotificationAction.OpenIdentity,
			NotificationAction.OpenBalance,
			NotificationAction.OpenToken,
			NotificationAction.OpenSettings
		];

		foreach (NotificationAction Action in Informing)
			Assert.IsNull(Describe(Action, "Messages", "x", "y", "{}"), Action.ToString());

		Assert.IsNull(Describe(NotificationAction.OpenContract, "Contracts", "c1", "c1", "{\"contractId\":\"c1\"}"), "A signed or changed contract only informs.");
		Assert.AreEqual(NotificationRequestKind.None, NotificationRequests.Classify(null, null, null));
		Assert.AreEqual(NotificationRequestKind.None, NotificationRequests.Classify("NoSuchAction", "Petitions", "{}"));
	}

	/// <summary>Reads the stored action ignoring case, extras keys ignoring case, and tolerates extras that are not a JSON object of strings.</summary>
	[TestMethod]
	public void Test_09_StoredForms_Tolerated()
	{
		Assert.AreEqual(NotificationRequestKind.ContactRequest, NotificationRequests.Classify("openpresencerequest", "Messages", null));
		Assert.AreEqual(NotificationRequestKind.IdRequest, NotificationRequests.Classify("OpenPetition", "Petitions", "not json"));
		Assert.AreEqual(NotificationRequestKind.None, NotificationRequests.Classify("OpenContract", "Contracts", "[1,2]"));
		Assert.AreEqual(NotificationRequestKind.Signature, NotificationRequests.Classify("OpenPetition", "Petitions", "{\"SignatoryId\":\"id1\"}"));
		Assert.AreEqual(NotificationRequestKind.IdRequest, NotificationRequests.Classify("OpenPetition", "Petitions", "{\"contractId\":\"  \"}"), "A blank contract ID counts as none.");
	}

	/// <summary>Keeps answered petitions and invitations answered when a copy comes again, but lets a new contact request from the same person show.</summary>
	[TestMethod]
	public void Test_10_StaysAnsweredWhenRepeated_PetitionsAndInvitations()
	{
		Assert.IsTrue(NotificationRequests.StaysAnsweredWhenRepeated(NotificationRequestKind.IdRequest));
		Assert.IsTrue(NotificationRequests.StaysAnsweredWhenRepeated(NotificationRequestKind.Signature));
		Assert.IsTrue(NotificationRequests.StaysAnsweredWhenRepeated(NotificationRequestKind.PeerReview));
		Assert.IsTrue(NotificationRequests.StaysAnsweredWhenRepeated(NotificationRequestKind.ContractAccess));
		Assert.IsFalse(NotificationRequests.StaysAnsweredWhenRepeated(NotificationRequestKind.ContactRequest));
		Assert.IsTrue(NotificationRequests.StaysAnsweredWhenRepeated(NotificationRequestKind.ContractInvitation));
		Assert.IsFalse(NotificationRequests.StaysAnsweredWhenRepeated(NotificationRequestKind.ThingAccess));
		Assert.IsFalse(NotificationRequests.StaysAnsweredWhenRepeated(NotificationRequestKind.None));
	}

	/// <summary>Opening reads a request that waits for its answer, and consumes everything else.</summary>
	[TestMethod]
	public void Test_11_OpeningConsumes_OnlyWhatNeedsNoAnswer()
	{
		Assert.IsFalse(NotificationRequests.OpeningConsumes(NotificationRequestKind.IdRequest));
		Assert.IsFalse(NotificationRequests.OpeningConsumes(NotificationRequestKind.Signature));
		Assert.IsFalse(NotificationRequests.OpeningConsumes(NotificationRequestKind.PeerReview));
		Assert.IsFalse(NotificationRequests.OpeningConsumes(NotificationRequestKind.ContractAccess));
		Assert.IsFalse(NotificationRequests.OpeningConsumes(NotificationRequestKind.ContactRequest));
		Assert.IsFalse(NotificationRequests.OpeningConsumes(NotificationRequestKind.ContractInvitation));
		Assert.IsFalse(NotificationRequests.OpeningConsumes(NotificationRequestKind.ThingAccess));
		Assert.IsTrue(NotificationRequests.OpeningConsumes(NotificationRequestKind.None));
	}

	/// <summary>Lists a request under Needs you until it is answered, also once read, so Home and the list agree.</summary>
	[TestMethod]
	public void Test_12_IsWaiting_UntilConsumed()
	{
		Assert.IsTrue(NotificationRequests.IsWaiting(NotificationRequestKind.IdRequest, NotificationState.New));
		Assert.IsTrue(NotificationRequests.IsWaiting(NotificationRequestKind.IdRequest, NotificationState.Delivered));
		Assert.IsTrue(NotificationRequests.IsWaiting(NotificationRequestKind.IdRequest, NotificationState.Read));
		Assert.IsFalse(NotificationRequests.IsWaiting(NotificationRequestKind.IdRequest, NotificationState.Consumed));
		Assert.IsFalse(NotificationRequests.IsWaiting(NotificationRequestKind.None, NotificationState.New));
	}

	/// <summary>Puts a waiting request under Needs you, and anything else under Today or Earlier by the day it came.</summary>
	[TestMethod]
	public void Test_13_SectionOf_NeedsYouTodayEarlier()
	{
		DateTime ThisMorning = today.AddHours(8);
		DateTime LastNight = today.AddHours(-2);

		Assert.AreEqual(NotificationSection.NeedsYou, NotificationRequests.SectionOf(NotificationRequestKind.Signature, NotificationState.Read, LastNight, today));
		Assert.AreEqual(NotificationSection.Today, NotificationRequests.SectionOf(NotificationRequestKind.None, NotificationState.New, ThisMorning, today));
		Assert.AreEqual(NotificationSection.Earlier, NotificationRequests.SectionOf(NotificationRequestKind.None, NotificationState.New, LastNight, today));
		Assert.AreEqual(NotificationSection.Today, NotificationRequests.SectionOf(NotificationRequestKind.IdRequest, NotificationState.Consumed, ThisMorning, today),
			"An answered request moves out of Needs you.");
	}

	/// <summary>Counts only notifications that are neither read nor opened as unread.</summary>
	[TestMethod]
	public void Test_14_IsUnread_NewAndDelivered()
	{
		Assert.IsTrue(NotificationRequests.IsUnread(NotificationState.New));
		Assert.IsTrue(NotificationRequests.IsUnread(NotificationState.Delivered));
		Assert.IsFalse(NotificationRequests.IsUnread(NotificationState.Read));
		Assert.IsFalse(NotificationRequests.IsUnread(NotificationState.Consumed));
	}

	/// <summary>Each kind of request below waits under Needs you until it is answered: opening it never marks it handled.</summary>
	[TestMethod]
	public void Test_15_EveryRequestKind_StaysUntilAnswered()
	{
		NotificationRequestKind[] Kinds =
		[
			NotificationRequestKind.IdRequest,
			NotificationRequestKind.Signature,
			NotificationRequestKind.PeerReview,
			NotificationRequestKind.ContractAccess,
			NotificationRequestKind.ContractInvitation,
			NotificationRequestKind.ContactRequest,
			NotificationRequestKind.ThingAccess
		];

		foreach (NotificationRequestKind Kind in Kinds)
		{
			Assert.IsTrue(NotificationRequests.StaysUntilAnswered(Kind), Kind.ToString());
			Assert.IsFalse(NotificationRequests.OpeningConsumes(Kind), Kind.ToString());
			Assert.IsTrue(NotificationRequests.IsWaiting(Kind, NotificationState.Read), Kind.ToString());
		}
	}

	/// <summary>An answer marks the request with the same petition ID, kind and sender, whatever the sender's resource.</summary>
	[TestMethod]
	public void Test_16_IsAnswerFor_SameKindAndSender()
	{
		string Extras = "{\"petitionId\":\"p1\",\"requestedIdentityId\":\"id1\"}";

		Assert.IsTrue(IsAnswerFor(NotificationRequestKind.IdRequest, "erik@example.org/laptop", "p1",
			NotificationAction.OpenPetition, "Petitions", "erik@example.org/phone", "p1", Extras));
		Assert.IsTrue(IsAnswerFor(NotificationRequestKind.IdRequest, "Erik@Example.org", "P1",
			NotificationAction.OpenPetition, "Petitions", "erik@example.org/phone", "p1", Extras));
	}

	/// <summary>An answer to someone else's petition with the same ID never marks this request.</summary>
	[TestMethod]
	public void Test_17_IsAnswerFor_OtherSender_NotMarked()
	{
		string Extras = "{\"petitionId\":\"p1\",\"requestedIdentityId\":\"id1\"}";

		Assert.IsFalse(IsAnswerFor(NotificationRequestKind.IdRequest, "mallory@evil.example/x", "p1",
			NotificationAction.OpenPetition, "Petitions", "erik@example.org/phone", "p1", Extras));
		Assert.IsFalse(IsAnswerFor(NotificationRequestKind.IdRequest, null, "p1",
			NotificationAction.OpenPetition, "Petitions", "erik@example.org/phone", "p1", Extras));
	}

	/// <summary>An answer of another kind never marks a request, even with the same ID and sender, such as a peer review whose
	/// petition ID is a contact request's correlation ID.</summary>
	[TestMethod]
	public void Test_18_IsAnswerFor_OtherKind_NotMarked()
	{
		Assert.IsFalse(IsAnswerFor(NotificationRequestKind.PeerReview, "bob@example.org", "contact:bob",
			NotificationAction.OpenPresenceRequest, "Messages", "bob@example.org", "contact:bob", "{}"));

		string Extras = "{\"petitionId\":\"p1\",\"requestedIdentityId\":\"id1\"}";
		Assert.IsFalse(IsAnswerFor(NotificationRequestKind.Signature, "erik@example.org", "p1",
			NotificationAction.OpenPetition, "Petitions", "erik@example.org/phone", "p1", Extras));
		Assert.IsFalse(IsAnswerFor(NotificationRequestKind.None, "erik@example.org", "p1",
			NotificationAction.OpenPetition, "Petitions", "erik@example.org/phone", "p1", Extras));
	}

	/// <summary>A stored push names the sender in its extras, and is marked by an answer from that sender.</summary>
	[TestMethod]
	public void Test_19_IsAnswerFor_PushSenderFromExtras()
	{
		string Extras = "{\"requestedIdentityId\":\"id1\",\"from\":\"erik@example.org\"}";

		Assert.IsTrue(IsAnswerFor(NotificationRequestKind.IdRequest, "erik@example.org/phone", "p2",
			NotificationAction.OpenPetition, "Petitions", null, "p2", Extras));
		Assert.IsFalse(IsAnswerFor(NotificationRequestKind.IdRequest, "mallory@example.org", "p2",
			NotificationAction.OpenPetition, "Petitions", null, "p2", Extras));
	}

	/// <summary>Signing or declining a contract answers every invitation to it, and only to it.</summary>
	[TestMethod]
	public void Test_20_IsAnswerFor_InvitationByContract()
	{
		string Extras = "{\"contractId\":\"c2\",\"kind\":\"invitation\",\"fromJid\":\"lucas@example.org\"}";

		Assert.IsTrue(IsAnswerFor(NotificationRequestKind.ContractInvitation, null, "c2",
			NotificationAction.OpenContract, "Contracts", "c2", "c2", Extras));
		Assert.IsFalse(IsAnswerFor(NotificationRequestKind.ContractInvitation, null, "c3",
			NotificationAction.OpenContract, "Contracts", "c2", "c2", Extras));
		Assert.IsFalse(IsAnswerFor(NotificationRequestKind.ContractAccess, "lucas@example.org", "c2",
			NotificationAction.OpenContract, "Contracts", "c2", "c2", Extras));
	}

	/// <summary>Describes a notification as the notification service stores it, with the action's name.</summary>
	private static NotificationRequest? Describe(NotificationAction Action, string? Channel, string? EntityId, string? CorrelationId, string? Extras) =>
		NotificationRequests.Describe(Action.ToString(), Channel, EntityId, CorrelationId, Extras);

	/// <summary>Checks an answer against a notification as the notification service stores it, with the action's name.</summary>
	private static bool IsAnswerFor(NotificationRequestKind Kind, string? Sender, string CorrelationId, NotificationAction Action,
		string? Channel, string? EntityId, string? RecordCorrelationId, string? Extras) =>
		NotificationRequests.IsAnswerFor(Kind, Sender, CorrelationId, Action.ToString(), Channel, EntityId, RecordCorrelationId, Extras);
}
