using NeuroAccessMaui.UI.Pages.Things.ThingAccess;

namespace NeuroAccessMaui.UnitTests.Things;

/// <summary>Checks how an access request for a thing is kept in a notification, read back, and which requests an answer also answers.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ThingAccessRequestTests
{
	/// <summary>Keeps a request to read with all its details, and reads it back the same.</summary>
	[TestMethod]
	public void Test_01_ReadRequest_RoundTripsThroughExtras()
	{
		ThingAccessRequest Request = new(ThingAccessKind.Read, "sensor@example.org", "anna@example.com/phone", "k1")
		{
			ProvisioningService = "provisioning.example.org",
			NodeId = "N1",
			SourceId = "S1",
			Partition = "P1",
			ReadingTypes = ThingReadingTypes.Now | ThingReadingTypes.Status,
			Fields = ["Temperature", "Humidity"]
		};

		ThingAccessRequest? Read = ThingAccessRequest.FromExtras(null, IgnoringCase(Request.ToExtras()));

		Assert.IsNotNull(Read);
		Assert.AreEqual(ThingAccessKind.Read, Read.Kind);
		Assert.AreEqual("sensor@example.org", Read.ThingJid);
		Assert.AreEqual("anna@example.com/phone", Read.RemoteJid);
		Assert.AreEqual("k1", Read.Key);
		Assert.AreEqual("provisioning.example.org", Read.ProvisioningService);
		Assert.AreEqual("N1", Read.NodeId);
		Assert.AreEqual("S1", Read.SourceId);
		Assert.AreEqual("P1", Read.Partition);
		Assert.AreEqual(ThingReadingTypes.Now | ThingReadingTypes.Status, Read.ReadingTypes);
		CollectionAssert.AreEqual(new[] { "Temperature", "Humidity" }, Read.Fields);
		Assert.IsNull(Read.Parameters);
		Assert.IsTrue(Read.IsNode);
	}

	/// <summary>Keeps a request to control with the settings asked for.</summary>
	[TestMethod]
	public void Test_02_ControlRequest_RoundTripsParameters()
	{
		ThingAccessRequest Request = new(ThingAccessKind.Control, "lamp@example.org", "erik@example.com", "k2")
		{
			Parameters = ["Light"]
		};

		ThingAccessRequest? Read = ThingAccessRequest.FromExtras(null, IgnoringCase(Request.ToExtras()));

		Assert.IsNotNull(Read);
		Assert.AreEqual(ThingAccessKind.Control, Read.Kind);
		CollectionAssert.AreEqual(new[] { "Light" }, Read.Parameters);
		Assert.IsNull(Read.Fields);
		Assert.IsFalse(Read.IsNode);
	}

	/// <summary>Reads a pushed request, which names the question, the thing, the one who asks and the key, and asks for all values.</summary>
	[TestMethod]
	public void Test_03_PushedRequest_ReadWithAllValues()
	{
		Dictionary<string, string> Extras = IgnoringCase(new Dictionary<string, string>()
		{
			["q"] = "canRead",
			["jid"] = "sensor@example.org",
			["remoteJid"] = "anna@example.com",
			["key"] = "k3",
			["toJid"] = "me@example.org"
		});

		ThingAccessRequest? Read = ThingAccessRequest.FromExtras("anna@example.com", Extras);

		Assert.IsNotNull(Read);
		Assert.AreEqual(ThingAccessKind.Read, Read.Kind);
		Assert.AreEqual(ThingReadingTypes.All, Read.ReadingTypes);
		Assert.IsNull(Read.Fields, "No names means all values.");
		Assert.IsNull(Read.ProvisioningService, "A push does not say which server asked.");
	}

	/// <summary>Reads who a push says it came from, and knows a push copy, which only a request to connect can be answered from.</summary>
	[TestMethod]
	public void Test_03a_PushCopy_SenderAndAnswerable()
	{
		Dictionary<string, string> ReadPush = IgnoringCase(new Dictionary<string, string>()
		{
			["q"] = "canRead",
			["jid"] = "hub@example.org",
			["remoteJid"] = "anna@example.com",
			["key"] = "k30",
			["sender"] = " provisioning.example.org "
		});
		Dictionary<string, string> ConnectPush = new(ReadPush, StringComparer.OrdinalIgnoreCase) { ["q"] = "isFriend" };
		Dictionary<string, string> ReadMessage = new(ReadPush, StringComparer.OrdinalIgnoreCase) { ["service"] = "provisioning.example.org" };

		ThingAccessRequest? Read = ThingAccessRequest.FromExtras(null, ReadPush);
		ThingAccessRequest? Connect = ThingAccessRequest.FromExtras(null, ConnectPush);
		ThingAccessRequest? Message = ThingAccessRequest.FromExtras(null, ReadMessage);

		Assert.IsNotNull(Read);
		Assert.IsNotNull(Connect);
		Assert.IsNotNull(Message);
		Assert.AreEqual("provisioning.example.org", Read.Sender);
		Assert.IsTrue(Read.IsPushCopy);
		Assert.IsFalse(Read.CanBeAnswered, "A push does not say the node or what is asked.");
		Assert.IsTrue(Connect.IsPushCopy);
		Assert.IsTrue(Connect.CanBeAnswered, "A request to connect has nothing more to say.");
		Assert.IsFalse(Message.IsPushCopy);
		Assert.IsTrue(Message.CanBeAnswered);
		Assert.IsTrue(Message.IsSameAs(Read));
	}

	/// <summary>Takes the one who asks from the notification's entity when the extras do not say.</summary>
	[TestMethod]
	public void Test_04_MissingRemote_TakenFromEntity()
	{
		Dictionary<string, string> Extras = IgnoringCase(new Dictionary<string, string>()
		{
			["q"] = "isFriend",
			["jid"] = "door@example.org",
			["key"] = "k4"
		});

		ThingAccessRequest? Read = ThingAccessRequest.FromExtras("bob@example.net", Extras);

		Assert.IsNotNull(Read);
		Assert.AreEqual(ThingAccessKind.Connect, Read.Kind);
		Assert.AreEqual("bob@example.net", Read.RemoteJid);
	}

	/// <summary>Holds no request when the notification lacks what an answer needs, as one stored before the app kept the details.</summary>
	[TestMethod]
	public void Test_05_IncompleteNotification_NoRequest()
	{
		Assert.IsNull(ThingAccessRequest.FromExtras("provisioning.example.org", IgnoringCase([])), "A stored request with no extras.");
		Assert.IsNull(ThingAccessRequest.FromExtras(null, IgnoringCase(new Dictionary<string, string>() { ["q"] = "canRead", ["jid"] = "a@b", ["key"] = "k" })),
			"No one who asks.");
		Assert.IsNull(ThingAccessRequest.FromExtras(null, IgnoringCase(new Dictionary<string, string>() { ["q"] = "other", ["jid"] = "a@b", ["remoteJid"] = "c@d", ["key"] = "k" })),
			"An unknown question.");
	}

	/// <summary>Reads a request from a service, whose address has no @, so it can be answered too.</summary>
	[TestMethod]
	public void Test_05a_ServiceAsks_Read()
	{
		Dictionary<string, string> Extras = IgnoringCase(new Dictionary<string, string>()
		{
			["q"] = "canRead",
			["jid"] = "sensor@example.org",
			["remoteJid"] = "reports.example.org",
			["key"] = "k5"
		});

		ThingAccessRequest? Read = ThingAccessRequest.FromExtras(null, Extras);

		Assert.IsNotNull(Read);
		Assert.AreEqual("reports.example.org", Read.RemoteJid);
	}

	/// <summary>Ignores a broken list of names, and treats a request that names no kind of value as asking for all.</summary>
	[TestMethod]
	public void Test_06_BrokenExtras_Tolerated()
	{
		Dictionary<string, string> Extras = IgnoringCase(new Dictionary<string, string>()
		{
			["q"] = "canRead",
			["jid"] = "sensor@example.org",
			["remoteJid"] = "anna@example.com",
			["key"] = "k6",
			["types"] = "0",
			["fields"] = "not json"
		});

		ThingAccessRequest? Read = ThingAccessRequest.FromExtras(null, Extras);

		Assert.IsNotNull(Read);
		Assert.AreEqual(ThingReadingTypes.All, Read.ReadingTypes);
		Assert.IsNull(Read.Fields);
	}

	/// <summary>Tells requests apart by question, key and the one who asks, since every request to read one thing has the same key.</summary>
	[TestMethod]
	public void Test_07_CorrelationId_QuestionKeyAndCaller()
	{
		ThingAccessRequest Anna = new(ThingAccessKind.Read, "sensor@example.org", "anna@example.com", "k7");
		ThingAccessRequest Bob = new(ThingAccessKind.Read, "sensor@example.org", "bob@example.com", "k7");

		Assert.AreEqual("canRead|k7|anna@example.com", Anna.CorrelationId);
		Assert.AreNotEqual(Anna.CorrelationId, Bob.CorrelationId);
	}

	/// <summary>Answers only the request itself when someone asks to connect, whoever the answer applies to.</summary>
	[TestMethod]
	public void Test_08_ConnectAnswer_AnswersOnlyItself()
	{
		ThingAccessRequest Anna = new(ThingAccessKind.Connect, "door@example.org", "anna@example.com/phone", "k8");
		ThingAccessRequest AnnaPush = new(ThingAccessKind.Connect, "door@example.org", "ANNA@example.com", "k8");
		ThingAccessRequest Bob = new(ThingAccessKind.Connect, "door@example.org", "bob@example.com", "k9");

		foreach (ThingAccessScope Scope in Enum.GetValues<ThingAccessScope>())
		{
			Assert.IsTrue(Anna.Answers(AnnaPush, Scope), Scope.ToString());
			Assert.IsFalse(Anna.Answers(Bob, Scope), Scope.ToString());
		}
	}

	/// <summary>Answers the requests to read the same thing of everyone the answer applies to.</summary>
	[TestMethod]
	public void Test_09_ReadAnswer_AnswersByScope()
	{
		ThingAccessRequest Anna = new(ThingAccessKind.Read, "sensor@example.org", "anna@example.com", "k10");
		ThingAccessRequest Carl = new(ThingAccessKind.Read, "sensor@example.org", "carl@EXAMPLE.com", "k10");
		ThingAccessRequest Dora = new(ThingAccessKind.Read, "sensor@example.org", "dora@other.org", "k10");

		Assert.IsTrue(Anna.Answers(Anna, ThingAccessScope.Caller));
		Assert.IsFalse(Anna.Answers(Carl, ThingAccessScope.Caller));
		Assert.IsTrue(Anna.Answers(Carl, ThingAccessScope.Domain));
		Assert.IsFalse(Anna.Answers(Dora, ThingAccessScope.Domain));
		Assert.IsTrue(Anna.Answers(Dora, ThingAccessScope.Anyone));
	}

	/// <summary>Answers the push copy of a request about a node, which does not say the node, with the message about it.</summary>
	[TestMethod]
	public void Test_09a_NodeRequest_AnswersItsPush()
	{
		ThingAccessRequest Message = new(ThingAccessKind.Read, "hub@example.org", "anna@example.com/phone", "k17") { NodeId = "N1", ProvisioningService = "provisioning.example.org" };
		ThingAccessRequest Push = new(ThingAccessKind.Read, "hub@example.org", "anna@example.com", "k17");
		ThingAccessRequest OtherNodePush = new(ThingAccessKind.Read, "hub@example.org", "anna@example.com", "k18");

		Assert.IsTrue(Message.Answers(Push, ThingAccessScope.Caller));
		Assert.IsTrue(Push.Answers(Message, ThingAccessScope.Caller));
		Assert.IsFalse(Message.Answers(OtherNodePush, ThingAccessScope.Caller), "Another node's rule has another key.");
	}

	/// <summary>Never answers a request from another server, when both say which server asked.</summary>
	[TestMethod]
	public void Test_09b_OtherServer_NotAnswered()
	{
		ThingAccessRequest Mine = new(ThingAccessKind.Connect, "door@example.org", "anna@example.com", "k19") { ProvisioningService = "provisioning.example.org" };
		ThingAccessRequest Other = new(ThingAccessKind.Connect, "door@example.org", "anna@example.com", "k19") { ProvisioningService = "provisioning.other.org" };
		ThingAccessRequest Unsaid = new(ThingAccessKind.Connect, "door@example.org", "anna@example.com", "k19");

		Assert.IsFalse(Mine.Answers(Other, ThingAccessScope.Caller));
		Assert.IsFalse(Mine.IsSameAs(Other));
		Assert.IsTrue(Mine.Answers(Unsaid, ThingAccessScope.Caller), "A push does not say which server asked.");
	}

	/// <summary>Never answers a request about another thing, another node, or of another kind.</summary>
	[TestMethod]
	public void Test_10_Answer_StaysWithThingNodeAndKind()
	{
		ThingAccessRequest Read = new(ThingAccessKind.Read, "hub@example.org", "anna@example.com", "k11") { NodeId = "N1" };
		ThingAccessRequest OtherNode = new(ThingAccessKind.Read, "hub@example.org", "bob@example.com", "k12") { NodeId = "N2" };
		ThingAccessRequest OtherThing = new(ThingAccessKind.Read, "meter@example.org", "bob@example.com", "k13") { NodeId = "N1" };
		ThingAccessRequest Control = new(ThingAccessKind.Control, "hub@example.org", "bob@example.com", "k14") { NodeId = "N1" };

		Assert.IsFalse(Read.Answers(OtherNode, ThingAccessScope.Anyone));
		Assert.IsFalse(Read.Answers(OtherThing, ThingAccessScope.Anyone));
		Assert.IsFalse(Read.Answers(Control, ThingAccessScope.Anyone));
	}

	/// <summary>Knows a request's push and its message as the same request.</summary>
	[TestMethod]
	public void Test_11_IsSameAs_PushAndMessage()
	{
		ThingAccessRequest Message = new(ThingAccessKind.Read, "sensor@example.org", "anna@example.com/phone", "k15") { NodeId = "N1" };
		ThingAccessRequest Push = new(ThingAccessKind.Read, "SENSOR@example.org", "anna@example.com", "k15");
		ThingAccessRequest Other = new(ThingAccessKind.Read, "sensor@example.org", "anna@example.com", "k16");

		Assert.IsTrue(Message.IsSameAs(Push));
		Assert.IsFalse(Message.IsSameAs(Other));
	}

	/// <summary>Clears, when a node's access is reset or the node released, only the requests about that node and the push copies that do not say their node; never the hub's requests to connect or its own requests.</summary>
	[TestMethod]
	public void Test_11a_IsClearedBy_NodeKeepsHub()
	{
		foreach (ThingAccessClearing Clearing in Enum.GetValues<ThingAccessClearing>())
		{
			Assert.IsTrue(Node1().IsClearedBy(Clearing, "hub@example.org", "N1", string.Empty, string.Empty), $"{Clearing}: the node.");
			Assert.IsFalse(Node2().IsClearedBy(Clearing, "hub@example.org", "N1", string.Empty, string.Empty), $"{Clearing}: another node.");
			Assert.IsFalse(HubConnect().IsClearedBy(Clearing, "hub@example.org", "N1", string.Empty, string.Empty), $"{Clearing}: the hub's request to connect.");
			Assert.IsFalse(HubRead().IsClearedBy(Clearing, "hub@example.org", "N1", string.Empty, string.Empty), $"{Clearing}: the hub's own request.");
			Assert.IsTrue(ReadPush().IsClearedBy(Clearing, "hub@example.org", "N1", string.Empty, string.Empty), $"{Clearing}: a push that does not say its node.");
			Assert.IsFalse(ConnectPush().IsClearedBy(Clearing, "hub@example.org", "N1", string.Empty, string.Empty), $"{Clearing}: a push to connect.");
			Assert.IsFalse(Node1().IsClearedBy(Clearing, "meter@example.org", "N1", string.Empty, string.Empty), $"{Clearing}: another thing.");
		}
	}

	/// <summary>Clears, when the whole thing's access is reset, every request about it, also those about its nodes.</summary>
	[TestMethod]
	public void Test_11b_IsClearedBy_WholeResetReachesNodes()
	{
		ThingAccessClearing Reset = ThingAccessClearing.Reset;

		Assert.IsTrue(HubConnect().IsClearedBy(Reset, "HUB@example.org", string.Empty, string.Empty, string.Empty));
		Assert.IsTrue(HubRead().IsClearedBy(Reset, "hub@example.org", string.Empty, string.Empty, string.Empty));
		Assert.IsTrue(Node1().IsClearedBy(Reset, "hub@example.org", string.Empty, string.Empty, string.Empty));
		Assert.IsTrue(ReadPush().IsClearedBy(Reset, "hub@example.org", string.Empty, string.Empty, string.Empty));
		Assert.IsTrue(ConnectPush().IsClearedBy(Reset, "hub@example.org", string.Empty, string.Empty, string.Empty));
		Assert.IsFalse(HubConnect().IsClearedBy(Reset, "meter@example.org", string.Empty, string.Empty, string.Empty));
	}

	/// <summary>Clears, when the whole thing is released, its requests to connect and its own requests, but not those about its nodes, which are released one by one.</summary>
	[TestMethod]
	public void Test_11c_IsClearedBy_WholeReleaseLeavesNodes()
	{
		ThingAccessClearing Release = ThingAccessClearing.Release;

		Assert.IsTrue(HubConnect().IsClearedBy(Release, "hub@example.org", string.Empty, string.Empty, string.Empty));
		Assert.IsTrue(ConnectPush().IsClearedBy(Release, "hub@example.org", string.Empty, string.Empty, string.Empty));
		Assert.IsTrue(HubRead().IsClearedBy(Release, "hub@example.org", string.Empty, string.Empty, string.Empty));
		Assert.IsFalse(Node1().IsClearedBy(Release, "hub@example.org", string.Empty, string.Empty, string.Empty), "A node is released on its own.");
		Assert.IsFalse(ReadPush().IsClearedBy(Release, "hub@example.org", string.Empty, string.Empty, string.Empty), "A push may be about a node.");
	}

	/// <summary>Keeps the tokens a request to read carries, and reads them back; a request to connect keeps none.</summary>
	[TestMethod]
	public void Test_11d_Tokens_RoundTripThroughExtras()
	{
		ThingAccessRequest Read = new(ThingAccessKind.Read, "hub@example.org", "anna@example.com", "k40")
		{
			ProvisioningService = "provisioning.example.org",
			UserTokens = ["u1"],
			ServiceTokens = ["s1", "s2"],
			DeviceTokens = ["d1"]
		};
		ThingAccessRequest Connect = new(ThingAccessKind.Connect, "hub@example.org", "anna@example.com", "k41") { UserTokens = ["u1"] };

		ThingAccessRequest? Back = ThingAccessRequest.FromExtras(null, IgnoringCase(Read.ToExtras()));

		Assert.IsNotNull(Back);
		CollectionAssert.AreEqual(new[] { "u1" }, Back.UserTokens);
		CollectionAssert.AreEqual(new[] { "s1", "s2" }, Back.ServiceTokens);
		CollectionAssert.AreEqual(new[] { "d1" }, Back.DeviceTokens);
		Assert.IsFalse(Connect.ToExtras().ContainsKey(ThingAccessRequest.UserTokensKey));
	}

	/// <summary>Answers, with an answer for a token, the requests about the same rule of everyone who shows that token, and no others.</summary>
	[TestMethod]
	public void Test_11e_TokenAnswer_AnswersThoseWithTheToken()
	{
		ThingAccessRequest Anna = new(ThingAccessKind.Control, "hub@example.org", "anna@example.com", "k42") { NodeId = "N1", UserTokens = ["u1"] };
		ThingAccessRequest Bob = new(ThingAccessKind.Control, "hub@example.org", "bob@example.org", "k42") { NodeId = "N1", UserTokens = ["u1"] };
		ThingAccessRequest Carl = new(ThingAccessKind.Control, "hub@example.org", "carl@example.org", "k42") { NodeId = "N1" };

		Assert.IsTrue(Anna.Answers(Bob, ThingAccessScope.User, "u1"));
		Assert.IsFalse(Anna.Answers(Carl, ThingAccessScope.User, "u1"));
		Assert.IsFalse(Anna.Answers(Bob, ThingAccessScope.Caller, null));
		Assert.IsTrue(Anna.Answers(Anna, ThingAccessScope.User, "u1"), "A request always answers itself.");
	}

	/// <summary>Reads the domain and the address without a resource.</summary>
	[TestMethod]
	public void Test_12_DomainAndBareJid()
	{
		Assert.AreEqual("example.com", ThingAccessRequest.DomainOf("anna@example.com/phone"));
		Assert.AreEqual("example.com", ThingAccessRequest.DomainOf("example.com"));
		Assert.AreEqual("anna@example.com", ThingAccessRequest.BareJidOf("anna@example.com/phone"));
		Assert.AreEqual("anna@example.com", ThingAccessRequest.BareJidOf(" anna@example.com "));
	}

	/// <summary>Names the questions as the server and the push rules do.</summary>
	[TestMethod]
	public void Test_13_Questions_MatchServer()
	{
		Assert.AreEqual("isFriend", ThingAccessRequest.QuestionOf(ThingAccessKind.Connect));
		Assert.AreEqual("canRead", ThingAccessRequest.QuestionOf(ThingAccessKind.Read));
		Assert.AreEqual("canControl", ThingAccessRequest.QuestionOf(ThingAccessKind.Control));

		foreach (ThingAccessKind Kind in Enum.GetValues<ThingAccessKind>())
		{
			Assert.IsTrue(ThingAccessRequest.TryParseQuestion(ThingAccessRequest.QuestionOf(Kind), out ThingAccessKind Parsed));
			Assert.AreEqual(Kind, Parsed);
		}
	}

	private static Dictionary<string, string> IgnoringCase(Dictionary<string, string> Extras)
	{
		return new Dictionary<string, string>(Extras, StringComparer.OrdinalIgnoreCase);
	}

	private static ThingAccessRequest HubConnect()
	{
		return new(ThingAccessKind.Connect, "hub@example.org", "anna@example.com", "k20") { ProvisioningService = "provisioning.example.org" };
	}

	private static ThingAccessRequest HubRead()
	{
		return new(ThingAccessKind.Read, "hub@example.org", "anna@example.com", "k21") { ProvisioningService = "provisioning.example.org" };
	}

	private static ThingAccessRequest Node1()
	{
		return new(ThingAccessKind.Read, "HUB@example.org", "anna@example.com", "k22") { NodeId = "N1", ProvisioningService = "provisioning.example.org" };
	}

	private static ThingAccessRequest Node2()
	{
		return new(ThingAccessKind.Control, "hub@example.org", "anna@example.com", "k23") { NodeId = "N2", ProvisioningService = "provisioning.example.org" };
	}

	private static ThingAccessRequest ReadPush()
	{
		return new(ThingAccessKind.Read, "hub@example.org", "anna@example.com", "k24") { Sender = "provisioning.example.org" };
	}

	private static ThingAccessRequest ConnectPush()
	{
		return new(ThingAccessKind.Connect, "hub@example.org", "anna@example.com", "k25") { Sender = "provisioning.example.org" };
	}
}
