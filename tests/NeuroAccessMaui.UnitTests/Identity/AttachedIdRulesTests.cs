using NeuroAccessMaui.UI.Pages.Identity;

namespace NeuroAccessMaui.UnitTests.Identity;

/// <summary>Checks when an ID that comes with a contact request is taken as the sender's, so the app may name them by it.</summary>
[TestClass, TestCategory("Unit")]
public sealed class AttachedIdRulesTests
{
	/// <summary>Requires valid signatures and a matching bare sender address.</summary>
	/// <param name="SignaturesValid">If the ID's signatures were checked and found valid.</param>
	/// <param name="IdentityAddress">The chat address in the ID, if any.</param>
	/// <param name="SenderAddress">The address the message came from.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(true, "alice@example.org", "mallory@evil.example", false)]
	[DataRow(true, "alice@example.org", "alice@example.org.evil.example", false)]
	[DataRow(true, "alice@example.org", "alice@example.org", true)]
	[DataRow(true, "Alice@Example.org", "alice@example.org/phone", true)]
	[DataRow(true, null, "alice@example.org", false)]
	[DataRow(true, " ", "alice@example.org", false)]
	[DataRow(true, "alice@example.org", null, false)]
	[DataRow(false, "alice@example.org", "alice@example.org", false)]
	public void Test_01_IsChecked(bool SignaturesValid, string? IdentityAddress, string? SenderAddress, bool Expected)
	{
		Assert.AreEqual(Expected, AttachedIdRules.IsChecked(SignaturesValid, IdentityAddress, SenderAddress));
	}

	/// <summary>Takes a stored ID as a contact's only when its address is the contact's.</summary>
	[TestMethod]
	public void Test_05_IsOwnedBy()
	{
		Assert.IsTrue(AttachedIdRules.IsOwnedBy("bob@example.org", " BOB@example.org "));
		Assert.IsFalse(AttachedIdRules.IsOwnedBy("bob@example.org", "eve@example.org"));
		Assert.IsFalse(AttachedIdRules.IsOwnedBy("/res", "/res"));
	}

	/// <summary>Validates the issuer against the identity and address domains.</summary>
	/// <param name="IdentityId">The ID's number.</param>
	/// <param name="Provider">The provider named in the ID, which signed it.</param>
	/// <param name="IdentityAddress">The chat address in the ID, if any.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow("2c6f@legal.example.org", "legal.example.org", "alice@example.org", true)]
	[DataRow("2c6f@LEGAL.example.org", "legal.EXAMPLE.org", "Alice@Example.ORG", true)]
	[DataRow("2c6f@legal.example.org", "legal.example.org", null, true)]
	[DataRow("2c6f@legal.lab.example.org", "legal.lab.example.org", "elin@lab.example.org", true)]
	[DataRow("2c6f@legal.bank.example", "legal.evil.example", "mallory@evil.example", false)]
	[DataRow("2c6f@legal.evil.example", "legal.evil.example", "alice@bank.example", false)]
	[DataRow("2c6f@legal.notevil.example", "legal.notevil.example", "mallory@evil.example", false)]
	[DataRow("2c6f@legal.example.org", null, "alice@example.org", false)]
	[DataRow("2c6f", "legal.example.org", "alice@example.org", false)]
	[DataRow("a@b@legal.example.org", "legal.example.org", "alice@example.org", false)]
	[DataRow("2c6f@legal.example.org", "legal.example.org", "example.org", false)]
	[DataRow("g@evil.example/x.example.org", "evil.example/x.example.org", "alice@example.org", false)]
	[DataRow("g@legal.example.org/x", "legal.example.org/x", "alice@example.org", false)]
	[DataRow("g@legal.example.org", "legal.example.org", "alice@example.org/phone", false)]
	[DataRow("g@legal.example.org:5222", "legal.example.org:5222", "alice@example.org", false)]
	[DataRow("g@legal..example.org", "legal..example.org", "alice@.example.org", false)]
	[DataRow("g@legal.example.org ", "legal.example.org ", "alice@example.org", false)]
	[DataRow("g h@legal.example.org", "legal.example.org", "alice@example.org", false)]
	[DataRow("g@legal.x.example.org", "legal.x.example.org", "alice@example.org", false)]
	[DataRow("g@x.example.org", "x.example.org", "alice@example.org", false)]
	[DataRow("g@legal.example.org", "legal.example.org", "alice@sub.example.org", false)]
	public void Test_06_IsIssuedBy(string? IdentityId, string? Provider, string? IdentityAddress, bool Expected)
	{
		Assert.AreEqual(Expected, AttachedIdRules.IsIssuedBy(IdentityId, Provider, IdentityAddress));
	}

	/// <summary>Takes an ID as genuine only when it validated and holds together with its provider.</summary>
	[TestMethod]
	public void Test_08_IsGenuine()
	{
		Assert.IsTrue(AttachedIdRules.IsGenuine(true, "2c6f@legal.example.org", "legal.example.org", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.IsGenuine(false, "2c6f@legal.example.org", "legal.example.org", "alice@example.org"));
		Assert.IsFalse(AttachedIdRules.IsGenuine(true, "2c6f@legal.bank.example", "legal.evil.example", "alice@bank.example"));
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
