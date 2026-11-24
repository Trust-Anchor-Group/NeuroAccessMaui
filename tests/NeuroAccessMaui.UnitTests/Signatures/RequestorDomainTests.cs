using NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature;

namespace NeuroAccessMaui.UnitTests.Signatures;

/// <summary>Checks when the one who asks for a signature has a website's ID, which the request page then shows by its domain
/// only, and which domain it shows: the ID's DOMAIN claim, only when it is safe to show.</summary>
[TestClass, TestCategory("Unit")]
public sealed class RequestorDomainTests
{
	/// <summary>An ID without a DOMAIN property, with a blank one, or no ID at all, is no website's ID.</summary>
	[TestMethod]
	public void Test_01_Of_NoDomainProperty()
	{
		RequestorDomain Person = RequestorDomain.Of(Properties(("FIRST", "Alice"), ("LAST", "Smith")));
		Assert.IsFalse(Person.IsDomainId);
		Assert.IsNull(Person.ShownDomain);

		Assert.IsFalse(RequestorDomain.Of(null).IsDomainId);
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "  "))).IsDomainId, "A blank DOMAIN is no website's ID.");
	}

	/// <summary>A plain domain claim is shown as it is, whatever personal details the ID also holds.</summary>
	[TestMethod]
	public void Test_02_Of_PlainDomain()
	{
		RequestorDomain Result = RequestorDomain.Of(Properties(("FIRST", "Peter"), ("LAST", "Waher"), ("DOMAIN", "lab.tagroot.io")));

		Assert.IsTrue(Result.IsDomainId);
		Assert.AreEqual("lab.tagroot.io", Result.ShownDomain);
	}

	/// <summary>A claim with spaces around it is trimmed.</summary>
	[TestMethod]
	public void Test_03_Of_Padded()
	{
		Assert.AreEqual("lab.tagroot.io", RequestorDomain.Of(Properties(("DOMAIN", "  lab.tagroot.io \t"))).ShownDomain);
	}

	/// <summary>A claim in mixed case is shown in lower case, so an upper-case I can't pass for an l.</summary>
	[TestMethod]
	public void Test_04_Of_MixedCase()
	{
		Assert.AreEqual("lab.tagroot.io", RequestorDomain.Of(Properties(("DOMAIN", "Lab.TagRoot.IO"))).ShownDomain);
		Assert.AreEqual("paypai.example", RequestorDomain.Of(Properties(("DOMAIN", "PAYPAI.example"))).ShownDomain);
	}

	/// <summary>A claim written with look-alike letters from another script, or hiding invisible characters, is not shown,
	/// also when lower case would turn it into a plain one. The ID still counts as a website's.</summary>
	[TestMethod]
	public void Test_05_Of_LookAlikeOrHidden()
	{
		string?[] Unsafe = ["l\u0430b.tagroot.io", "lab.tagroot.io\u200B", "\u0130nstagram.example", "\u212Aey.example",
			"lab\u202E.tagroot.io"];

		foreach (string? Claim in Unsafe)
		{
			RequestorDomain Result = RequestorDomain.Of(Properties(("DOMAIN", Claim)));
			Assert.IsTrue(Result.IsDomainId, Claim);
			Assert.IsNull(Result.ShownDomain, Claim);
		}
	}

	/// <summary>A claim that is not a domain of at least two labels is not shown: one label, empty labels, other characters,
	/// an address, or a name longer than a domain can be.</summary>
	[TestMethod]
	public void Test_06_Of_NotADomain()
	{
		string?[] NotDomains = ["example", ".lab.tagroot.io", "lab.tagroot.io.", "lab..tagroot.io", "lab tagroot.io",
			"gateway@lab.tagroot.io", "https://lab.tagroot.io", new string('a', 250) + ".com"];

		foreach (string? Claim in NotDomains)
		{
			RequestorDomain Result = RequestorDomain.Of(Properties(("DOMAIN", Claim)));
			Assert.IsTrue(Result.IsDomainId, Claim);
			Assert.IsNull(Result.ShownDomain, Claim);
		}
	}

	/// <summary>Several DOMAIN values that agree, ignoring case and spaces around them, show that domain.</summary>
	[TestMethod]
	public void Test_07_Of_SeveralAgreeing()
	{
		Assert.AreEqual("lab.tagroot.io", RequestorDomain.Of(Properties(("DOMAIN", "lab.tagroot.io"), ("DOMAIN", " LAB.tagroot.io"),
			("domain", "Lab.Tagroot.Io"))).ShownDomain);
	}

	/// <summary>Several DOMAIN values that disagree, or of which one is not safe to show, show no domain.</summary>
	[TestMethod]
	public void Test_08_Of_SeveralDisagreeing()
	{
		RequestorDomain Result = RequestorDomain.Of(Properties(("DOMAIN", "lab.tagroot.io"), ("DOMAIN", "bank.example")));
		Assert.IsTrue(Result.IsDomainId);
		Assert.IsNull(Result.ShownDomain);

		Assert.IsNull(RequestorDomain.Of(Properties(("DOMAIN", "lab.tagroot.io"), ("DOMAIN", "l\u0430b.tagroot.io"))).ShownDomain);
		Assert.AreEqual("lab.tagroot.io", RequestorDomain.Of(Properties(("DOMAIN", "lab.tagroot.io"), ("DOMAIN", " "))).ShownDomain,
			"A blank value claims nothing.");
	}

	/// <summary>A property whose name reads as DOMAIN in another case, or with spaces around it, also makes the ID a website's,
	/// so its personal details never show.</summary>
	[TestMethod]
	public void Test_09_Of_DomainNameInOtherCase()
	{
		RequestorDomain Lower = RequestorDomain.Of(Properties(("FIRST", "Mallory"), ("domain", "lab.tagroot.io")));
		Assert.IsTrue(Lower.IsDomainId);
		Assert.AreEqual("lab.tagroot.io", Lower.ShownDomain);

		Assert.IsTrue(RequestorDomain.Of(Properties((" Domain ", "lab.tagroot.io"))).IsDomainId);
	}

	/// <summary>A property name reads as DOMAIN in any case, also with spaces around it; nothing else does.</summary>
	[TestMethod]
	public void Test_10_IsDomainName()
	{
		string?[] Reads = ["DOMAIN", "domain", "Domain", " DOMAIN", "DOMAIN "];
		string?[] Others = [null, "", "DOMAINS", "MY DOMAIN", "JID", "DOM AIN"];

		foreach (string? Name in Reads)
			Assert.IsTrue(RequestorDomain.IsDomainName(Name), Name ?? "null");

		foreach (string? Name in Others)
			Assert.IsFalse(RequestorDomain.IsDomainName(Name), Name ?? "null");
	}

	private static IEnumerable<(string? Name, string? Value)> Properties(params (string? Name, string? Value)[] Items)
	{
		return Items;
	}
}
