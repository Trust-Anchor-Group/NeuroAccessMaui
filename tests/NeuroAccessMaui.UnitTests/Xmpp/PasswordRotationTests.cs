using NeuroAccessMaui.Services.Xmpp;
using NeuroAccessMaui.UnitTests.Xmpp.Mocks;

namespace NeuroAccessMaui.UnitTests.Xmpp;

/// <summary>
/// Checks changing the account's password with a profile, a connection and a server in memory: one change at a time, the
/// new password saved before it is sent, and a lost answer settled by the next login, so the profile never loses the password
/// the server uses.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class PasswordRotationTests
{
	private static readonly TimeSpan retryDelay = TimeSpan.FromSeconds(10);
	private static readonly TimeSpan shortAnswerLimit = TimeSpan.FromMilliseconds(50);
	private static readonly TimeSpan longAnswerLimit = TimeSpan.FromSeconds(30);

	private static PasswordRotation Create(MockPasswordRotationHost Host, TimeSpan? AnswerLimit = null)
	{
		return new PasswordRotation(Host, AnswerLimit ?? longAnswerLimit, retryDelay);
	}

	/// <summary>A change the server takes is saved as a candidate before it is sent, then adopted and saved, and the client is
	/// built again with it.</summary>
	[TestMethod]
	public async Task Test_01_Changed_SavedBeforeSendAdoptedAndReconnected()
	{
		MockPasswordRotationHost Host = new();

		PasswordRotationOutcome Outcome = await Create(Host).RotateIfNeededAsync(CancellationToken.None);

		Assert.AreEqual(PasswordRotationOutcome.Changed, Outcome);
		CollectionAssert.AreEqual(new[] { "save:p1", "send:p1", "save:-", "reconnect" }, Host.Steps);
		Assert.AreEqual("p1", Host.ServerPassword);
		Assert.AreEqual("p1", Host.SavedStored);
		Assert.IsNull(Host.SavedCandidate);
		Assert.IsFalse(Host.SavedNeeded);
		Assert.AreEqual(1, Host.CancelledRetries);
		Assert.AreEqual(PasswordRotationOutcome.Changed, Host.Reports.Single().Outcome);
	}

	/// <summary>A profile that doesn't ask for a new password sends nothing and cancels a scheduled retry.</summary>
	[TestMethod]
	public async Task Test_02_NotNeeded_SendsNothing()
	{
		MockPasswordRotationHost Host = new() { Needed = false };

		PasswordRotationOutcome Outcome = await Create(Host).RotateIfNeededAsync(CancellationToken.None);

		Assert.AreEqual(PasswordRotationOutcome.NotNeeded, Outcome);
		Assert.AreEqual(0, Host.Sent.Count);
		Assert.AreEqual(1, Host.CancelledRetries);
		Assert.AreEqual(0, Host.Reports.Count);
	}

	/// <summary>Without a login nothing is sent, the profile keeps asking for a new password, and a retry is scheduled.</summary>
	[TestMethod]
	public async Task Test_03_NotConnected_SendsNothingAndRetries()
	{
		MockPasswordRotationHost Host = new() { Connected = false };

		PasswordRotationOutcome Outcome = await Create(Host).RotateIfNeededAsync(CancellationToken.None);

		Assert.AreEqual(PasswordRotationOutcome.NotConnected, Outcome);
		Assert.AreEqual(0, Host.Sent.Count);
		Assert.IsNull(Host.CandidateValue);
		Assert.IsTrue(Host.Needed);
		CollectionAssert.AreEqual(new[] { retryDelay }, Host.Retries);
	}

	/// <summary>An answer that never comes ends the attempt after the limit: the candidate is kept, since the server may use
	/// it, the client logs in anew to find out, and a retry is scheduled.</summary>
	[TestMethod]
	public async Task Test_04_AnswerNeverComes_KeepsCandidateAndReconnects()
	{
		MockPasswordRotationHost Host = new() { Answer = MockPasswordRotationHost.NeverAnswer };

		PasswordRotationOutcome Outcome = await Create(Host, shortAnswerLimit).RotateIfNeededAsync(CancellationToken.None);

		Assert.AreEqual(PasswordRotationOutcome.AnswerLost, Outcome);
		Assert.AreEqual("p1", Host.CandidateValue);
		Assert.AreEqual("p1", Host.SavedCandidate);
		Assert.AreEqual("p0", Host.Stored);
		Assert.AreEqual(1, Host.Reconnects);
		Assert.AreEqual(1, Host.Retries.Count);
		(PasswordRotationOutcome Reported, string Reason) = Host.Reports.Single();
		Assert.AreEqual(PasswordRotationOutcome.AnswerLost, Reported);
		StringAssert.Contains(Reason, "No answer");
	}

	/// <summary>A refused change drops the candidate and is logged with its reason. The reconnect a refusal causes doesn't
	/// try again at once; the retry does, after a longer wait.</summary>
	[TestMethod]
	public async Task Test_05_Refused_LoggedAndRetriedOnlyByTimer()
	{
		MockPasswordRotationHost Host = new() { Answer = MockPasswordRotationHost.Refuse };
		PasswordRotation Rotation = Create(Host);

		PasswordRotationOutcome First = await Rotation.RotateIfNeededAsync(CancellationToken.None);

		Assert.AreEqual(PasswordRotationOutcome.Refused, First);
		Assert.IsNull(Host.CandidateValue);
		Assert.IsNull(Host.SavedCandidate);
		Assert.IsTrue(Host.SavedNeeded);
		Assert.AreEqual("p0", Host.Stored);
		(PasswordRotationOutcome Reported, string Reason) = Host.Reports.Single();
		Assert.AreEqual(PasswordRotationOutcome.Refused, Reported);
		StringAssert.Contains(Reason, "NotAllowedException");

		await Rotation.LoggedInAsync(CancellationToken.None);
		PasswordRotationOutcome AfterLogin = await Rotation.RotateIfNeededAsync(CancellationToken.None);

		Assert.AreEqual(PasswordRotationOutcome.Postponed, AfterLogin);
		Assert.AreEqual(1, Host.Sent.Count);

		Host.Answer = null;
		PasswordRotationOutcome Retried = await Rotation.RetryAsync(CancellationToken.None);

		Assert.AreEqual(PasswordRotationOutcome.Changed, Retried);
		Assert.AreEqual(2, Host.Sent.Count);
		CollectionAssert.AreEqual(new[] { retryDelay, retryDelay * 2 }, Host.Retries);
	}

	/// <summary>Two changes asked for at once send one request: the second waits for the first and then finds nothing to do.</summary>
	[TestMethod]
	public async Task Test_06_TwoAtOnce_SendOnce()
	{
		TaskCompletionSource<PasswordChangeResult> Pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
		MockPasswordRotationHost Host = new() { Answer = _ => Pending.Task };
		PasswordRotation Rotation = Create(Host);

		Task<PasswordRotationOutcome> First = Rotation.RotateIfNeededAsync(CancellationToken.None);
		Task<PasswordRotationOutcome> Second = Rotation.RetryAsync(CancellationToken.None);

		Assert.AreEqual(1, Host.Sent.Count);
		Host.ServerPassword = "p1";
		Pending.SetResult(new PasswordChangeResult(PasswordChangeAnswer.Accepted, string.Empty));

		PasswordRotationOutcome[] Outcomes = await Task.WhenAll(First, Second);

		CollectionAssert.AreEquivalent(new[] { PasswordRotationOutcome.Changed, PasswordRotationOutcome.NotNeeded }, Outcomes);
		Assert.AreEqual(1, Host.Sent.Count);
		Assert.AreEqual("p1", Host.Stored);
	}

	/// <summary>An unsettled candidate stops any new change: nothing is sent, and the client logs in anew to settle it.</summary>
	[TestMethod]
	public async Task Test_07_Unsettled_SendsNothingAndReconnects()
	{
		MockPasswordRotationHost Host = new() { CandidateValue = "x1" };

		PasswordRotationOutcome Outcome = await Create(Host).RotateAsync(CancellationToken.None);

		Assert.AreEqual(PasswordRotationOutcome.Unsettled, Outcome);
		Assert.AreEqual(0, Host.Sent.Count);
		Assert.AreEqual(1, Host.Reconnects);
		Assert.AreEqual("x1", Host.CandidateValue);
	}

	/// <summary>After a lost answer the server never got, the login right after may still come before the change reached the
	/// server, so it keeps the candidate. The one after drops it, and the change is tried again by the retry, not the login.</summary>
	[TestMethod]
	public async Task Test_08_LostAnswerNotTaken_DroppedAfterAnotherLogin()
	{
		MockPasswordRotationHost Host = new() { Answer = MockPasswordRotationHost.NeverAnswer };
		PasswordRotation Rotation = Create(Host, shortAnswerLimit);

		Assert.AreEqual(PasswordRotationOutcome.NotNeeded, await Rotation.LoggedInAsync(CancellationToken.None));
		Assert.AreEqual(PasswordRotationOutcome.AnswerLost, await Rotation.RotateIfNeededAsync(CancellationToken.None));

		Assert.AreEqual(PasswordRotationOutcome.Unsettled, await Rotation.LoggedInAsync(CancellationToken.None));
		Assert.AreEqual("p1", Host.CandidateValue);

		Assert.AreEqual(PasswordRotationOutcome.CandidateDropped, await Rotation.LoggedInAsync(CancellationToken.None));
		Assert.IsNull(Host.CandidateValue);
		Assert.IsNull(Host.SavedCandidate);
		Assert.IsTrue(Host.SavedNeeded);
		Assert.AreEqual("p0", Host.Stored);
		Assert.AreEqual(PasswordRotationOutcome.CandidateDropped, Host.Reports.Last().Outcome);

		Assert.AreEqual(PasswordRotationOutcome.Postponed, await Rotation.RotateIfNeededAsync(CancellationToken.None));

		Host.Answer = null;
		Assert.AreEqual(PasswordRotationOutcome.Changed, await Rotation.RetryAsync(CancellationToken.None));
		Assert.AreEqual("p2", Host.Stored);
		Assert.AreEqual(Host.ServerPassword, Host.Stored);
	}

	/// <summary>After a lost answer the server did take, a refused login adopts the candidate, saves it and logs in with it.</summary>
	[TestMethod]
	public async Task Test_09_LostAnswerTaken_RefusedLoginAdoptsCandidate()
	{
		MockPasswordRotationHost Host = new();
		Host.Answer = Host.TakeButLoseAnswer;
		PasswordRotation Rotation = Create(Host, shortAnswerLimit);

		await Rotation.LoggedInAsync(CancellationToken.None);
		Assert.AreEqual(PasswordRotationOutcome.AnswerLost, await Rotation.RotateIfNeededAsync(CancellationToken.None));
		int ReconnectsBefore = Host.Reconnects;

		PasswordRotationOutcome Outcome = await Rotation.LoginRefusedAsync(CancellationToken.None);

		Assert.AreEqual(PasswordRotationOutcome.CandidateTaken, Outcome);
		Assert.AreEqual("p1", Host.Stored);
		Assert.AreEqual("p1", Host.SavedStored);
		Assert.AreEqual(Host.ServerPassword, Host.Stored);
		Assert.IsNull(Host.SavedCandidate);
		Assert.IsFalse(Host.SavedNeeded);
		Assert.AreEqual(ReconnectsBefore + 1, Host.Reconnects);
		Assert.AreEqual(PasswordRotationOutcome.CandidateTaken, Host.Reports.Last().Outcome);
	}

	/// <summary>A candidate saved before the app stopped is settled by the first login after the start.</summary>
	[TestMethod]
	public async Task Test_10_CandidateFromEarlierStart_FirstLoginSettlesIt()
	{
		MockPasswordRotationHost Host = new() { CandidateValue = "x1" };

		PasswordRotationOutcome Outcome = await Create(Host).LoggedInAsync(CancellationToken.None);

		Assert.AreEqual(PasswordRotationOutcome.CandidateDropped, Outcome);
		Assert.IsNull(Host.CandidateValue);
		Assert.AreEqual("p0", Host.Stored);
	}

	/// <summary>A refused login without a candidate changes nothing in the profile.</summary>
	[TestMethod]
	public async Task Test_11_RefusedLoginWithoutCandidate_ChangesNothing()
	{
		MockPasswordRotationHost Host = new() { Needed = false };

		PasswordRotationOutcome Outcome = await Create(Host).LoginRefusedAsync(CancellationToken.None);

		Assert.AreEqual(PasswordRotationOutcome.NotNeeded, Outcome);
		Assert.AreEqual("p0", Host.Stored);
		Assert.AreEqual(0, Host.Reconnects);
		Assert.AreEqual(0, Host.Reports.Count);
	}

	/// <summary>A refusal and a login that come while a change is waiting for its answer can't settle that change: the refusal
	/// is outdated by the login that worked after it, and the login may have come before the change reached the server.</summary>
	[TestMethod]
	public async Task Test_12_LoginsDuringChange_DontSettleIt()
	{
		TaskCompletionSource<PasswordChangeResult> Pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
		MockPasswordRotationHost Host = new() { Answer = _ => Pending.Task };
		PasswordRotation Rotation = Create(Host);

		Task<PasswordRotationOutcome> Change = Rotation.RotateIfNeededAsync(CancellationToken.None);
		Task<PasswordRotationOutcome> Refused = Rotation.LoginRefusedAsync(CancellationToken.None);
		Task<PasswordRotationOutcome> LoggedIn = Rotation.LoggedInAsync(CancellationToken.None);
		Pending.SetResult(new PasswordChangeResult(PasswordChangeAnswer.Unknown, "RecipientUnavailableException: "));

		Assert.AreEqual(PasswordRotationOutcome.AnswerLost, await Change);
		Assert.AreEqual(PasswordRotationOutcome.Unsettled, await Refused);
		Assert.AreEqual(PasswordRotationOutcome.Unsettled, await LoggedIn);
		Assert.AreEqual("p1", Host.CandidateValue);
		Assert.AreEqual("p0", Host.Stored);
	}

	/// <summary>A new password that can't be saved is never sent, so the server can't take a password the profile might lose.</summary>
	[TestMethod]
	public async Task Test_13_SaveFails_NothingSent()
	{
		MockPasswordRotationHost Host = new() { SaveFails = true };

		PasswordRotationOutcome Outcome = await Create(Host).RotateIfNeededAsync(CancellationToken.None);

		Assert.AreEqual(PasswordRotationOutcome.Failed, Outcome);
		Assert.AreEqual(0, Host.Sent.Count);
		Assert.IsNull(Host.CandidateValue);
		Assert.IsTrue(Host.Needed);
		Assert.AreEqual(1, Host.Retries.Count);
		(PasswordRotationOutcome Reported, string Reason) = Host.Reports.Single();
		Assert.AreEqual(PasswordRotationOutcome.Failed, Reported);
		StringAssert.Contains(Reason, "not sent");
	}

	/// <summary>Each failed attempt doubles the wait before the next one, up to 32 times the first.</summary>
	[TestMethod]
	public async Task Test_14_RetryWaitDoublesUpToLimit()
	{
		MockPasswordRotationHost Host = new() { Connected = false };
		PasswordRotation Rotation = Create(Host);

		for (int i = 0; i < 7; i++)
			Assert.AreEqual(PasswordRotationOutcome.NotConnected, await Rotation.RetryAsync(CancellationToken.None));

		CollectionAssert.AreEqual(new[] { 1, 2, 4, 8, 16, 32, 32 }.Select(Factor => retryDelay * Factor).ToArray(), Host.Retries);

		Host.Connected = true;
		Assert.AreEqual(PasswordRotationOutcome.Changed, await Rotation.RetryAsync(CancellationToken.None));

		Host.Needed = true;
		Host.Connected = false;
		await Rotation.RetryAsync(CancellationToken.None);
		Assert.AreEqual(retryDelay, Host.Retries.Last());
	}

	/// <summary>A change the user asks for runs even when the profile doesn't ask for one.</summary>
	[TestMethod]
	public async Task Test_15_Asked_RunsWithoutFlag()
	{
		MockPasswordRotationHost Host = new() { Needed = false };

		PasswordRotationOutcome Outcome = await Create(Host).RotateAsync(CancellationToken.None);

		Assert.AreEqual(PasswordRotationOutcome.Changed, Outcome);
		Assert.AreEqual("p1", Host.Stored);
	}

	/// <summary>A change the user asks for that can't be sent makes the profile ask for a new password, so it is tried again.</summary>
	[TestMethod]
	public async Task Test_16_AskedNotConnected_ProfileAsksForNewPassword()
	{
		MockPasswordRotationHost Host = new() { Needed = false, Connected = false };

		PasswordRotationOutcome Outcome = await Create(Host).RotateAsync(CancellationToken.None);

		Assert.AreEqual(PasswordRotationOutcome.NotConnected, Outcome);
		Assert.IsTrue(Host.Needed);
		Assert.IsTrue(Host.SavedNeeded);
	}

	/// <summary>A change accepted after the profile moved to another account is not adopted for that account.</summary>
	[TestMethod]
	public async Task Test_17_AccountChangedBeforeAnswer_NotAdopted()
	{
		TaskCompletionSource<PasswordChangeResult> Pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
		MockPasswordRotationHost Host = new() { Answer = _ => Pending.Task };

		Task<PasswordRotationOutcome> Change = Create(Host).RotateIfNeededAsync(CancellationToken.None);
		Host.Account = "elin";
		Host.Stored = "e0";
		Host.CandidateValue = null;
		Pending.SetResult(new PasswordChangeResult(PasswordChangeAnswer.Accepted, string.Empty));

		Assert.AreEqual(PasswordRotationOutcome.Failed, await Change);
		Assert.AreEqual("e0", Host.Stored);
		Assert.AreEqual(0, Host.Reconnects);
	}

	/// <summary>A request the client never sent drops the candidate and is tried again at the next login.</summary>
	[TestMethod]
	public async Task Test_18_NotSent_DropsCandidateAndLoginTriesAgain()
	{
		MockPasswordRotationHost Host = new()
		{
			Answer = _ => Task.FromResult(new PasswordChangeResult(PasswordChangeAnswer.NotSent, string.Empty))
		};
		PasswordRotation Rotation = Create(Host);

		Assert.AreEqual(PasswordRotationOutcome.NotConnected, await Rotation.RotateIfNeededAsync(CancellationToken.None));
		Assert.IsNull(Host.CandidateValue);

		Host.Answer = null;
		await Rotation.LoggedInAsync(CancellationToken.None);
		Assert.AreEqual(PasswordRotationOutcome.Changed, await Rotation.RotateIfNeededAsync(CancellationToken.None));
	}
}
