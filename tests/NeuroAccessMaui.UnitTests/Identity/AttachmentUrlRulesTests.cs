using NeuroAccessMaui.UI.Pages.Identity;

namespace NeuroAccessMaui.UnitTests.Identity;

/// <summary>Checks where the app may download a file attached to an ID or a contract: only from the provider's own server, at
/// the address the server gives that file.</summary>
[TestClass, TestCategory("Unit")]
public sealed class AttachmentUrlRulesTests
{
	private const string provider = "legal.example.org";
	private const string fileId = "6f1d2c3b-1111@legal.example.org";

	/// <summary>The address the server gives a file of an ID passes, also with a port, a percent-encoded at sign, or the
	/// provider's own address as host. The user's own ID's files are on its own provider's server, so they pass too.</summary>
	[TestMethod]
	public void Test_01_IsAtIdProvider_ServerAddress_True()
	{
		Assert.IsTrue(AttachmentUrlRules.IsAtIdProvider("https://example.org/Attachments/" + fileId, fileId, provider));
		Assert.IsTrue(AttachmentUrlRules.IsAtIdProvider("https://Example.org:8088/Attachments/" + fileId, fileId, provider));
		Assert.IsTrue(AttachmentUrlRules.IsAtIdProvider("https://example.org/Attachments/6f1d2c3b-1111%40legal.example.org", fileId,
			provider));
		Assert.IsTrue(AttachmentUrlRules.IsAtIdProvider("https://legal.example.org/Attachments/" + fileId, fileId, provider));
	}

	/// <summary>An address on any other server is never used, however it looks.</summary>
	[TestMethod]
	public void Test_02_IsAtIdProvider_OtherServer_False()
	{
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("https://evil.example/Attachments/" + fileId, fileId, provider));
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("https://example.org.evil.example/Attachments/" + fileId, fileId, provider));
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("https://example.org@evil.example/Attachments/" + fileId, fileId, provider));
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("https://sub.example.org/Attachments/" + fileId, fileId, provider));
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("https://203.0.113.5/Attachments/" + fileId, fileId, provider));
	}

	/// <summary>Only https, and only exactly the file's own path, without a query or fragment.</summary>
	[TestMethod]
	public void Test_03_IsAtIdProvider_OtherPath_False()
	{
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("http://example.org/Attachments/" + fileId, fileId, provider));
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("https://example.org/Attachments/other@legal.example.org", fileId, provider));
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("https://example.org/Other/" + fileId, fileId, provider));
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("https://example.org/Attachments/x/../" + fileId + "/more", fileId, provider));
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("https://example.org/Attachments/" + fileId + "?s=1", fileId, provider));
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("https://example.org/Attachments/" + fileId + "#x", fileId, provider));
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("/Attachments/" + fileId, fileId, provider));
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider(null, fileId, provider));
	}

	/// <summary>A file of an ID must be numbered in the ID's provider's address, and the provider must be a provider.</summary>
	[TestMethod]
	public void Test_04_IsAtIdProvider_OtherProvider_False()
	{
		const string OtherFile = "6f1d2c3b-1111@legal.evil.example";

		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("https://example.org/Attachments/" + OtherFile, OtherFile, provider));
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("https://example.org/Attachments/" + fileId, fileId, "example.org"));
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("https://example.org/Attachments/" + fileId, fileId, null));
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("https://example.org/Attachments/" + fileId, null, provider));
	}

	/// <summary>A contract's file must be at its provider's server too, at its own path.</summary>
	[TestMethod]
	public void Test_05_IsAtContractProvider()
	{
		const string ContractFile = "77aa@legal.other.example";

		Assert.IsTrue(AttachmentUrlRules.IsAtContractProvider("https://example.org/Attachments/" + ContractFile, ContractFile, provider));
		Assert.IsFalse(AttachmentUrlRules.IsAtContractProvider("https://evil.example/Attachments/" + ContractFile, ContractFile, provider));
		Assert.IsFalse(AttachmentUrlRules.IsAtContractProvider("https://example.org/Attachments/" + ContractFile, ContractFile, null));
	}

	/// <summary>A genuine ID from another provider has its file at its own provider's server, and that file may be
	/// downloaded, as in today's app; the user's own provider's IDs pass the same way.</summary>
	[TestMethod]
	public void Test_06_IsAtIdProvider_OtherProviderOwnServer_True()
	{
		const string OtherProvider = "legal.other.example";
		const string OtherFile = "x@legal.other.example";

		Assert.IsTrue(AttachmentUrlRules.IsAtIdProvider("https://other.example/Attachments/" + OtherFile, OtherFile, OtherProvider));
		Assert.IsTrue(AttachmentUrlRules.IsAtIdProvider("https://example.org/Attachments/" + fileId, fileId, provider));
	}

	/// <summary>A file of an ID from another provider is still refused from a wrong host, over http, or at a wrong
	/// path.</summary>
	[TestMethod]
	public void Test_07_IsAtIdProvider_OtherProvider_WrongPlace_False()
	{
		const string OtherProvider = "legal.other.example";
		const string OtherFile = "x@legal.other.example";

		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("https://evil.example/Attachments/" + OtherFile, OtherFile, OtherProvider),
			"Wrong host.");
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("https://example.org/Attachments/" + OtherFile, OtherFile, OtherProvider),
			"Another provider's server.");
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("http://other.example/Attachments/" + OtherFile, OtherFile, OtherProvider),
			"Not https.");
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("https://other.example/Files/" + OtherFile, OtherFile, OtherProvider),
			"Wrong path.");
		Assert.IsFalse(AttachmentUrlRules.IsAtIdProvider("https://other.example/Attachments/y@legal.other.example", OtherFile,
			OtherProvider), "Another file's path.");
	}

	/// <summary>A contract's file from another provider may be downloaded from that provider's server, and nowhere else.</summary>
	[TestMethod]
	public void Test_08_IsAtContractProvider_OtherProvider()
	{
		const string OtherProvider = "legal.other.example";
		const string ContractFile = "77aa@legal.third.example";

		Assert.IsTrue(AttachmentUrlRules.IsAtContractProvider("https://other.example/Attachments/" + ContractFile, ContractFile,
			OtherProvider));
		Assert.IsFalse(AttachmentUrlRules.IsAtContractProvider("https://evil.example/Attachments/" + ContractFile, ContractFile,
			OtherProvider));
		Assert.IsFalse(AttachmentUrlRules.IsAtContractProvider("http://other.example/Attachments/" + ContractFile, ContractFile,
			OtherProvider));
		Assert.IsFalse(AttachmentUrlRules.IsAtContractProvider("https://other.example/Attachments/x/" + ContractFile, ContractFile,
			OtherProvider));
	}
}
