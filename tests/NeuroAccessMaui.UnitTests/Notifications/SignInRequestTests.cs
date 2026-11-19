using System.Text;
using NeuroAccessMaui.UI.Pages.Signatures.SignIn;

namespace NeuroAccessMaui.UnitTests.Notifications;

/// <summary>Checks how a scanned website sign-in code is read, and how its signature request is recognised.</summary>
[TestClass, TestCategory("Unit")]
public sealed class SignInRequestTests
{
	/// <summary>Reads the URL-encoded address and the key of a code from a server with a domain.</summary>
	[TestMethod]
	public void Test_01_TryParse_DomainAddress()
	{
		Assert.IsTrue(SignInRequest.TryParse("lab.tagroot.io,8f3e1c0b-Ab_9", out SignInRequest? Request));

		Assert.IsNotNull(Request);
		Assert.AreEqual("lab.tagroot.io", Request.Address);
		Assert.AreEqual("8f3e1c0b-Ab_9", Request.Key);
		Assert.AreEqual("lab.tagroot.io", Request.Domain);
	}

	/// <summary>Decodes a full chat address, and shows the whole account, not only its domain, as who asks.</summary>
	[TestMethod]
	public void Test_02_TryParse_FullAddress()
	{
		Assert.IsTrue(SignInRequest.TryParse("gateway%40shop.example%2Fweb1,KEY", out SignInRequest? Request));

		Assert.IsNotNull(Request);
		Assert.AreEqual("gateway@shop.example/web1", Request.Address);
		Assert.AreEqual("shop.example", Request.Domain);
		Assert.AreEqual("gateway@shop.example", Request.ShownAddress);
	}

	/// <summary>Refuses codes without an address or a key, with spaces, control or invisible characters, a domain in another
	/// script, characters a chat address forbids, or a key that is not Base64 for URLs.</summary>
	[TestMethod]
	public void Test_03_TryParse_Invalid()
	{
		string?[] Invalid = [null, "", "   ", "no-comma", ",key", "lab.tagroot.io,", "lab tagroot.io,key", "lab.tagroot.io,ke y", "lab.tagroot.io,key\n",
			"bank.example\u202Eelpmaxe,key", "bank\u200B.example,key", "b\u0430nk.example,key", "bank..example,key", ".bank.example,key",
			"%40bank.example,key", "a%3Cb%40bank.example,key", "bank.example,key?x=1", "bank.example,a2V5==", "bank.example,ke+y/",
			"%C3%BCser%40shop.example,key"];

		foreach (string? Request in Invalid)
		{
			Assert.IsFalse(SignInRequest.TryParse(Request, out SignInRequest? Parsed), Request ?? "null");
			Assert.IsNull(Parsed);
		}
	}

	/// <summary>Recognises the signature request of a sign-in: its petition ID is its content in Base64 for URLs, without padding.</summary>
	[TestMethod]
	public void Test_04_IsSignInPetition_KeyMatchesContent()
	{
		byte[] Content = [0xfb, 0xff, 0x01, 0x02];

		Assert.IsTrue(SignInRequest.IsSignInPetition("-_8BAg", Content));
		Assert.IsFalse(SignInRequest.IsSignInPetition("-_8BAg==", Content), "The server never pads.");
		Assert.IsFalse(SignInRequest.IsSignInPetition("+/8BAg", Content), "The server uses the URL alphabet.");
	}

	/// <summary>Treats an ordinary signature request, with an ID of its own, as no sign-in.</summary>
	[TestMethod]
	public void Test_05_IsSignInPetition_OrdinaryRequest()
	{
		byte[] Content = Encoding.UTF8.GetBytes("Sign this contract");

		Assert.IsFalse(SignInRequest.IsSignInPetition("5d0c4c5e-6a9b-4d8e-9f5a-2b8d1c3e4f60", Content));
		Assert.IsFalse(SignInRequest.IsSignInPetition(null, Content));
		Assert.IsFalse(SignInRequest.IsSignInPetition("", []));
		Assert.IsFalse(SignInRequest.IsSignInPetition("AA", null));
	}

	/// <summary>Gets the domain of an address, with or without a user and a resource.</summary>
	[TestMethod]
	public void Test_06_DomainOf_Forms()
	{
		Assert.AreEqual("example.org", SignInRequest.DomainOf("example.org"));
		Assert.AreEqual("example.org", SignInRequest.DomainOf("user@example.org"));
		Assert.AreEqual("example.org", SignInRequest.DomainOf("user@example.org/resource"));
		Assert.AreEqual("example.org", SignInRequest.DomainOf(" example.org/resource "));
		Assert.AreEqual(string.Empty, SignInRequest.DomainOf(null));
	}

	/// <summary>Shows the domain as who asks when the code names no account.</summary>
	[TestMethod]
	public void Test_07_ShownAddress_Domain()
	{
		Assert.IsTrue(SignInRequest.TryParse("lab.tagroot.io,K", out SignInRequest? Request));

		Assert.IsNotNull(Request);
		Assert.AreEqual("lab.tagroot.io", Request.ShownAddress);
	}

	/// <summary>Accepts a sender on the code's domain when the code names a domain, and only the named account when it names one.</summary>
	[TestMethod]
	public void Test_08_IsFrom_DomainOrAccount()
	{
		Assert.IsTrue(SignInRequest.TryParse("lab.tagroot.io,K", out SignInRequest? Domain));
		Assert.IsNotNull(Domain);
		Assert.IsTrue(Domain.IsFrom("agent@lab.tagroot.io/x1"));
		Assert.IsTrue(Domain.IsFrom("Agent@LAB.tagroot.io"));
		Assert.IsFalse(Domain.IsFrom("agent@lab.tagroot.io.evil.example"));
		Assert.IsFalse(Domain.IsFrom("mallory@other.example"));
		Assert.IsFalse(Domain.IsFrom(null));

		Assert.IsTrue(SignInRequest.TryParse("gateway%40shop.example%2Fweb1,K", out SignInRequest? Account));
		Assert.IsNotNull(Account);
		Assert.IsTrue(Account.IsFrom("gateway@shop.example/other"));
		Assert.IsFalse(Account.IsFrom("mallory@shop.example/web1"));
	}
}
