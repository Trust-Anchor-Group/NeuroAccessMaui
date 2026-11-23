using NeuroAccessMaui.UI.Pages.Signatures.SignIn;

namespace NeuroAccessMaui.UnitTests.Notifications;

/// <summary>Checks when a signature petition completes a website sign-in: only when it completes a sign-in the user has just
/// confirmed. Every other petition is shown as an ordinary signature request.</summary>
[TestClass, TestCategory("Unit")]
public sealed class SignInSessionsTests
{
	private static readonly DateTime now = new(2026, 11, 19, 12, 0, 0, DateTimeKind.Utc);
	private static readonly byte[] content = [0xfb, 0xff, 0x01, 0x02];
	private const string key = "-_8BAg";
	private const string legalId = "2f81c6a0-1b2c@legal.id.tagroot.io";

	/// <summary>Takes a confirmed sign-in when the petition has its key and comes from an account on the code's domain.</summary>
	[TestMethod]
	public void Test_01_Take_ConfirmedSignIn()
	{
		SignInSessions Sessions = new();
		SignInRequest Request = Parse("lab.tagroot.io," + key);

		Sessions.Confirm(Request, legalId, now);

		ConfirmedSignIn? Found = Sessions.Take(key, content, "agent@lab.tagroot.io/gw", legalId, true, now.AddSeconds(5));
		Assert.IsNotNull(Found);
		Assert.AreEqual("lab.tagroot.io", Found.Request.ShownAddress);
	}

	/// <summary>A forged petition whose ID equals its content's key completes nothing when the user confirmed no sign-in.</summary>
	[TestMethod]
	public void Test_02_Take_ForgedPetition_NoSignInConfirmed()
	{
		SignInSessions Sessions = new();

		Assert.IsTrue(SignInRequest.IsSignInPetition(key, content), "The forged petition has the form of a sign-in.");
		Assert.IsNull(Sessions.Take(key, content, "mallory@lab.tagroot.io", legalId, true, now));
	}

	/// <summary>A petition with the right key from another domain completes nothing, whatever its sender's ID claims as its
	/// domain.</summary>
	[TestMethod]
	public void Test_03_Take_SenderFromAnotherDomain()
	{
		SignInSessions Sessions = new();
		Sessions.Confirm(Parse("bank.example," + key), legalId, now);

		Assert.IsNull(Sessions.Take(key, content, "mallory@evil.example/x", legalId, true, now));
		Assert.IsNull(Sessions.Take(key, content, "mallory@bank.example.evil.example", legalId, true, now));
	}

	/// <summary>A code that names an account shows the whole account, and only that account completes the sign-in.</summary>
	[TestMethod]
	public void Test_04_Take_AccountCode()
	{
		SignInSessions Sessions = new();
		Sessions.Confirm(Parse("gateway%40shop.example%2Fweb1," + key), legalId, now);

		Assert.IsNull(Sessions.Take(key, content, "mallory@shop.example/web1", legalId, true, now));

		ConfirmedSignIn? Found = Sessions.Take(key, content, "gateway@shop.example/web2", legalId, true, now);
		Assert.IsNotNull(Found);
		Assert.AreEqual("gateway@shop.example", Found.Request.ShownAddress);
	}

	/// <summary>A petition whose ID is not the key of its content completes nothing, even with a confirmed key.</summary>
	[TestMethod]
	public void Test_05_Take_ContentNotTheKey()
	{
		SignInSessions Sessions = new();
		Sessions.Confirm(Parse("lab.tagroot.io," + key), legalId, now);

		Assert.IsNull(Sessions.Take(key, [0x01, 0x02, 0x03], "agent@lab.tagroot.io", legalId, true, now));
		Assert.IsNull(Sessions.Take(null, content, "agent@lab.tagroot.io", legalId, true, now));
	}

	/// <summary>A confirmed sign-in is dropped once its short window has passed, and when it is forgotten on purpose.</summary>
	[TestMethod]
	public void Test_06_Take_ExpiredOrForgotten()
	{
		SignInSessions Sessions = new();
		Sessions.Confirm(Parse("lab.tagroot.io," + key), legalId, now);

		Assert.IsNull(Sessions.Take(key, content, "agent@lab.tagroot.io", legalId, true, now + SignInBinding.Window));

		ConfirmedSignIn SignIn = Sessions.Confirm(Parse("lab.tagroot.io," + key), legalId, now);
		Sessions.Forget(SignIn);
		Assert.IsNull(Sessions.Take(key, content, "agent@lab.tagroot.io", legalId, true, now));
	}

	private static SignInRequest Parse(string Code)
	{
		Assert.IsTrue(SignInRequest.TryParse(Code, out SignInRequest? Request), Code);
		Assert.IsNotNull(Request);
		return Request;
	}
}
