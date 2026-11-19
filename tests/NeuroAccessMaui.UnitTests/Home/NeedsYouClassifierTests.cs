using NeuroAccessMaui.Services.Notification;
using NeuroAccessMaui.UI.Pages.Main.Home;

namespace NeuroAccessMaui.UnitTests.Home;

/// <summary>Checks which stored notifications Home lists under Needs you, and as what kind of request.</summary>
[TestClass, TestCategory("Unit")]
public sealed class NeedsYouClassifierTests
{
	/// <summary>Lists an invitation to sign a contract.</summary>
	[TestMethod]
	public void Test_01_ContractInvitation_Contract()
	{
		string Extras = "{\"contractId\":\"c1\",\"role\":\"Buyer\",\"kind\":\"invitation\"}";

		Assert.AreEqual(NeedsYouKind.Contract, Classify(NotificationAction.OpenContract, "Contracts", Extras));
	}

	/// <summary>Leaves out contract notices that only inform: signed, changed or removed contracts.</summary>
	[TestMethod]
	public void Test_02_ContractNotice_None()
	{
		Assert.AreEqual(NeedsYouKind.None, Classify(NotificationAction.OpenContract, "Contracts", "{\"contractId\":\"c1\"}"));
		Assert.AreEqual(NeedsYouKind.None, Classify(NotificationAction.OpenContract, "Contracts", "{\"contractId\":\"c1\",\"kind\":\"deleted\"}"));
	}

	/// <summary>Lists a request to see one of the user's contracts.</summary>
	[TestMethod]
	public void Test_03_ContractPetition_ContractAccess()
	{
		string Extras = "{\"contractId\":\"c1\",\"petitionId\":\"p1\",\"purpose\":\"\"}";

		Assert.AreEqual(NeedsYouKind.ContractAccess, Classify(NotificationAction.OpenPetition, "Petitions", Extras));
	}

	/// <summary>Lists a request to sign something with the user's ID.</summary>
	[TestMethod]
	public void Test_04_SignaturePetition_Signature()
	{
		string Extras = "{\"signatoryId\":\"id1\",\"petitionId\":\"p1\",\"contentToSign\":\"AA==\"}";

		Assert.AreEqual(NeedsYouKind.Signature, Classify(NotificationAction.OpenPetition, "Petitions", Extras));
	}

	/// <summary>Lists a request to see the user's ID, also when the request has no extras.</summary>
	[TestMethod]
	public void Test_05_IdentityPetition_IdRequest()
	{
		string Extras = "{\"petitionId\":\"p1\",\"requestedIdentityId\":\"id1\",\"requestorIdentityId\":\"id2\"}";

		Assert.AreEqual(NeedsYouKind.IdRequest, Classify(NotificationAction.OpenPetition, "Petitions", Extras));
		Assert.AreEqual(NeedsYouKind.IdRequest, Classify(NotificationAction.OpenPetition, "Petitions", "{}"));
	}

	/// <summary>Lists someone who wants to add the user as a contact.</summary>
	[TestMethod]
	public void Test_06_PresenceRequest_ContactRequest()
	{
		Assert.AreEqual(NeedsYouKind.ContactRequest, Classify(NotificationAction.OpenPresenceRequest, "Messages", "{}"));
	}

	/// <summary>Lists an access request for a thing, from the provisioning channel, ignoring case.</summary>
	[TestMethod]
	public void Test_07_ProvisioningRequest_ThingAccess()
	{
		Assert.AreEqual(NeedsYouKind.ThingAccess, Classify(NotificationAction.OpenPresenceRequest, NeedsYouClassifier.ThingsChannel, "{}"));
		Assert.AreEqual(NeedsYouKind.ThingAccess, Classify(NotificationAction.OpenPresenceRequest, "provisioning", null));
	}

	/// <summary>Leaves out notifications that only inform, and actions it does not know.</summary>
	[TestMethod]
	public void Test_08_InformingActions_None()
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
			Assert.AreEqual(NeedsYouKind.None, Classify(Action, "Messages", "{}"), Action.ToString());

		Assert.AreEqual(NeedsYouKind.None, NeedsYouClassifier.Classify(null, null, null));
		Assert.AreEqual(NeedsYouKind.None, NeedsYouClassifier.Classify(string.Empty, "Petitions", "{}"));
		Assert.AreEqual(NeedsYouKind.None, NeedsYouClassifier.Classify("NoSuchAction", "Petitions", "{}"));
	}

	/// <summary>Reads the stored action ignoring case, and tolerates extras that are not a JSON object of strings.</summary>
	[TestMethod]
	public void Test_09_StoredForms_Tolerated()
	{
		Assert.AreEqual(NeedsYouKind.ContactRequest, NeedsYouClassifier.Classify("openpresencerequest", "Messages", null));
		Assert.AreEqual(NeedsYouKind.IdRequest, NeedsYouClassifier.Classify("OpenPetition", "Petitions", "not json"));
		Assert.AreEqual(NeedsYouKind.None, NeedsYouClassifier.Classify("OpenContract", "Contracts", "[1,2]"));
	}

	/// <summary>Classifies a notification as the notification service stores it, with the action's name.</summary>
	private static NeedsYouKind Classify(NotificationAction Action, string? Channel, string? Extras) =>
		NeedsYouClassifier.Classify(Action.ToString(), Channel, Extras);
}
