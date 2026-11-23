using NeuroAccessMaui.UI.Pages.Signatures.SignIn;

namespace NeuroAccessMaui.UnitTests.Signatures;

/// <summary>Checks when a website's signature request is signed without a second screen: only when it completes the sign-in the
/// user has just confirmed with the PIN, within the time window, and only once.</summary>
[TestClass, TestCategory("Unit")]
public sealed class SignInBindingTests
{
	private static readonly DateTime confirmed = new(2026, 11, 23, 12, 0, 0, DateTimeKind.Utc);
	private static readonly byte[] content = [0xfb, 0xff, 0x01, 0x02];
	private static readonly byte[] otherContent = [0x01, 0x02, 0x03];
	private const string key = "-_8BAg";
	private const string otherKey = "AQID";
	private const string legalId = "2f81c6a0-1b2c@legal.id.tagroot.io";
	private const string sender = "agent@lab.tagroot.io/gw";

	/// <summary>A request with the code's key, the key's bytes, a sender on the code's domain and the user's ID, arriving
	/// seconds after the confirmation, completes the sign-in.</summary>
	[TestMethod]
	public void Test_01_Check_Match()
	{
		ConfirmedSignIn SignIn = Confirmed("lab.tagroot.io," + key);

		Assert.AreEqual(SignInBindingResult.Bound,
			SignInBinding.Check(SignIn, key, content, sender, legalId, true, confirmed.AddSeconds(2)));
		Assert.AreEqual(SignInBindingResult.Bound,
			SignInBinding.Check(SignIn, key, content, sender, legalId.ToUpperInvariant(), true, confirmed.AddSeconds(2)),
			"The ID compares without case, as IDs do.");
	}

	/// <summary>A request of another sign-in, with its own key and that key's bytes, does not complete this one, also when it
	/// comes from the same website.</summary>
	[TestMethod]
	public void Test_02_Check_WrongSession()
	{
		ConfirmedSignIn SignIn = Confirmed("lab.tagroot.io," + key);

		Assert.IsTrue(SignInRequest.IsSignInPetition(otherKey, otherContent), "The other request has the form of a sign-in.");
		Assert.AreEqual(SignInBindingResult.OtherSession,
			SignInBinding.Check(SignIn, otherKey, otherContent, sender, legalId, true, confirmed.AddSeconds(2)));
		Assert.AreEqual(SignInBindingResult.OtherSession,
			SignInBinding.Check(SignIn, null, content, sender, legalId, true, confirmed.AddSeconds(2)));
	}

	/// <summary>A request with the right key from another domain, from a domain that only ends like it, or from another
	/// account than the one the code names, does not complete the sign-in.</summary>
	[TestMethod]
	public void Test_03_Check_WrongSenderOrDomain()
	{
		ConfirmedSignIn SignIn = Confirmed("bank.example," + key);

		Assert.AreEqual(SignInBindingResult.OtherSender,
			SignInBinding.Check(SignIn, key, content, "mallory@evil.example/x", legalId, true, confirmed.AddSeconds(2)));
		Assert.AreEqual(SignInBindingResult.OtherSender,
			SignInBinding.Check(SignIn, key, content, "mallory@bank.example.evil.example", legalId, true, confirmed.AddSeconds(2)));
		Assert.AreEqual(SignInBindingResult.OtherSender,
			SignInBinding.Check(SignIn, key, content, null, legalId, true, confirmed.AddSeconds(2)));

		ConfirmedSignIn AccountSignIn = Confirmed("gateway%40shop.example%2Fweb1," + key);

		Assert.AreEqual(SignInBindingResult.OtherSender,
			SignInBinding.Check(AccountSignIn, key, content, "mallory@shop.example/web1", legalId, true, confirmed.AddSeconds(2)));
		Assert.AreEqual(SignInBindingResult.Bound,
			SignInBinding.Check(AccountSignIn, key, content, "gateway@shop.example/web2", legalId, true, confirmed.AddSeconds(2)));
	}

	/// <summary>A request with the code's key that asks to sign anything but the key's bytes does not complete the
	/// sign-in.</summary>
	[TestMethod]
	public void Test_04_Check_ChangedContent()
	{
		ConfirmedSignIn SignIn = Confirmed("lab.tagroot.io," + key);

		Assert.AreEqual(SignInBindingResult.ChangedContent,
			SignInBinding.Check(SignIn, key, otherContent, sender, legalId, true, confirmed.AddSeconds(2)));
		Assert.AreEqual(SignInBindingResult.ChangedContent,
			SignInBinding.Check(SignIn, key, [], sender, legalId, true, confirmed.AddSeconds(2)));
		Assert.AreEqual(SignInBindingResult.ChangedContent,
			SignInBinding.Check(SignIn, key, null, sender, legalId, true, confirmed.AddSeconds(2)));
	}

	/// <summary>A request that arrives when the window has passed, or seemingly before the confirmation because the clock went
	/// back, does not complete the sign-in.</summary>
	[TestMethod]
	public void Test_05_Check_TooLate()
	{
		ConfirmedSignIn SignIn = Confirmed("lab.tagroot.io," + key);

		Assert.AreEqual(SignInBindingResult.Bound,
			SignInBinding.Check(SignIn, key, content, sender, legalId, true, confirmed + SignInBinding.Window - TimeSpan.FromSeconds(1)));
		Assert.AreEqual(SignInBindingResult.TooLate,
			SignInBinding.Check(SignIn, key, content, sender, legalId, true, confirmed + SignInBinding.Window));
		Assert.AreEqual(SignInBindingResult.TooLate,
			SignInBinding.Check(SignIn, key, content, sender, legalId, true, confirmed.AddMinutes(4)));
		Assert.AreEqual(SignInBindingResult.TooLate,
			SignInBinding.Check(SignIn, key, content, sender, legalId, true, confirmed.AddSeconds(-1)));
		Assert.IsTrue(SignInBinding.Window <= TimeSpan.FromMinutes(1), "The window stays short.");
	}

	/// <summary>A confirmation signs one request: a second request that would complete the same sign-in is shown as an
	/// ordinary signature request.</summary>
	[TestMethod]
	public void Test_06_Take_SecondUse()
	{
		SignInSessions Sessions = new();
		ConfirmedSignIn SignIn = Sessions.Confirm(Parse("lab.tagroot.io," + key), legalId, confirmed);

		ConfirmedSignIn? First = Sessions.Take(key, content, sender, legalId, true, confirmed.AddSeconds(2));
		Assert.AreSame(SignIn, First);
		Assert.IsTrue(SignIn.IsTaken);

		Assert.IsNull(Sessions.Take(key, content, sender, legalId, true, confirmed.AddSeconds(3)));
	}

	/// <summary>A request that asks another ID than the one the app told the website to sign does not complete the
	/// sign-in.</summary>
	[TestMethod]
	public void Test_07_Check_OtherId()
	{
		ConfirmedSignIn SignIn = Confirmed("lab.tagroot.io," + key);

		Assert.AreEqual(SignInBindingResult.OtherId,
			SignInBinding.Check(SignIn, key, content, sender, "other@legal.id.tagroot.io", true, confirmed.AddSeconds(2)));
		Assert.AreEqual(SignInBindingResult.OtherId,
			SignInBinding.Check(SignIn, key, content, sender, null, true, confirmed.AddSeconds(2)));
	}

	/// <summary>A forged request that does not bind leaves the sign-in waiting, so the website's own request still completes
	/// it.</summary>
	[TestMethod]
	public void Test_08_Take_MismatchKeepsSignIn()
	{
		SignInSessions Sessions = new();
		ConfirmedSignIn SignIn = Sessions.Confirm(Parse("lab.tagroot.io," + key), legalId, confirmed);

		Assert.IsNull(Sessions.Take(key, content, "mallory@evil.example", legalId, true, confirmed.AddSeconds(1)));
		Assert.IsNull(Sessions.Take(key, otherContent, sender, legalId, true, confirmed.AddSeconds(1)));
		Assert.IsNull(Sessions.Take(otherKey, otherContent, sender, legalId, true, confirmed.AddSeconds(1)));
		Assert.IsFalse(SignIn.IsTaken);

		Assert.AreSame(SignIn, Sessions.Take(key, content, sender, legalId, true, confirmed.AddSeconds(2)));
	}

	/// <summary>A sign-in that is forgotten, because the user cancelled or the website did not ask in time, is never signed,
	/// and reports that it was not.</summary>
	[TestMethod]
	public async Task Test_09_Forget_NeverSigned()
	{
		SignInSessions Sessions = new();
		ConfirmedSignIn SignIn = Sessions.Confirm(Parse("lab.tagroot.io," + key), legalId, confirmed);

		Assert.IsTrue(Sessions.Forget(SignIn));
		Assert.IsNull(Sessions.Take(key, content, sender, legalId, true, confirmed.AddSeconds(2)));
		Assert.IsTrue(SignIn.Answered.IsCompleted);
		Assert.IsFalse(await SignIn.Answered);
		Assert.IsFalse(SignIn.IsTaken);
	}

	/// <summary>A sign-in a request has taken cannot be forgotten, and waits for the signer's report.</summary>
	[TestMethod]
	public async Task Test_10_Forget_AfterTake()
	{
		SignInSessions Sessions = new();
		ConfirmedSignIn SignIn = Sessions.Confirm(Parse("lab.tagroot.io," + key), legalId, confirmed);

		Assert.IsNotNull(Sessions.Take(key, content, sender, legalId, true, confirmed.AddSeconds(2)));
		Assert.IsFalse(Sessions.Forget(SignIn));
		Assert.IsFalse(SignIn.Answered.IsCompleted);

		SignIn.ReportAnswered(true);
		Assert.IsTrue(await SignIn.Answered);
	}

	/// <summary>A sign-in whose window has passed is dropped and reports that it was not signed; confirming the same code again
	/// replaces the earlier confirmation, which is then never signed.</summary>
	[TestMethod]
	public async Task Test_11_Confirm_ExpiredOrReplaced()
	{
		SignInSessions Sessions = new();
		ConfirmedSignIn Expired = Sessions.Confirm(Parse("lab.tagroot.io," + key), legalId, confirmed);

		Assert.IsNull(Sessions.Take(key, content, sender, legalId, true, confirmed + SignInBinding.Window));
		Assert.IsFalse(await Expired.Answered);

		ConfirmedSignIn Earlier = Sessions.Confirm(Parse("lab.tagroot.io," + key), legalId, confirmed);
		ConfirmedSignIn Later = Sessions.Confirm(Parse("lab.tagroot.io," + key), legalId, confirmed.AddSeconds(5));

		Assert.IsFalse(await Earlier.Answered);
		Assert.AreSame(Later, Sessions.Take(key, content, sender, legalId, true, confirmed.AddSeconds(6)));
	}

	/// <summary>A request whose requester's ID is not approved does not complete the sign-in, and leaves it waiting for the
	/// website's own request.</summary>
	[TestMethod]
	public void Test_12_Check_RequestorNotApproved()
	{
		ConfirmedSignIn SignIn = Confirmed("lab.tagroot.io," + key);

		Assert.AreEqual(SignInBindingResult.RequestorNotApproved,
			SignInBinding.Check(SignIn, key, content, sender, legalId, false, confirmed.AddSeconds(2)));

		SignInSessions Sessions = new();
		ConfirmedSignIn Waiting = Sessions.Confirm(Parse("lab.tagroot.io," + key), legalId, confirmed);

		Assert.IsNull(Sessions.Take(key, content, sender, legalId, false, confirmed.AddSeconds(1)));
		Assert.IsFalse(Waiting.IsTaken);
		Assert.AreSame(Waiting, Sessions.Take(key, content, sender, legalId, true, confirmed.AddSeconds(2)));
	}

	private static ConfirmedSignIn Confirmed(string Code)
	{
		return new ConfirmedSignIn(Parse(Code), legalId, confirmed);
	}

	private static SignInRequest Parse(string Code)
	{
		Assert.IsTrue(SignInRequest.TryParse(Code, out SignInRequest? Request), Code);
		Assert.IsNotNull(Request);
		return Request;
	}
}
