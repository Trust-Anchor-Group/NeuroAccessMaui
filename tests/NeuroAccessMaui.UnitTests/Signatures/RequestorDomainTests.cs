using NeuroAccessMaui.UI.Pages.Petitions.PetitionSignature;

namespace NeuroAccessMaui.UnitTests.Signatures;

/// <summary>Checks when the one who asks for a signature has a website's ID, which the request page shows by its domain only:
/// a property named exactly DOMAIN, in any case, whose every value is a valid host name, shown in its ASCII form. Any other ID
/// is a person's, named without any domain it claims.</summary>
[TestClass, TestCategory("Unit")]
public sealed class RequestorDomainTests
{
	/// <summary>An ID without a DOMAIN property, with a blank one, or no ID at all, is a person's.</summary>
	[TestMethod]
	public void Test_01_Of_NoDomainProperty()
	{
		RequestorDomain Person = RequestorDomain.Of(Properties(("FIRST", "Alice"), ("LAST", "Smith")));
		Assert.IsFalse(Person.IsDomainId);
		Assert.IsNull(Person.ShownDomain);

		Assert.IsFalse(RequestorDomain.Of(null).IsDomainId);
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "  "))).IsDomainId, "A blank DOMAIN is no website's ID.");
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", ""))).IsDomainId);
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", null))).IsDomainId);
	}

	/// <summary>A plain domain is shown as it is, whatever personal details the ID also holds.</summary>
	[TestMethod]
	public void Test_02_Of_PlainDomain()
	{
		RequestorDomain Result = RequestorDomain.Of(Properties(("FIRST", "Peter"), ("LAST", "Waher"), ("DOMAIN", "lab.tagroot.io")));

		Assert.IsTrue(Result.IsDomainId);
		Assert.AreEqual("lab.tagroot.io", Result.ShownDomain);
	}

	/// <summary>The exact name in another case is the DOMAIN property.</summary>
	[TestMethod]
	public void Test_03_Of_ExactNameInOtherCase()
	{
		Assert.AreEqual("lab.tagroot.io", RequestorDomain.Of(Properties(("domain", "lab.tagroot.io"))).ShownDomain);
		Assert.AreEqual("lab.tagroot.io", RequestorDomain.Of(Properties(("Domain", "lab.tagroot.io"))).ShownDomain);
	}

	/// <summary>A name with spaces around it, or written with look-alike letters, is not the DOMAIN property, so the ID is a
	/// person's.</summary>
	[TestMethod]
	public void Test_04_Of_NotTheDomainName()
	{
		string?[] Names = ["DOMAIN ", " DOMAIN", "DOM AIN", "DOMAINS", "doma\u0131n", "DOMA\u0130N", "D\u039FMAIN", "\uFF24OMAIN"];

		foreach (string? Name in Names)
		{
			Assert.IsFalse(RequestorDomain.IsDomainProperty(Name), Name);
			Assert.IsFalse(RequestorDomain.Of(Properties(("FIRST", "Mallory"), (Name, "bank.example"))).IsDomainId, Name);
		}

		Assert.IsTrue(RequestorDomain.IsDomainProperty("DOMAIN"));
		Assert.IsFalse(RequestorDomain.IsDomainProperty(null));
	}

	/// <summary>A value with white space anywhere, leading, trailing or inside, is not a valid host name; it is not trimmed.</summary>
	[TestMethod]
	public void Test_05_Of_ValueWithSpaces()
	{
		string?[] Values = [" lab.tagroot.io", "lab.tagroot.io ", "lab .tagroot.io", "lab.tagroot.io\t", "lab.tagroot.io\u00A0"];

		foreach (string? Value in Values)
		{
			Assert.IsNull(RequestorDomain.HostName(Value), Value);
			Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", Value))).IsDomainId, Value);
		}
	}

	/// <summary>A value in mixed case is shown in lower case.</summary>
	[TestMethod]
	public void Test_06_Of_MixedCase()
	{
		Assert.AreEqual("lab.tagroot.io", RequestorDomain.Of(Properties(("DOMAIN", "Lab.TagRoot.IO"))).ShownDomain);
		Assert.AreEqual("paypai.example", RequestorDomain.Of(Properties(("DOMAIN", "PAYPAI.example"))).ShownDomain);
	}

	/// <summary>A domain in another script is shown in its ASCII form, never as letters that look like another domain's.</summary>
	[TestMethod]
	public void Test_07_Of_IdnShowsAscii()
	{
		Assert.AreEqual("xn--bcher-kva.example", RequestorDomain.Of(Properties(("DOMAIN", "b\u00FCcher.example"))).ShownDomain);

		string? LookAlike = RequestorDomain.Of(Properties(("DOMAIN", "l\u0430b.tagroot.io"))).ShownDomain;
		Assert.IsNotNull(LookAlike);
		Assert.IsTrue(LookAlike.StartsWith("xn--", StringComparison.Ordinal), LookAlike);
		Assert.AreNotEqual("lab.tagroot.io", LookAlike);
	}

	/// <summary>A value that is not a valid host name makes the ID a person's: invisible characters, an invalid IDN, a label
	/// or name too long, one label only, an empty label, or other characters.</summary>
	[TestMethod]
	public void Test_08_Of_InvalidHostName()
	{
		string?[] Invalid = ["lab.tagroot.io\u200B", "lab\u202E.tagroot.io", "\uD800ab.example", new string('a', 64) + ".example",
			string.Join(".", Enumerable.Repeat(new string('a', 60), 5)) + ".example",
			"example", "lab..tagroot.io", ".lab.tagroot.io", "gateway@lab.tagroot.io", "https://lab.tagroot.io", "lab_x.example"];

		foreach (string? Value in Invalid)
		{
			Assert.IsNull(RequestorDomain.HostName(Value), Value);
			Assert.IsFalse(RequestorDomain.Of(Properties(("FIRST", "Mallory"), ("DOMAIN", Value))).IsDomainId, Value);
		}
	}

	/// <summary>Several DOMAIN properties that agree after normalization show that domain; ones that disagree, or of which one
	/// is not valid or blank, make the ID a person's.</summary>
	[TestMethod]
	public void Test_09_Of_SeveralValues()
	{
		Assert.AreEqual("lab.tagroot.io", RequestorDomain.Of(Properties(("DOMAIN", "lab.tagroot.io"), ("domain", "LAB.tagroot.io"),
			("Domain", "Lab.Tagroot.Io"))).ShownDomain);

		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "lab.tagroot.io"), ("DOMAIN", "bank.example"))).IsDomainId);
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "lab.tagroot.io"), ("DOMAIN", "l\u0430b.tagroot.io"))).IsDomainId);
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "lab.tagroot.io"), ("DOMAIN", "lab..tagroot.io"))).IsDomainId);
		Assert.IsFalse(RequestorDomain.Of(Properties(("DOMAIN", "lab.tagroot.io"), ("DOMAIN", " "))).IsDomainId);
	}

	/// <summary>An ID applied for through the Agent API, with an AGENT property, shows its valid domain like any other.</summary>
	[TestMethod]
	public void Test_10_Of_AgentApiId()
	{
		Assert.AreEqual("lab.tagroot.io", RequestorDomain.Of(Properties(("AGENT", "true"), ("FIRST", "Peter"),
			("DOMAIN", "lab.tagroot.io"))).ShownDomain);
	}

	/// <summary>A person whose ID has a property that reads as DOMAIN in another spelling is named without it: the property
	/// is left out of the name, so the name never reads as "bank.example (Mallory)".</summary>
	[TestMethod]
	public void Test_11_PersonNameLeavesOutDomainClaims()
	{
		(string? Name, string? Value)[] Id = [("FIRST", "Mallory"), ("doma\u0131n", "bank.example"), ("DOMAIN ", "bank.example"),
			(" domain", "bank.example"), ("LAST", "Smith")];

		Assert.IsFalse(RequestorDomain.Of(Id).IsDomainId);
		Assert.IsTrue(RequestorDomain.HasDomainClaim(Id));

		(string? Name, string? Value)[] Kept = [.. RequestorDomain.WithoutDomainClaims(Id, Property => Property.Name)];
		CollectionAssert.AreEqual(new[] { "FIRST", "LAST" }, Kept.Select(Property => Property.Name).ToArray());
		Assert.IsFalse(Kept.Any(Property => Property.Value == "bank.example"));

		Assert.IsFalse(RequestorDomain.HasDomainClaim(Properties(("FIRST", "Alice"))));
		Assert.IsFalse(RequestorDomain.HasDomainClaim(Properties(("DOMAIN", ""))), "An empty claim names nothing.");
	}

	/// <summary>A property name reads as DOMAIN, for leaving it out of a person's name, in any case, with spaces around it, or
	/// with letters that only become DOMAIN in upper case; nothing else does.</summary>
	[TestMethod]
	public void Test_12_ReadsAsDomain()
	{
		string?[] Reads = ["DOMAIN", "domain", "Domain", " DOMAIN", "DOMAIN ", "doma\u0131n"];
		string?[] Others = [null, "", "DOMAINS", "MY DOMAIN", "JID", "DOM AIN"];

		foreach (string? Name in Reads)
			Assert.IsTrue(RequestorDomain.ReadsAsDomain(Name), Name ?? "null");

		foreach (string? Name in Others)
			Assert.IsFalse(RequestorDomain.ReadsAsDomain(Name), Name ?? "null");
	}

	private static IEnumerable<(string? Name, string? Value)> Properties(params (string? Name, string? Value)[] Items)
	{
		return Items;
	}
}
