using NeuroAccessMaui.UI.Pages.Signatures.SignIn;

namespace NeuroAccessMaui.UnitTests.Notifications;

/// <summary>Checks when a signature petition is shown as a website sign-in: only when it completes a sign-in the user started.</summary>
[TestClass, TestCategory("Unit")]
public sealed class SignInSessionsTests
{
	private static readonly DateTime now = new(2026, 11, 19, 12, 0, 0, DateTimeKind.Utc);
	private static readonly byte[] content = [0xfb, 0xff, 0x01, 0x02];
	private const string key = "-_8BAg";

	/// <summary>Finds a sign-in the user started when the petition has its key and comes from an account on the code's domain.</summary>
	[TestMethod]
	public void Test_01_Find_StartedSignIn()
	{
		SignInSessions Sessions = new();
		SignInRequest Request = Parse("lab.tagroot.io," + key);

		Sessions.Start(Request, now);

		SignInRequest? Found = Sessions.Find(key, content, "agent@lab.tagroot.io/gw", now.AddSeconds(5));
		Assert.IsNotNull(Found);
		Assert.AreEqual("lab.tagroot.io", Found.ShownAddress);
	}

	/// <summary>A forged petition whose ID equals its content's key is no sign-in when the user started none.</summary>
	[TestMethod]
	public void Test_02_Find_ForgedPetition_NoSignInStarted()
	{
		SignInSessions Sessions = new();

		Assert.IsTrue(SignInRequest.IsSignInPetition(key, content), "The forged petition has the form of a sign-in.");
		Assert.IsNull(Sessions.Find(key, content, "mallory@lab.tagroot.io", now));
	}

	/// <summary>A petition with the right key from another domain is no sign-in, whatever its sender's ID claims as its domain.</summary>
	[TestMethod]
	public void Test_03_Find_SenderFromAnotherDomain()
	{
		SignInSessions Sessions = new();
		Sessions.Start(Parse("bank.example," + key), now);

		Assert.IsNull(Sessions.Find(key, content, "mallory@evil.example/x", now));
		Assert.IsNull(Sessions.Find(key, content, "mallory@bank.example.evil.example", now));
	}

	/// <summary>A code that names an account shows the whole account, and only that account completes the sign-in.</summary>
	[TestMethod]
	public void Test_04_Find_AccountCode()
	{
		SignInSessions Sessions = new();
		Sessions.Start(Parse("gateway%40shop.example%2Fweb1," + key), now);

		Assert.IsNull(Sessions.Find(key, content, "mallory@shop.example/web1", now));

		SignInRequest? Found = Sessions.Find(key, content, "gateway@shop.example/web2", now);
		Assert.IsNotNull(Found);
		Assert.AreEqual("gateway@shop.example", Found.ShownAddress);
	}

	/// <summary>A petition whose ID is not the key of its content is no sign-in, even with a started key.</summary>
	[TestMethod]
	public void Test_05_Find_ContentNotTheKey()
	{
		SignInSessions Sessions = new();
		Sessions.Start(Parse("lab.tagroot.io," + key), now);

		Assert.IsNull(Sessions.Find(key, [0x01, 0x02, 0x03], "agent@lab.tagroot.io", now));
		Assert.IsNull(Sessions.Find(null, content, "agent@lab.tagroot.io", now));
	}

	/// <summary>A sign-in is forgotten five minutes after it started, and when it is forgotten on purpose.</summary>
	[TestMethod]
	public void Test_06_Find_ExpiredOrForgotten()
	{
		SignInSessions Sessions = new();
		Sessions.Start(Parse("lab.tagroot.io," + key), now);

		Assert.IsNotNull(Sessions.Find(key, content, "agent@lab.tagroot.io", now.AddMinutes(4)));
		Assert.IsNull(Sessions.Find(key, content, "agent@lab.tagroot.io", now.AddMinutes(5)));

		Sessions.Start(Parse("lab.tagroot.io," + key), now);
		Sessions.Forget(key);
		Assert.IsNull(Sessions.Find(key, content, "agent@lab.tagroot.io", now));
	}

	private static SignInRequest Parse(string Code)
	{
		Assert.IsTrue(SignInRequest.TryParse(Code, out SignInRequest? Request), Code);
		Assert.IsNotNull(Request);
		return Request;
	}
}
