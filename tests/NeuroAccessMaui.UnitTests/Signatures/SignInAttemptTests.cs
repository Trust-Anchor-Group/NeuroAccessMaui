using NeuroAccessMaui.UI.Pages.Signatures.SignIn;

namespace NeuroAccessMaui.UnitTests.Signatures;

/// <summary>Checks that once the user cancels a sign-in, by closing or leaving the page, nothing is confirmed, sent or signed,
/// also when the cancel comes while the app waits for the PIN or a connection.</summary>
[TestClass, TestCategory("Unit")]
public sealed class SignInAttemptTests
{
	private static readonly DateTime now = new(2026, 11, 23, 12, 0, 0, DateTimeKind.Utc);
	private static readonly byte[] content = [0xfb, 0xff, 0x01, 0x02];
	private const string key = "-_8BAg";
	private const string legalId = "2f81c6a0-1b2c@legal.id.tagroot.io";
	private const string sender = "agent@lab.tagroot.io/gw";

	/// <summary>An attempt that is not cancelled confirms the sign-in, and the website's request then completes it.</summary>
	[TestMethod]
	public void Test_01_Confirm_NotCancelled()
	{
		SignInSessions Sessions = new();
		SignInAttempt Attempt = new(Sessions);

		ConfirmedSignIn? SignIn = Attempt.Confirm(Parse("lab.tagroot.io," + key), legalId, now);

		Assert.IsNotNull(SignIn);
		Assert.IsFalse(Attempt.IsCancelled);
		Assert.AreSame(SignIn, Sessions.Take(key, content, sender, legalId, true, now.AddSeconds(2)));
	}

	/// <summary>A cancel that comes before the confirmation, such as while the app waits for a connection, stops it: nothing is
	/// confirmed, so the caller sends nothing, and a request that arrives anyway is not signed.</summary>
	[TestMethod]
	public void Test_02_Cancel_BeforeConfirm()
	{
		SignInSessions Sessions = new();
		SignInAttempt Attempt = new(Sessions);

		Attempt.Cancel();

		Assert.IsTrue(Attempt.IsCancelled);
		Assert.IsNull(Attempt.Confirm(Parse("lab.tagroot.io," + key), legalId, now));
		Assert.IsNull(Sessions.Take(key, content, sender, legalId, true, now.AddSeconds(2)));
	}

	/// <summary>A cancel after the confirmation drops it before the website asks, so it is never signed and reports so.</summary>
	[TestMethod]
	public async Task Test_03_Cancel_AfterConfirm()
	{
		SignInSessions Sessions = new();
		SignInAttempt Attempt = new(Sessions);
		ConfirmedSignIn? SignIn = Attempt.Confirm(Parse("lab.tagroot.io," + key), legalId, now);
		Assert.IsNotNull(SignIn);

		Attempt.Cancel();

		Assert.IsNull(Sessions.Take(key, content, sender, legalId, true, now.AddSeconds(2)));
		Assert.IsFalse(await SignIn.Answered);
		Assert.IsNull(Attempt.Confirm(Parse("lab.tagroot.io," + key), legalId, now.AddSeconds(3)), "Nothing is confirmed again.");
	}

	/// <summary>A cancel after the website's request took the sign-in does not undo the signature under way; it waits for the
	/// signer's report.</summary>
	[TestMethod]
	public async Task Test_04_Cancel_AfterTake()
	{
		SignInSessions Sessions = new();
		SignInAttempt Attempt = new(Sessions);
		ConfirmedSignIn? SignIn = Attempt.Confirm(Parse("lab.tagroot.io," + key), legalId, now);
		Assert.IsNotNull(SignIn);
		Assert.IsNotNull(Sessions.Take(key, content, sender, legalId, true, now.AddSeconds(2)));

		Attempt.Cancel();

		Assert.IsFalse(SignIn.Answered.IsCompleted);
		SignIn.ReportAnswered(true);
		Assert.IsTrue(await SignIn.Answered);
	}

	private static SignInRequest Parse(string Code)
	{
		Assert.IsTrue(SignInRequest.TryParse(Code, out SignInRequest? Request), Code);
		Assert.IsNotNull(Request);
		return Request;
	}
}
