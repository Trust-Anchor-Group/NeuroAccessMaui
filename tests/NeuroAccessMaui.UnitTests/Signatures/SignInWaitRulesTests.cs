using NeuroAccessMaui.UI.Pages.Signatures.SignIn;

namespace NeuroAccessMaui.UnitTests.Signatures;

/// <summary>Checks what the page that waits for a website's sign-in request does: which request takes its place, when it
/// closes as it shows again, and when Close and Back wait for the request that is taking its place, so the user is never left
/// on it.</summary>
[TestClass, TestCategory("Unit")]
public sealed class SignInWaitRulesTests
{
	private static readonly DateTime now = new(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);
	private static readonly byte[] content = [0xfb, 0xff, 0x01, 0x02];
	private const string key = "-_8BAg";

	/// <summary>The website's own request takes the waiting page's place, and so does any other request once the sign-in has
	/// been sent; a request of another sign-in does not.</summary>
	[TestMethod]
	public void Test_01_YieldsTo_OwnOrOther()
	{
		SignInSessions Sessions = new();
		StartedSignIn Own = Sessions.Start(Parse("lab.tagroot.io," + key), now);
		StartedSignIn Other = Sessions.Start(Parse("bank.example,AQID"), now);

		Assert.IsTrue(SignInWaitRules.YieldsTo(false, false, Own, Own));
		Assert.IsTrue(SignInWaitRules.YieldsTo(false, false, Own, null));
		Assert.IsFalse(SignInWaitRules.YieldsTo(false, false, Own, Other));
	}

	/// <summary>Before the sign-in has been sent, as while the app still connects, no request takes the page's place: it opens
	/// over the page, which goes on with the sign-in.</summary>
	[TestMethod]
	public void Test_02_YieldsTo_NothingSentYet()
	{
		Assert.IsFalse(SignInWaitRules.YieldsTo(false, false, null, null));
	}

	/// <summary>A page that is done, or that waits for nothing because the code can't be read or an approved ID is needed,
	/// stays.</summary>
	[TestMethod]
	public void Test_03_YieldsTo_DoneOrWaitingForNothing()
	{
		SignInSessions Sessions = new();
		StartedSignIn Own = Sessions.Start(Parse("lab.tagroot.io," + key), now);

		Assert.IsFalse(SignInWaitRules.YieldsTo(true, false, Own, Own));
		Assert.IsFalse(SignInWaitRules.YieldsTo(false, true, Own, null));
	}

	/// <summary>The page closes when it shows again once it is done, or its sign-in has opened, been released or been
	/// cancelled; it stays while its sign-in still waits, or before anything was sent.</summary>
	[TestMethod]
	public void Test_04_ClosesWhenShown()
	{
		SignInSessions Sessions = new();

		StartedSignIn Waiting = Sessions.Start(Parse("lab.tagroot.io," + key), now);
		Assert.IsFalse(SignInWaitRules.ClosesWhenShown(false, Waiting));
		Assert.IsFalse(SignInWaitRules.ClosesWhenShown(false, null));
		Assert.IsTrue(SignInWaitRules.ClosesWhenShown(true, Waiting), "Handed over or closed.");

		Sessions.Route(key, content, now, out _);
		Assert.IsTrue(SignInWaitRules.ClosesWhenShown(false, Waiting), "Its request opened over another page.");

		StartedSignIn Released = Sessions.Start(Parse("bank.example,AQID"), now);
		Sessions.Release(Released, now);
		Assert.IsTrue(SignInWaitRules.ClosesWhenShown(false, Released));

		StartedSignIn Cancelled = Sessions.Start(Parse("shop.example,AQIDBA"), now);
		Sessions.Cancel(Cancelled, now);
		Assert.IsTrue(SignInWaitRules.ClosesWhenShown(false, Cancelled));
	}

	/// <summary>Close and Back wait only between the hand-over and the request opening over the page; once the page shows
	/// again, they close it, so it can never get stuck.</summary>
	[TestMethod]
	public void Test_05_IgnoresClose()
	{
		Assert.IsTrue(SignInWaitRules.IgnoresClose(true, false));
		Assert.IsFalse(SignInWaitRules.IgnoresClose(true, true));
		Assert.IsFalse(SignInWaitRules.IgnoresClose(false, false));
	}

	private static SignInRequest Parse(string Code)
	{
		Assert.IsTrue(SignInRequest.TryParse(Code, out SignInRequest? Request), Code);
		Assert.IsNotNull(Request);
		return Request;
	}
}
