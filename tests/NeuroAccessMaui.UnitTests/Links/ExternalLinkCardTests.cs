using NeuroAccessMaui.Links;

namespace NeuroAccessMaui.UnitTests.Links;

/// <summary>Checks what the question before an outside link shows: the bold line that names where the link goes, and the
/// link itself.</summary>
[TestClass, TestCategory("Unit")]
public sealed class ExternalLinkCardTests
{
	/// <summary>A trusted name put before an @ is not the host, so the real host is shown.</summary>
	[TestMethod]
	public void Test_01_HostLine_NameBeforeAt_ShowsRealHost()
	{
		Assert.AreEqual("evil.example", ExternalLinkCard.HostLine(new Uri("https://trusted.example@evil.example/pay")));
		Assert.AreEqual("evil.example", ExternalLinkCard.HostLine(new Uri("https://trusted.example:443@evil.example/")));
	}

	/// <summary>A look-alike host in another alphabet shows in its ASCII form.</summary>
	[TestMethod]
	public void Test_02_HostLine_LookAlike_ShowsAsciiForm()
	{
		string Host = ExternalLinkCard.HostLine(new Uri("https://\u0430pple.com/"));

		Assert.IsTrue(Host.StartsWith("xn--", StringComparison.Ordinal), Host);
	}

	/// <summary>A mail link shows its scheme, not the domain of the address.</summary>
	[TestMethod]
	public void Test_03_HostLine_MailLink_ShowsScheme()
	{
		Assert.AreEqual("mailto", ExternalLinkCard.HostLine(new Uri("mailto:support@bank.example?bcc=x@evil.example")));
	}

	/// <summary>A mark that turns text around is percent-encoded, so the link can't read as another one.</summary>
	[TestMethod]
	public void Test_04_LinkLine_DirectionMark_IsEncoded()
	{
		string Line = ExternalLinkCard.LinkLine(new Uri("https://evil.example/?\u202E/moc.elpmaxe-knab//:sptth"));

		Assert.IsFalse(Line.Contains('\u202E'), Line);
		Assert.IsTrue(Line.Contains("%E2%80%AE", StringComparison.OrdinalIgnoreCase), Line);
	}

	/// <summary>A long link is cut after 200 characters, and the cut is marked.</summary>
	[TestMethod]
	public void Test_05_LinkLine_Long_IsCut()
	{
		string Line = ExternalLinkCard.LinkLine(new Uri("https://site.example/" + new string('a', 300)));

		Assert.AreEqual(201, Line.Length);
		Assert.IsTrue(Line.EndsWith('…'));
	}

	/// <summary>A short link is shown whole.</summary>
	[TestMethod]
	public void Test_06_LinkLine_Short_IsWhole()
	{
		Assert.AreEqual("https://site.example/page?a=1", ExternalLinkCard.LinkLine(new Uri("https://site.example/page?a=1")));
	}
}
