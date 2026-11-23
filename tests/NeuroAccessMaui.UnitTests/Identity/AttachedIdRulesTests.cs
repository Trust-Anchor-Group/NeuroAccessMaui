using NeuroAccessMaui.UI.Pages.Identity;

namespace NeuroAccessMaui.UnitTests.Identity;

/// <summary>Checks when an ID that comes with a contact request is taken as the sender's, so the app may name them by it.</summary>
[TestClass, TestCategory("Unit")]
public sealed class AttachedIdRulesTests
{
	/// <summary>Refuses someone else's valid ID attached by a sender on another server: the ID's address is not the
	/// sender's.</summary>
	[TestMethod]
	public void Test_01_IsChecked_SomeoneElsesId_False()
	{
		Assert.IsFalse(AttachedIdRules.IsChecked(true, "alice@example.org", "mallory@evil.example"));
		Assert.IsFalse(AttachedIdRules.IsChecked(true, "alice@example.org", "alice@example.org.evil.example"));
	}

	/// <summary>Accepts a valid ID whose address is the sender's, without regard to case or the device part.</summary>
	[TestMethod]
	public void Test_02_IsChecked_Matching_True()
	{
		Assert.IsTrue(AttachedIdRules.IsChecked(true, "alice@example.org", "alice@example.org"));
		Assert.IsTrue(AttachedIdRules.IsChecked(true, "Alice@Example.org", "alice@example.org/phone"));
	}

	/// <summary>Refuses an ID without an address, which belongs to nobody.</summary>
	[TestMethod]
	public void Test_03_IsChecked_NoAddress_False()
	{
		Assert.IsFalse(AttachedIdRules.IsChecked(true, null, "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.IsChecked(true, " ", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.IsChecked(true, "alice@example.org", null));
	}

	/// <summary>Refuses an ID whose signatures are not valid, even with the sender's address.</summary>
	[TestMethod]
	public void Test_04_IsChecked_InvalidSignatures_False()
	{
		Assert.IsFalse(AttachedIdRules.IsChecked(false, "alice@example.org", "alice@example.org"));
	}

	/// <summary>Takes a stored ID as a contact's only when its address is the contact's.</summary>
	[TestMethod]
	public void Test_05_IsOwnedBy()
	{
		Assert.IsTrue(AttachedIdRules.IsOwnedBy("bob@example.org", " BOB@example.org "));
		Assert.IsFalse(AttachedIdRules.IsOwnedBy("bob@example.org", "eve@example.org"));
		Assert.IsFalse(AttachedIdRules.IsOwnedBy("/res", "/res"));
	}

	/// <summary>Believes an ID numbered in its provider's address, whose provider is <c>legal.</c> and a server, and whose chat
	/// address is an account on that server, without regard to case. An ID without an address holds too.</summary>
	[TestMethod]
	public void Test_06_IsIssuedBy_Matching_True()
	{
		Assert.IsTrue(AttachedIdRules.IsIssuedBy("2c6f@legal.example.org", "legal.example.org", "alice@example.org"));
		Assert.IsTrue(AttachedIdRules.IsIssuedBy("2c6f@LEGAL.example.org", "legal.EXAMPLE.org", "Alice@Example.ORG"));
		Assert.IsTrue(AttachedIdRules.IsIssuedBy("2c6f@legal.example.org", "legal.example.org", null));
		Assert.IsTrue(AttachedIdRules.IsIssuedBy("2c6f@legal.lab.example.org", "legal.lab.example.org", "elin@lab.example.org"));
	}

	/// <summary>Doesn't believe an ID signed by a provider that gives it another provider's number, or an address on another
	/// server, as a forged ID in a chat message might.</summary>
	[TestMethod]
	public void Test_07_IsIssuedBy_OtherServer_False()
	{
		Assert.IsFalse(AttachedIdRules.IsIssuedBy("2c6f@legal.bank.example", "legal.evil.example", "mallory@evil.example"));
		Assert.IsFalse(AttachedIdRules.IsIssuedBy("2c6f@legal.evil.example", "legal.evil.example", "alice@bank.example"));
		Assert.IsFalse(AttachedIdRules.IsIssuedBy("2c6f@legal.notevil.example", "legal.notevil.example", "mallory@evil.example"));
		Assert.IsFalse(AttachedIdRules.IsIssuedBy("2c6f@legal.example.org", null, "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.IsIssuedBy("2c6f", "legal.example.org", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.IsIssuedBy("a@b@legal.example.org", "legal.example.org", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.IsIssuedBy("2c6f@legal.example.org", "legal.example.org", "example.org"));
	}

	/// <summary>Takes an ID as genuine only when it validated and holds together with its provider.</summary>
	[TestMethod]
	public void Test_08_IsGenuine()
	{
		Assert.IsTrue(AttachedIdRules.IsGenuine(true, "2c6f@legal.example.org", "legal.example.org", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.IsGenuine(false, "2c6f@legal.example.org", "legal.example.org", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.IsGenuine(true, "2c6f@legal.bank.example", "legal.evil.example", "alice@bank.example"));
	}

	/// <summary>A rogue provider that puts a device part in the number and the provider, so a request for its key goes to its
	/// own server while the parts look like another's, is not believed.</summary>
	[TestMethod]
	public void Test_09_IsIssuedBy_ResourcePart_False()
	{
		Assert.IsFalse(AttachedIdRules.IsIssuedBy("g@evil.example/x.example.org", "evil.example/x.example.org", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.IsIssuedBy("g@legal.example.org/x", "legal.example.org/x", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.IsIssuedBy("g@legal.example.org", "legal.example.org", "alice@example.org/phone"));
		Assert.IsFalse(AttachedIdRules.IsIssuedBy("g@legal.example.org:5222", "legal.example.org:5222", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.IsIssuedBy("g@legal..example.org", "legal..example.org", "alice@.example.org"));
		Assert.IsFalse(AttachedIdRules.IsIssuedBy("g@legal.example.org ", "legal.example.org ", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.IsIssuedBy("g h@legal.example.org", "legal.example.org", "alice@example.org"));
	}

	/// <summary>A provider vouches only for accounts on its own server, never on a parent domain: <c>legal.x.example.org</c>,
	/// the provider of <c>x.example.org</c>, can't claim <c>alice@example.org</c>, and <c>x.example.org</c> is not a provider
	/// at all.</summary>
	[TestMethod]
	public void Test_10_IsIssuedBy_ParentDomain_False()
	{
		Assert.IsFalse(AttachedIdRules.IsIssuedBy("g@legal.x.example.org", "legal.x.example.org", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.IsIssuedBy("g@x.example.org", "x.example.org", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.IsIssuedBy("g@legal.example.org", "legal.example.org", "alice@sub.example.org"));
	}

	/// <summary>Finds the server of a provider, and only of a provider: <c>legal.</c> followed by a plain domain name.</summary>
	[TestMethod]
	public void Test_11_ServerDomainOf()
	{
		Assert.AreEqual("example.org", AttachedIdRules.ServerDomainOf("legal.example.org"));
		Assert.AreEqual("example.org", AttachedIdRules.ServerDomainOf("LEGAL.example.org"));
		Assert.AreEqual("localhost", AttachedIdRules.ServerDomainOf("legal.localhost"));
		Assert.IsNull(AttachedIdRules.ServerDomainOf("example.org"));
		Assert.IsNull(AttachedIdRules.ServerDomainOf("legal"));
		Assert.IsNull(AttachedIdRules.ServerDomainOf("legal."));
		Assert.IsNull(AttachedIdRules.ServerDomainOf("legal.example.org/x"));
		Assert.IsNull(AttachedIdRules.ServerDomainOf(null));
		Assert.AreEqual("legal.example.org", AttachedIdRules.ProviderOf("2c6f@legal.example.org"));
		Assert.IsNull(AttachedIdRules.ProviderOf("2c6f@evil.example/legal.example.org"));
	}

	/// <summary>Only plain domain names pass: no device part, port, at sign, space or empty label.</summary>
	[TestMethod]
	public void Test_12_IsPlainDomain()
	{
		Assert.IsTrue(AttachedIdRules.IsPlainDomain("legal.example-1.org"));
		Assert.IsFalse(AttachedIdRules.IsPlainDomain("legal.example.org/"));
		Assert.IsFalse(AttachedIdRules.IsPlainDomain("legal.example.org:443"));
		Assert.IsFalse(AttachedIdRules.IsPlainDomain("a@legal.example.org"));
		Assert.IsFalse(AttachedIdRules.IsPlainDomain("legal .example.org"));
		Assert.IsFalse(AttachedIdRules.IsPlainDomain(".example.org"));
		Assert.IsFalse(AttachedIdRules.IsPlainDomain("example.org."));
		Assert.IsFalse(AttachedIdRules.IsPlainDomain(string.Empty));
		Assert.IsFalse(AttachedIdRules.IsPlainDomain(null));
	}

	/// <summary>A chat message with a quick-login reference is filed under the referenced ID's address only when it comes
	/// from the ID's provider or the server of the address, and the ID is genuine.</summary>
	[TestMethod]
	public void Test_13_AcceptsQuickLoginReference_FromProvider_True()
	{
		Assert.IsTrue(AttachedIdRules.AcceptsQuickLoginReference("legal.example.org", true, "2c6f@legal.example.org",
			"legal.example.org", "alice@example.org", "alice@example.org"));
		Assert.IsTrue(AttachedIdRules.AcceptsQuickLoginReference("example.org", true, "2c6f@legal.example.org",
			"legal.example.org", "alice@example.org", "ALICE@example.org"));
	}

	/// <summary>Any other server or service, a copy of a contact's genuine ID that doesn't validate, or a reference to another
	/// address, leaves the message under the address it came from.</summary>
	[TestMethod]
	public void Test_14_AcceptsQuickLoginReference_Otherwise_False()
	{
		Assert.IsFalse(AttachedIdRules.AcceptsQuickLoginReference("evil.example", true, "2c6f@legal.example.org",
			"legal.example.org", "alice@example.org", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.AcceptsQuickLoginReference("pubsub.example.org", true, "2c6f@legal.example.org",
			"legal.example.org", "alice@example.org", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.AcceptsQuickLoginReference("mallory@example.org", true, "2c6f@legal.example.org",
			"legal.example.org", "alice@example.org", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.AcceptsQuickLoginReference("legal.example.org", false, "2c6f@legal.example.org",
			"legal.example.org", "alice@example.org", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.AcceptsQuickLoginReference("legal.example.org", true, "2c6f@legal.example.org",
			"legal.example.org", "alice@example.org", "bob@example.org"));
		Assert.IsFalse(AttachedIdRules.AcceptsQuickLoginReference("legal.evil.example", true, "2c6f@legal.evil.example",
			"legal.evil.example", "alice@example.org", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.AcceptsQuickLoginReference("legal.example.org", true, "2c6f@legal.example.org",
			"legal.example.org", null, null));
	}
}
