using NeuroAccessMaui.Services.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks which addresses a review service pushes may be opened: only web pages, never code, files on the phone,
/// links to other apps or this app's own links.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycServiceUrlRulesTests
{
	/// <summary>Opens a web page over https or http.</summary>
	[TestMethod]
	public void Test_01_WebPages_Allowed()
	{
		Assert.AreEqual(KycServiceUrlCheck.Allowed, KycServiceUrlRules.Check("https://review.example.org/start?id=42"));
		Assert.AreEqual(KycServiceUrlCheck.Allowed, KycServiceUrlRules.Check("http://review.example.org/start"));
		Assert.AreEqual(KycServiceUrlCheck.Allowed, KycServiceUrlRules.Check("  HTTPS://Review.Example.org/  "));
	}

	/// <summary>Never opens a link to another app: the app's link service opens only web pages, so it would only show an
	/// error.</summary>
	[TestMethod]
	public void Test_02_OtherApps_Blocked()
	{
		Assert.AreEqual(KycServiceUrlCheck.BlockedScheme, KycServiceUrlRules.Check("bankid:///?autostarttoken=abc&redirect=null"));
		Assert.AreEqual(KycServiceUrlCheck.BlockedScheme, KycServiceUrlRules.Check("examplereview://start/42"));
		Assert.AreEqual(KycServiceUrlCheck.BlockedScheme, KycServiceUrlRules.Check("market://details?id=org.example"));
	}

	/// <summary>Never opens an address that runs code, reads files or content on the phone, or holds data.</summary>
	[TestMethod]
	public void Test_03_DangerousSchemes_Blocked()
	{
		Assert.AreEqual(KycServiceUrlCheck.BlockedScheme, KycServiceUrlRules.Check("javascript:alert(1)"));
		Assert.AreEqual(KycServiceUrlCheck.BlockedScheme, KycServiceUrlRules.Check("JavaScript:alert(1)"));
		Assert.AreEqual(KycServiceUrlCheck.BlockedScheme, KycServiceUrlRules.Check("file:///data/data/app/secret.db"));
		Assert.AreEqual(KycServiceUrlCheck.BlockedScheme, KycServiceUrlRules.Check("content://contacts/people/1"));
		Assert.AreEqual(KycServiceUrlCheck.BlockedScheme, KycServiceUrlRules.Check("data:text/html,<b>hi</b>"));
		Assert.AreEqual(KycServiceUrlCheck.BlockedScheme, KycServiceUrlRules.Check("tel:+46700000000"));
		Assert.AreEqual(KycServiceUrlCheck.BlockedScheme, KycServiceUrlRules.Check("itms-services://?action=download-manifest"));
	}

	/// <summary>Never opens one of this app's own links, which would act inside the app.</summary>
	[TestMethod]
	public void Test_04_AppSchemes_Blocked()
	{
		foreach (string Scheme in new[] { "iotid", "tagsign", "edaler", "nfeat", "iotsc", "iotdisco", "obinfo", "xmpp", "aes256", "neuroaccess" })
			Assert.AreEqual(KycServiceUrlCheck.AppScheme, KycServiceUrlRules.Check(Scheme + ":something"), Scheme);

		Assert.AreEqual(KycServiceUrlCheck.AppScheme, KycServiceUrlRules.Check("TagSign:abc"));
	}

	/// <summary>Never opens an Android intent address, with or without extras.</summary>
	[TestMethod]
	public void Test_05_Intents_Blocked()
	{
		Assert.AreEqual(KycServiceUrlCheck.BlockedScheme,
			KycServiceUrlRules.Check("intent://start#Intent;scheme=examplereview;package=org.example.review;end"));
		Assert.AreEqual(KycServiceUrlCheck.BlockedScheme,
			KycServiceUrlRules.Check("intent://start#Intent;scheme=https;S.browser_fallback_url=https%3A%2F%2Fexample.org;end"));
		Assert.AreEqual(KycServiceUrlCheck.BlockedScheme, KycServiceUrlRules.Check("intent:start"));
	}

	/// <summary>Never opens a web address without a host, or with a user name before the host that could hide where it
	/// leads.</summary>
	[TestMethod]
	public void Test_06_WebAddresses_NeedHostWithoutUser()
	{
		Assert.AreEqual(KycServiceUrlCheck.BadWebAddress, KycServiceUrlRules.Check("https://bank.example.org@evil.example.com/"));
		Assert.AreNotEqual(KycServiceUrlCheck.Allowed, KycServiceUrlRules.Check("https:///path"));
	}

	/// <summary>Never opens an empty, too long or malformed address, one with white space or control characters inside, or a
	/// file path.</summary>
	[TestMethod]
	public void Test_07_Malformed_Blocked()
	{
		Assert.AreEqual(KycServiceUrlCheck.Empty, KycServiceUrlRules.Check(null));
		Assert.AreEqual(KycServiceUrlCheck.Empty, KycServiceUrlRules.Check("   "));
		Assert.AreEqual(KycServiceUrlCheck.TooLong, KycServiceUrlRules.Check("https://example.org/" + new string('a', KycServiceUrlRules.MaxLength)));
		Assert.AreEqual(KycServiceUrlCheck.Malformed, KycServiceUrlRules.Check("https://example.org/a b"));
		Assert.AreEqual(KycServiceUrlCheck.Malformed, KycServiceUrlRules.Check("https://example.org/\nx"));
		Assert.AreEqual(KycServiceUrlCheck.Malformed, KycServiceUrlRules.Check("no scheme here"));
		Assert.AreEqual(KycServiceUrlCheck.Malformed, KycServiceUrlRules.Check("/relative/path"));
		Assert.AreEqual(KycServiceUrlCheck.Malformed, KycServiceUrlRules.Check("1abc://start"));
		Assert.AreNotEqual(KycServiceUrlCheck.Allowed, KycServiceUrlRules.Check(@"c:\Windows\System32"));
	}

	/// <summary>Reads the scheme of an address only when it is a valid scheme.</summary>
	[TestMethod]
	public void Test_08_SchemeOf_ValidSchemesOnly()
	{
		Assert.AreEqual("https", KycServiceUrlRules.SchemeOf("https://example.org"));
		Assert.AreEqual("my-app.v2+x", KycServiceUrlRules.SchemeOf("my-app.v2+x:go"));
		Assert.IsNull(KycServiceUrlRules.SchemeOf(":nothing"));
		Assert.IsNull(KycServiceUrlRules.SchemeOf("no colon"));
		Assert.IsNull(KycServiceUrlRules.SchemeOf("we ird:x"));
	}
}
