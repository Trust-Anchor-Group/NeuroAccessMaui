using NeuroAccessMaui.UI.Pages.Things.ThingAccess;

namespace NeuroAccessMaui.UnitTests.Things;

/// <summary>Checks the answer no to read or control a node, which the app writes with the node since the library leaves it out.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ThingDenialXmlTests
{
	private const string ns = "urn:nf:iot:prov:o:1.0";

	/// <summary>Writes a no to read a node, for the one who asked, as the library writes a yes, with no part of the values.</summary>
	[TestMethod]
	public void Test_01_ReadNode_CallerNo()
	{
		ThingAccessRequest Request = new(ThingAccessKind.Read, "hub@example.org", "anna@example.com/phone", "k1")
		{
			NodeId = "N1",
			SourceId = "S1",
			Partition = "P1",
			Fields = ["Temperature"]
		};

		Assert.AreEqual("<canReadRule xmlns='urn:nf:iot:prov:o:1.0' jid='hub@example.org' remoteJid='anna@example.com/phone' key='k1' result='false'>" +
			"<nd id='N1' src='S1' pt='P1'/><fromJid/></canReadRule>", ThingDenialXml.Write(Request, ThingAccessScope.Caller, ns));
	}

	/// <summary>Writes a no to control a node for anyone at the domain, leaving out a source and partition the node does not have.</summary>
	[TestMethod]
	public void Test_02_ControlNode_DomainNo()
	{
		ThingAccessRequest Request = new(ThingAccessKind.Control, "hub@example.org", "anna@example.com", "k2") { NodeId = "Lamp" };

		Assert.AreEqual("<canControlRule xmlns='urn:nf:iot:prov:o:1.0' jid='hub@example.org' remoteJid='anna@example.com' key='k2' result='false'>" +
			"<nd id='Lamp'/><fromDomain/></canControlRule>", ThingDenialXml.Write(Request, ThingAccessScope.Domain, ns));
	}

	/// <summary>Encodes names that hold characters XML gives a meaning.</summary>
	[TestMethod]
	public void Test_03_Names_Encoded()
	{
		ThingAccessRequest Request = new(ThingAccessKind.Read, "hub@example.org", "anna@example.com", "k'3") { NodeId = "A&B <1>" };

		string Xml = ThingDenialXml.Write(Request, ThingAccessScope.Caller, ns);

		StringAssert.Contains(Xml, "key='k&apos;3'");
		StringAssert.Contains(Xml, "<nd id='A&amp;B &lt;1&gt;'/>");
	}

	/// <summary>Refuses a request to connect, which has no rule per node.</summary>
	[TestMethod]
	public void Test_04_Connect_Refused()
	{
		ThingAccessRequest Request = new(ThingAccessKind.Connect, "door@example.org", "anna@example.com", "k4");

		Assert.ThrowsExactly<ArgumentException>(() => ThingDenialXml.Write(Request, ThingAccessScope.Caller, ns));
	}
}
