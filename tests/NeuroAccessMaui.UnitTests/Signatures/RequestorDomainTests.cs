using NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature;
using NeuroAccessMaui.UI.Pages.Signatures.SignIn;

namespace NeuroAccessMaui.UnitTests.Signatures;

/// <summary>Checks when a signature request from an ID that claims a website is shown by the domain it comes from only: when
/// the ID's DOMAIN is exactly that domain and was vouched for there. Otherwise the page shows the person and warns.</summary>
[TestClass, TestCategory("Unit")]
public sealed class RequestorDomainTests
{
	private const string gatewayId = "2f81c6a0-1b2c@legal.lab.tagroot.io";
	private const string gatewaySender = "gateway@lab.tagroot.io/web";

	/// <summary>An ID without a DOMAIN property is a person's or an organization's, and is shown as before.</summary>
	[TestMethod]
	public void Test_01_Of_NoDomainProperty()
	{
		RequestorDomain Result = RequestorDomain.Of(Properties(("FIRST", "Alice"), ("LAST", "Smith")), "alice@legal.lab.tagroot.io", true,
			"alice@lab.tagroot.io/phone");

		Assert.IsFalse(Result.IsDomainId);
		Assert.IsFalse(Result.IsConfirmed);
		Assert.AreEqual("lab.tagroot.io", Result.Domain);

		Assert.IsFalse(RequestorDomain.Of(null, null, false, "alice@lab.tagroot.io").IsDomainId);
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "  ")), gatewayId, true, gatewaySender).IsDomainId,
			"A blank DOMAIN is no website's ID.");
	}

	/// <summary>A website's ID whose DOMAIN is the domain the request comes from, issued by the trust provider at that domain
	/// and approved, is shown by its domain as confirmed, whatever personal details it also holds.</summary>
	[TestMethod]
	public void Test_02_Of_ConfirmedDomain()
	{
		RequestorDomain Result = RequestorDomain.Of(Properties(("FIRST", "Peter"), ("BDAY", "1"), ("DOMAIN", "lab.tagroot.io")), gatewayId,
			true, gatewaySender);

		Assert.IsTrue(Result.IsDomainId);
		Assert.IsTrue(Result.IsConfirmed);
		Assert.AreEqual("lab.tagroot.io", Result.Domain);

		Assert.IsTrue(RequestorDomain.Of(Properties(("DOMAIN", "LAB.tagroot.io")), gatewayId, true, "gateway@Lab.TagRoot.io").IsConfirmed,
			"Domains compare without case.");

		RequestorDomain LowerCaseName = RequestorDomain.Of(Properties(("domain", "lab.tagroot.io")), gatewayId, true, gatewaySender);
		Assert.IsTrue(LowerCaseName.IsDomainId, "A name in another case still claims a website.");
		Assert.IsFalse(LowerCaseName.IsConfirmed, "A server in some cultures never finds a name that is not in capitals.");

		RequestorDomain PaddedValue = RequestorDomain.Of(Properties(("DOMAIN", " lab.tagroot.io ")), gatewayId, true, gatewaySender);
		Assert.IsTrue(PaddedValue.IsDomainId);
		Assert.IsFalse(PaddedValue.IsConfirmed, "A value with spaces around it is not the domain the server checked.");

		RequestorDomain PaddedName = RequestorDomain.Of(Properties(("DOMAIN ", "lab.tagroot.io")), gatewayId, true, gatewaySender);
		Assert.IsTrue(PaddedName.IsDomainId, "A name with spaces around it still claims a website.");
		Assert.IsFalse(PaddedName.IsConfirmed, "The server never checks a property named DOMAIN with spaces around it.");

		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "lab.tagroot.io"), (" DOMAIN", "lab.tagroot.io")), gatewayId, true,
			gatewaySender).IsConfirmed, "One inexact name is enough to leave the claim unconfirmed.");
	}

	/// <summary>A DOMAIN that is not the domain the request comes from is not confirmed, and the page names the sender's domain,
	/// never the claimed one.</summary>
	[TestMethod]
	public void Test_03_Of_OtherDomain()
	{
		RequestorDomain Result = RequestorDomain.Of(Properties(("DOMAIN", "bank.example")), "x@legal.evil.example", true,
			"mallory@evil.example");

		Assert.IsTrue(Result.IsDomainId);
		Assert.IsFalse(Result.IsConfirmed);
		Assert.AreEqual("evil.example", Result.Domain);

		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "shop.example")), "x@legal.example", true, "gateway@example").IsConfirmed,
			"A subdomain is another website.");
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "lab.tagroot.io")), gatewayId, true, null).IsConfirmed,
			"Without the sender's address there is nothing to confirm it by.");
	}

	/// <summary>A sender address on the claimed domain does not confirm it when the ID was issued by a trust provider elsewhere,
	/// which could have written that address itself.</summary>
	[TestMethod]
	public void Test_04_Of_ProviderElsewhere()
	{
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "bank.example")), "x@legal.evil.example", true,
			"teller@bank.example").IsConfirmed);
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "bank.example")), "x@legal.bank.example.evil.example", true,
			"teller@bank.example").IsConfirmed);
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "bank.example")), "no-provider", true,
			"teller@bank.example").IsConfirmed);
		Assert.IsTrue(RequestorDomain.Of(Properties(("DOMAIN", "bank.example")), "x@legal.bank.example", true,
			"teller@bank.example").IsConfirmed);
	}

	/// <summary>An ID that is not approved does not confirm its domain.</summary>
	[TestMethod]
	public void Test_05_Of_NotApproved()
	{
		RequestorDomain Result = RequestorDomain.Of(Properties(("DOMAIN", "lab.tagroot.io")), gatewayId, false, gatewaySender);

		Assert.IsTrue(Result.IsDomainId);
		Assert.IsFalse(Result.IsConfirmed);
	}

	/// <summary>A domain written with look-alike letters, invisible characters or several different DOMAIN values is not
	/// confirmed.</summary>
	[TestMethod]
	public void Test_06_Of_NotPlainOrConflicting()
	{
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "l\u0430b.tagroot.io")), "x@legal.l\u0430b.tagroot.io", true,
			"gateway@l\u0430b.tagroot.io").IsConfirmed);
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "lab.tagroot.io\u200B")), gatewayId, true, gatewaySender).IsConfirmed);
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "lab.tagroot.io"), ("DOMAIN", "bank.example")), gatewayId, true,
			gatewaySender).IsConfirmed);
		Assert.IsTrue(RequestorDomain.Of(Properties(("DOMAIN", "lab.tagroot.io"), ("DOMAIN", "lab.tagroot.io")), gatewayId, true,
			gatewaySender).IsConfirmed);
	}

	/// <summary>A plain domain is ASCII letters, digits, hyphens and dots, with no empty part.</summary>
	[TestMethod]
	public void Test_07_IsPlainDomain()
	{
		Assert.IsTrue(SignInRequest.IsPlainDomain("lab.tagroot.io"));
		Assert.IsTrue(SignInRequest.IsPlainDomain("xn--bcher-kva.example"));

		string?[] NotPlain = [null, "", ".lab.tagroot.io", "lab.tagroot.io.", "lab..tagroot.io", "lab tagroot.io", "b\u0430nk.example",
			"bank\u200B.example", "user@bank.example"];

		foreach (string? Domain in NotPlain)
			Assert.IsFalse(SignInRequest.IsPlainDomain(Domain), Domain ?? "null");
	}

	/// <summary>Only the broker's own trust provider confirms a domain: at the domain itself, or at legal.&lt;domain&gt;. Never
	/// a provider for a parent domain, such as one under evil.co.uk for co.uk, another label under the domain, or any provider
	/// for a domain of a single label.</summary>
	[TestMethod]
	public void Test_08_Of_OwnProviderOnly()
	{
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "co.uk")), "x@legal.evil.co.uk", true, "mallory@co.uk").IsConfirmed);
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "bank.example")), "x@legal.a.bank.example", true,
			"teller@bank.example").IsConfirmed);
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "bank.example")), "x@trust.bank.example", true,
			"teller@bank.example").IsConfirmed, "Only legal.<domain> is the broker's own provider.");
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "example")), "x@legal.example", true, "teller@example").IsConfirmed,
			"A domain of a single label is never confirmed.");
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "example")), "x@example", true, "teller@example").IsConfirmed);
		Assert.IsTrue(RequestorDomain.Of(Properties(("DOMAIN", "bank.example")), "x@bank.example", true,
			"teller@bank.example").IsConfirmed, "A provider at the domain itself vouches for it.");
		Assert.IsTrue(RequestorDomain.Of(Properties(("DOMAIN", "lab.tagroot.io")), gatewayId, true, gatewaySender).IsConfirmed);
	}

	/// <summary>A property name reads as DOMAIN in any case, also with spaces around it; nothing else does.</summary>
	[TestMethod]
	public void Test_09_IsDomainName()
	{
		string?[] Reads = ["DOMAIN", "domain", "Domain", " DOMAIN", "DOMAIN "];
		string?[] Others = [null, "", "DOMAINS", "MY DOMAIN", "JID", "DOM AIN"];

		foreach (string? Name in Reads)
			Assert.IsTrue(RequestorDomain.IsDomainName(Name), Name ?? "null");

		foreach (string? Name in Others)
			Assert.IsFalse(RequestorDomain.IsDomainName(Name), Name ?? "null");
	}

	/// <summary>An ID applied for through the Agent API, which always holds an AGENT property, never has its DOMAIN confirmed,
	/// since the broker does not check DOMAIN on that route. Its holder is shown as a person, with the warning.</summary>
	[TestMethod]
	public void Test_10_Of_AgentApiId()
	{
		RequestorDomain Result = RequestorDomain.Of(Properties(("FIRST", "Mallory"), ("AGENT", "true"), ("DOMAIN", "lab.tagroot.io")),
			gatewayId, true, gatewaySender);

		Assert.IsTrue(Result.IsDomainId);
		Assert.IsFalse(Result.IsConfirmed);

		string?[] AgentNames = ["agent", "Agent", " AGENT", "AGENT "];

		foreach (string? Name in AgentNames)
		{
			Assert.IsFalse(RequestorDomain.Of(Properties((Name, "x"), ("DOMAIN", "lab.tagroot.io")), gatewayId, true,
				gatewaySender).IsConfirmed, Name ?? "null");
		}

		Assert.IsFalse(RequestorDomain.Of(Properties(("AGENT", ""), ("DOMAIN", "lab.tagroot.io")), gatewayId, true,
			gatewaySender).IsConfirmed, "An AGENT property counts even without a value.");
		Assert.IsTrue(RequestorDomain.Of(Properties(("AGENTS", "x"), ("DOMAIN", "lab.tagroot.io")), gatewayId, true,
			gatewaySender).IsConfirmed, "Only a name that reads as AGENT counts.");
	}

	private static IEnumerable<(string? Name, string? Value)> Properties(params (string? Name, string? Value)[] Items)
	{
		return Items;
	}
}
