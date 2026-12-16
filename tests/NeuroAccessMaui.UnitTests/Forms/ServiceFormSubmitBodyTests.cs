using System.Xml;
using NeuroAccessMaui.Services.Forms;

namespace NeuroAccessMaui.UnitTests.Forms;

/// <summary>Checks the body of answers sent back to a review service: the submission the app would send over the chat
/// network, without characters XML 1.0 forbids in the answers, and with every hidden field carrying exactly the values it
/// came with.</summary>
/// <remarks>The submissions here are written the way the XMPP library writes them. There is no round trip through its
/// DataForm, since the unit test project has no reference to the Waher libraries.</remarks>
[TestClass, TestCategory("Unit")]
public sealed class ServiceFormSubmitBodyTests
{
	private const string start = "<x xmlns='jabber:x:data' type='submit'>";

	/// <summary>Sends the submission as written when every hidden field is in it with its original values.</summary>
	[TestMethod]
	public void Test_01_HiddenUnchanged_SentAsWritten()
	{
		string Serialized = start + "<field var='token'><value>a.b.c</value></field><field var='phone'><value>0701234567</value></field></x>";

		Assert.AreSame(Serialized, ServiceFormSubmitBody.Build(Serialized, [Hidden("token", "a.b.c")]));
		Assert.AreSame(Serialized, ServiceFormSubmitBody.Build(Serialized, []));
	}

	/// <summary>Adds a hidden field the library left out, as one marked read-only, at the end with its original
	/// values.</summary>
	[TestMethod]
	public void Test_02_HiddenLeftOut_Added()
	{
		string Serialized = start + "<field var='phone'><value>0701234567</value></field></x>";

		string Body = ServiceFormSubmitBody.Build(Serialized, [Hidden("token", "a.b.c"), Hidden("step", "1", "2")]);

		Assert.AreEqual(start + "<field var='phone'><value>0701234567</value></field>" +
			"<field var='token'><value>a.b.c</value></field>" +
			"<field var='step'><value>1</value><value>2</value></field></x>", Body);
	}

	/// <summary>Puts back the original values of a hidden field that was changed, in its place.</summary>
	[TestMethod]
	public void Test_03_HiddenChanged_Restored()
	{
		string Serialized = start + "<field var='token'><value>changed</value></field><field var='phone'><value>1</value></field></x>";

		string Body = ServiceFormSubmitBody.Build(Serialized, [Hidden("token", "a.b.c")]);

		Assert.AreEqual(start + "<field var='token'><value>a.b.c</value></field><field var='phone'><value>1</value></field></x>", Body);
	}

	/// <summary>Writes special characters as the library does, and keeps a carriage return in a token.</summary>
	[TestMethod]
	public void Test_04_SpecialCharacters_Encoded()
	{
		string Serialized = start + "<field var='a'><value>x &lt; y &amp; 'z'</value></field></x>";

		string Body = ServiceFormSubmitBody.Build(Serialized, [Hidden("t", "<\"&'>\r\n")]);
		XmlDocument Read = ServiceFormRules.LoadDocument(Body);

		Assert.AreEqual(start + "<field var='a'><value>x &lt; y &amp; &apos;z&apos;</value></field>" +
			"<field var='t'><value>&lt;&quot;&amp;&apos;&gt;&#xD;\n</value></field></x>", Body);
		Assert.AreEqual("<\"&'>\r\n", Read.GetElementsByTagName("value")[1]!.InnerText);
	}

	/// <summary>Takes no value and one empty value as the same, as the library writes a field without values as one empty
	/// value.</summary>
	[TestMethod]
	public void Test_05_EmptyHidden_SameAsNoValue()
	{
		string Serialized = start + "<field var='token'><value/></field></x>";

		Assert.AreSame(Serialized, ServiceFormSubmitBody.Build(Serialized, [Hidden("token")]));
		Assert.AreEqual(start + "<field var='token'><value/></field></x>",
			ServiceFormSubmitBody.Build(start + "</x>", [Hidden("token")]));
	}

	/// <summary>Refuses anything but a submission of a form.</summary>
	[TestMethod]
	public void Test_06_NotSubmission_Refused()
	{
		Assert.ThrowsExactly<XmlException>(() => ServiceFormSubmitBody.Build("<x xmlns='jabber:x:data' type='form'/>", [Hidden("t", "1")]));
		Assert.ThrowsExactly<XmlException>(() => ServiceFormSubmitBody.Build("<x", [Hidden("t", "1")]));
	}

	/// <summary>Leaves out of the answers the characters XML 1.0 forbids, as the library writes them (&amp;#01;) or as they
	/// are, and keeps tabs, line breaks, pairs of surrogates and text that only looks like a reference.</summary>
	[TestMethod]
	public void Test_07_ForbiddenCharacters_LeftOut()
	{
		string Serialized = start + "<field var='a'><value>x&#01;y&#31;z\tw\r\n&#x9;&#xFFFE;&#x110000;</value></field>" +
			"<field var='b'><value>\u0001￿\uD800 ok 😀 &amp;#01;</value></field></x>";
		string Clean = start + "<field var='a'><value>x\ty &#x1F600; 😀</value></field></x>";

		Assert.AreEqual(start + "<field var='a'><value>xyz\tw\r\n&#x9;</value></field>" +
			"<field var='b'><value> ok 😀 &amp;#01;</value></field></x>", ServiceFormSubmitBody.Build(Serialized, []));
		Assert.AreSame(Clean, ServiceFormSubmitBody.WithoutForbiddenCharacters(Clean));
	}

	/// <summary>Leaves the forbidden characters out of the answers also when hidden fields are carried, and never changes a
	/// hidden value.</summary>
	[TestMethod]
	public void Test_08_ForbiddenCharacters_HiddenUnchanged()
	{
		string Carried = start + "<field var='token'><value>a.b.c</value></field><field var='phone'><value>07&#02;01</value></field></x>";
		string LeftOut = start + "<field var='phone'><value>07&#02;01</value></field></x>";

		Assert.AreEqual(start + "<field var='token'><value>a.b.c</value></field><field var='phone'><value>0701</value></field></x>",
			ServiceFormSubmitBody.Build(Carried, [Hidden("token", "a.b.c")]));
		Assert.AreEqual(start + "<field var='phone'><value>0701</value></field><field var='token'><value>a\tb</value></field></x>",
			ServiceFormSubmitBody.Build(LeftOut, [Hidden("token", "a\tb")]));
	}

	private static ServiceFormHiddenField Hidden(string Var, params string[] Values)
	{
		return new ServiceFormHiddenField(Var, Values);
	}
}
