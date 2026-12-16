using NeuroAccessMaui.UI.Pages.Things.ViewThing;

namespace NeuroAccessMaui.UnitTests.Things;

/// <summary>Checks the request to release a thing, which the app writes itself so the server's reason for a refusal reaches the user.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ThingReleaseXmlTests
{
	private const string ns = "urn:nf:iot:disco:1.0";

	/// <summary>Writes the release of a whole thing as the registry client does, without node attributes.</summary>
	[TestMethod]
	public void Test_01_WholeThing_NoNode()
	{
		Assert.AreEqual("<disown xmlns='urn:nf:iot:disco:1.0' jid='door@example.org'/>",
			ThingReleaseXml.Write("door@example.org", string.Empty, string.Empty, string.Empty, ns));
	}

	/// <summary>Writes the release of a node with its source and partition, and leaves out those it does not have.</summary>
	[TestMethod]
	public void Test_02_Node_IdSourceAndPartition()
	{
		Assert.AreEqual("<disown xmlns='urn:nf:iot:disco:1.0' jid='hub@example.org' id='N1' src='S1' pt='P1'/>",
			ThingReleaseXml.Write("hub@example.org", "N1", "S1", "P1", ns));
		Assert.AreEqual("<disown xmlns='urn:nf:iot:disco:1.0' jid='hub@example.org' id='N1'/>",
			ThingReleaseXml.Write("hub@example.org", "N1", string.Empty, string.Empty, ns));
	}

	/// <summary>Encodes values that hold characters XML gives a meaning.</summary>
	[TestMethod]
	public void Test_03_Values_Encoded()
	{
		Assert.AreEqual("<disown xmlns='urn:nf:iot:disco:1.0' jid='hub@example.org' id='a&apos;b&lt;c&amp;d'/>",
			ThingReleaseXml.Write("hub@example.org", "a'b<c&d", string.Empty, string.Empty, ns));
	}

	/// <summary>Tells the user why, as the server says: the thing could not be reached or did not accept, the server does not list it as theirs, or another refusal.</summary>
	[TestMethod]
	public void Test_04_FailureKey_ByCondition()
	{
		Assert.AreEqual("ThingReleaseFailedUnreachable", ThingReleaseXml.FailureKey("not-allowed"));
		Assert.AreEqual("ThingReleaseFailedNotFound", ThingReleaseXml.FailureKey("item-not-found"));
		Assert.AreEqual("ThingReleaseFailed", ThingReleaseXml.FailureKey("service-unavailable"));
	}

	/// <summary>Says a release whose answer did not come in time is not confirmed, rather than failed, since the server may still release the thing.</summary>
	[TestMethod]
	public void Test_05_NoAnswer_NotConfirmed()
	{
		Assert.AreEqual("ThingReleaseNotConfirmed", ThingReleaseXml.FailureKey(null));
		Assert.AreEqual("ThingReleaseNotConfirmed", ThingReleaseXml.FailureKey("recipient-unavailable"));
		Assert.IsTrue(ThingReleaseXml.IsUnconfirmed(null));
		Assert.IsTrue(ThingReleaseXml.IsUnconfirmed("recipient-unavailable"));
		Assert.IsFalse(ThingReleaseXml.IsUnconfirmed("not-allowed"));
	}
}
