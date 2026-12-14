using NeuroAccessMaui.Services.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks which addresses a review service pushes may be opened: only web pages, never code, files on the phone,
/// links to other apps or this app's own links.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycServiceUrlRulesTests
{
	/// <summary>Restricts review service links to acceptable web addresses.</summary>
	/// <param name="Url">The address.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow("https://review.example.org/start?id=42", KycServiceUrlCheck.Allowed)]
	[DataRow("http://review.example.org/start", KycServiceUrlCheck.Allowed)]
	[DataRow("  HTTPS://Review.Example.org/  ", KycServiceUrlCheck.Allowed)]
	[DataRow("bankid:///?autostarttoken=abc&redirect=null", KycServiceUrlCheck.BlockedScheme)]
	[DataRow("examplereview://start/42", KycServiceUrlCheck.BlockedScheme)]
	[DataRow("market://details?id=org.example", KycServiceUrlCheck.BlockedScheme)]
	[DataRow("javascript:alert(1)", KycServiceUrlCheck.BlockedScheme)]
	[DataRow("JavaScript:alert(1)", KycServiceUrlCheck.BlockedScheme)]
	[DataRow("file:///data/data/app/secret.db", KycServiceUrlCheck.BlockedScheme)]
	[DataRow("content://contacts/people/1", KycServiceUrlCheck.BlockedScheme)]
	[DataRow("data:text/html,<b>hi</b>", KycServiceUrlCheck.BlockedScheme)]
	[DataRow("tel:+46700000000", KycServiceUrlCheck.BlockedScheme)]
	[DataRow("itms-services://?action=download-manifest", KycServiceUrlCheck.BlockedScheme)]
	public void Test_01_Check(string? Url, KycServiceUrlCheck Expected)
	{
		Assert.AreEqual(Expected, KycServiceUrlRules.Check(Url));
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
