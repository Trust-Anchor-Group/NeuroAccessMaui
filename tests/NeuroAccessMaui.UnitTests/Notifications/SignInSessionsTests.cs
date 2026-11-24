using NeuroAccessMaui.UI.Pages.Signatures.SignIn;

namespace NeuroAccessMaui.UnitTests.Notifications;

/// <summary>Checks which signature request opens in place of the page that waits for a website's sign-in, which opens as any
/// other request, and which waits quietly under Needs you because the user cancelled its sign-in or it has opened already.</summary>
[TestClass, TestCategory("Unit")]
public sealed class SignInSessionsTests
{
	private static readonly DateTime now = new(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);
	private static readonly byte[] content = [0xfb, 0xff, 0x01, 0x02];
	private const string key = "-_8BAg";

	/// <summary>The website's request, with the code's key as petition ID and the key's bytes as content, opens in place of the
	/// waiting page, whoever sends it: the website's gateway account can live on another domain than the code names.</summary>
	[TestMethod]
	public void Test_01_Route_HandsOverTheWebsitesRequest()
	{
		SignInSessions Sessions = new();
		StartedSignIn Started = Sessions.Start(Parse("lab.tagroot.io," + key), now);

		Assert.AreEqual(SignInPetitionRoute.HandOver, Sessions.Route(key, content, now.AddSeconds(2), out StartedSignIn? SignIn));
		Assert.AreSame(Started, SignIn);
		Assert.AreEqual(StartedSignInState.Opened, Started.State);
	}

	/// <summary>A request with another key, no key, or the key with other content opens as any other request, and leaves the
	/// sign-in waiting for the website's own request.</summary>
	[TestMethod]
	public void Test_02_Route_OtherRequestsAreOrdinary()
	{
		SignInSessions Sessions = new();
		StartedSignIn Started = Sessions.Start(Parse("lab.tagroot.io," + key), now);

		Assert.AreEqual(SignInPetitionRoute.Ordinary, Sessions.Route("AQID", [0x01, 0x02, 0x03], now, out StartedSignIn? SignIn));
		Assert.IsNull(SignIn);
		Assert.AreEqual(SignInPetitionRoute.Ordinary, Sessions.Route(key, [0x01, 0x02, 0x03], now, out _), "The key with other content.");
		Assert.AreEqual(SignInPetitionRoute.Ordinary, Sessions.Route(null, content, now, out _));
		Assert.AreEqual(SignInPetitionRoute.Ordinary, Sessions.Route(key, null, now, out _));
		Assert.AreEqual(StartedSignInState.Waiting, Started.State);

		Assert.AreEqual(SignInPetitionRoute.HandOver, Sessions.Route(key, content, now, out _));
	}

	/// <summary>A request that has the form of a sign-in but belongs to no started sign-in opens as any other request.</summary>
	[TestMethod]
	public void Test_03_Route_NoSignInStarted()
	{
		SignInSessions Sessions = new();

		Assert.IsTrue(SignInRequest.IsSignInPetition(key, content));
		Assert.AreEqual(SignInPetitionRoute.Ordinary, Sessions.Route(key, content, now, out StartedSignIn? SignIn));
		Assert.IsNull(SignIn);
	}

	/// <summary>After the user cancelled, the website's late request does not pop up; it waits under Needs you.</summary>
	[TestMethod]
	public void Test_04_Route_AfterCancel_Quiet()
	{
		SignInSessions Sessions = new();
		StartedSignIn Started = Sessions.Start(Parse("lab.tagroot.io," + key), now);

		Assert.IsTrue(Sessions.Cancel(Started, now.AddSeconds(1)));
		Assert.AreEqual(SignInPetitionRoute.Quiet, Sessions.Route(key, content, now.AddSeconds(40), out StartedSignIn? SignIn));
		Assert.AreSame(Started, SignIn);
	}

	/// <summary>A repeat of a request that has opened already does not open a second page.</summary>
	[TestMethod]
	public void Test_05_Route_RepeatAfterOpened_Quiet()
	{
		SignInSessions Sessions = new();
		Sessions.Start(Parse("lab.tagroot.io," + key), now);

		Assert.AreEqual(SignInPetitionRoute.HandOver, Sessions.Route(key, content, now, out _));
		Assert.AreEqual(SignInPetitionRoute.Quiet, Sessions.Route(key, content, now.AddSeconds(3), out _));
	}

	/// <summary>When another request took the waiting page's place, the website's request still opens, as any other request,
	/// and a repeat of it does not.</summary>
	[TestMethod]
	public void Test_06_Route_AfterRelease_OpensOnce()
	{
		SignInSessions Sessions = new();
		StartedSignIn Started = Sessions.Start(Parse("lab.tagroot.io," + key), now);

		Assert.IsTrue(Sessions.Release(Started, now.AddSeconds(1)));
		Assert.AreEqual(SignInPetitionRoute.Ordinary, Sessions.Route(key, content, now.AddSeconds(2), out StartedSignIn? SignIn));
		Assert.IsNull(SignIn);
		Assert.AreEqual(SignInPetitionRoute.Quiet, Sessions.Route(key, content, now.AddSeconds(3), out _));
	}

	/// <summary>Cancelling or releasing changes only a sign-in that still waits: a cancel after the request opened, or after it
	/// was released, does not stop the request from being shown.</summary>
	[TestMethod]
	public void Test_07_CancelOrRelease_OnlyWhileWaiting()
	{
		SignInSessions Sessions = new();
		StartedSignIn Opened = Sessions.Start(Parse("lab.tagroot.io," + key), now);
		Sessions.Route(key, content, now, out _);

		Assert.IsFalse(Sessions.Cancel(Opened, now));
		Assert.IsFalse(Sessions.Release(Opened, now));
		Assert.AreEqual(StartedSignInState.Opened, Opened.State);

		StartedSignIn Released = Sessions.Start(Parse("bank.example,AQID"), now);
		Assert.IsTrue(Sessions.Release(Released, now));
		Assert.IsFalse(Sessions.Cancel(Released, now));
		Assert.AreEqual(StartedSignInState.Released, Released.State);
	}

	/// <summary>Starting the same code again while it waits keeps the same sign-in; after a cancel, scanning it again starts a
	/// new one that waits.</summary>
	[TestMethod]
	public void Test_08_Start_SameCode()
	{
		SignInSessions Sessions = new();
		StartedSignIn First = Sessions.Start(Parse("lab.tagroot.io," + key), now);

		Assert.AreSame(First, Sessions.Start(Parse("lab.tagroot.io," + key), now.AddSeconds(5)));

		Sessions.Cancel(First, now.AddSeconds(6));
		StartedSignIn Second = Sessions.Start(Parse("lab.tagroot.io," + key), now.AddSeconds(7));

		Assert.AreNotSame(First, Second);
		Assert.AreEqual(SignInPetitionRoute.HandOver, Sessions.Route(key, content, now.AddSeconds(8), out StartedSignIn? SignIn));
		Assert.AreSame(Second, SignIn);
	}

	/// <summary>A sign-in is forgotten once it has not changed for <see cref="SignInSessions.Memory"/>, so a request that
	/// comes later opens as any other.</summary>
	[TestMethod]
	public void Test_09_Route_Forgotten()
	{
		SignInSessions Sessions = new();
		StartedSignIn Started = Sessions.Start(Parse("lab.tagroot.io," + key), now);
		Sessions.Cancel(Started, now);

		Assert.AreEqual(SignInPetitionRoute.Quiet, Sessions.Route(key, content, now + SignInSessions.Memory - TimeSpan.FromSeconds(1), out _));
		Assert.AreEqual(SignInPetitionRoute.Ordinary, Sessions.Route(key, content, now + SignInSessions.Memory, out _));
	}

	/// <summary>A request the phone gets long after the user cancelled, for example after being offline, still does not pop
	/// up: a cancelled sign-in is kept for an hour, not only the five minutes the server keeps its code.</summary>
	[TestMethod]
	public void Test_10_Route_CancelledStaysQuietWhileOffline()
	{
		SignInSessions Sessions = new();
		StartedSignIn Started = Sessions.Start(Parse("lab.tagroot.io," + key), now);
		Sessions.Cancel(Started, now.AddSeconds(5));

		Assert.IsTrue(SignInSessions.Memory >= TimeSpan.FromHours(1));
		Assert.AreEqual(SignInPetitionRoute.Quiet, Sessions.Route(key, content, now.AddMinutes(30), out _));
		Assert.AreEqual(SignInPetitionRoute.Quiet, Sessions.Route(key, content, now.AddMinutes(59), out _));
	}

	/// <summary>At most <see cref="SignInSessions.MaxKept"/> sign-ins are kept: when there are too many, the one that no longer
	/// waits and changed longest ago is forgotten, and one that still waits is kept.</summary>
	[TestMethod]
	public void Test_11_Start_KeepsAtMostMaxKept()
	{
		SignInSessions Sessions = new();
		byte[] WaitingContent = [0xff, 0xff, 0xff];
		Sessions.Start(Parse("lab.tagroot.io," + KeyOf(WaitingContent)), now);

		for (int i = 0; i < SignInSessions.MaxKept; i++)
		{
			StartedSignIn SignIn = Sessions.Start(Parse("lab.tagroot.io," + KeyOf([(byte)i, 0x01])), now.AddSeconds(i + 1));
			Sessions.Cancel(SignIn, now.AddSeconds(i + 1));
		}

		DateTime Later = now.AddSeconds(SignInSessions.MaxKept + 10);

		Assert.AreEqual(SignInPetitionRoute.Ordinary, Sessions.Route(KeyOf([0x00, 0x01]), [0x00, 0x01], Later, out _),
			"The oldest cancelled sign-in made room.");
		Assert.AreEqual(SignInPetitionRoute.Quiet, Sessions.Route(KeyOf([0x01, 0x01]), [0x01, 0x01], Later, out _));
		Assert.AreEqual(SignInPetitionRoute.HandOver, Sessions.Route(KeyOf(WaitingContent), WaitingContent, Later, out _),
			"A sign-in that still waits is kept, even the oldest.");
	}

	private static string KeyOf(byte[] Content)
	{
		return Convert.ToBase64String(Content).TrimEnd('=').Replace('+', '-').Replace('/', '_');
	}

	private static SignInRequest Parse(string Code)
	{
		Assert.IsTrue(SignInRequest.TryParse(Code, out SignInRequest? Request), Code);
		Assert.IsNotNull(Request);
		return Request;
	}
}
