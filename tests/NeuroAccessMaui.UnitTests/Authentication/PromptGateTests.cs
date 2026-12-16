using NeuroAccessMaui.Services.Authentication.Policy;

namespace NeuroAccessMaui.UnitTests.Authentication;

/// <summary>Checks that only one authentication prompt runs at a time, that waiting callers are refused rather than left waiting, and never granted by the gate.</summary>
[TestClass, TestCategory("Unit")]
public sealed class PromptGateTests
{
	private static readonly TimeSpan longWait = TimeSpan.FromMinutes(2);

	/// <summary>A second prompt waits for the first, then runs, and both callers get their results.</summary>
	[TestMethod]
	public async Task Test_01_TwoPromptsAtOnce_RunOneAfterTheOther()
	{
		using PromptGate Gate = new();
		TaskCompletionSource<bool> FirstAnswer = new(TaskCreationOptions.RunContinuationsAsynchronously);
		List<string> Shown = [];

		Task<bool> First = Gate.RunAsync(async Token =>
		{
			Shown.Add("first");
			return await FirstAnswer.Task;
		}, false, longWait, CancellationToken.None);

		Task<bool> Second = Gate.RunAsync(Token =>
		{
			Shown.Add("second");
			return Task.FromResult(true);
		}, false, longWait, CancellationToken.None);

		await Task.Delay(50);
		CollectionAssert.AreEqual(new[] { "first" }, Shown, "The second prompt must not show while the first is open.");
		Assert.IsFalse(Second.IsCompleted);

		FirstAnswer.SetResult(true);

		Assert.IsTrue(await First);
		Assert.IsTrue(await Second);
		CollectionAssert.AreEqual(new[] { "first", "second" }, Shown);
	}

	/// <summary>A caller that waits longer than the limit gets its refusal, and its prompt never runs.</summary>
	[TestMethod]
	public async Task Test_02_WaitingCaller_TimesOutWithRefusal()
	{
		using PromptGate Gate = new();
		TaskCompletionSource<bool> FirstAnswer = new(TaskCreationOptions.RunContinuationsAsynchronously);
		bool SecondRan = false;

		Task<bool> First = Gate.RunAsync(Token => FirstAnswer.Task, false, longWait, CancellationToken.None);
		bool Second = await Gate.RunAsync(Token =>
		{
			SecondRan = true;
			return Task.FromResult(true);
		}, false, TimeSpan.FromMilliseconds(100), CancellationToken.None);

		Assert.IsFalse(Second);
		Assert.IsFalse(SecondRan);

		FirstAnswer.SetResult(true);
		Assert.IsTrue(await First);
	}

	/// <summary>A caller that needs the PIN itself gets null, never an empty string, when it times out.</summary>
	[TestMethod]
	public async Task Test_03_WaitingPinCaller_TimesOutWithNull()
	{
		using PromptGate Gate = new();
		TaskCompletionSource<string?> FirstAnswer = new(TaskCreationOptions.RunContinuationsAsynchronously);

		Task<string?> First = Gate.RunAsync(Token => FirstAnswer.Task, null, longWait, CancellationToken.None);
		string? Second = await Gate.RunAsync(Token => Task.FromResult<string?>("482913"), null, TimeSpan.FromMilliseconds(100), CancellationToken.None);

		Assert.IsNull(Second);

		FirstAnswer.SetResult(null);
		Assert.IsNull(await First);
	}

	/// <summary>When a reset starts, the prompts that wait are refused, the running one carries on, and later ones run.</summary>
	[TestMethod]
	public async Task Test_04_RefuseWaiting_OnlyWaitingPromptsRefused()
	{
		using PromptGate Gate = new();
		TaskCompletionSource<bool> FirstAnswer = new(TaskCreationOptions.RunContinuationsAsynchronously);
		bool WaitingRan = false;

		Task<bool> First = Gate.RunAsync(Token => FirstAnswer.Task, false, longWait, CancellationToken.None);
		Task<bool> Waiting = Gate.RunAsync(Token =>
		{
			WaitingRan = true;
			return Task.FromResult(true);
		}, false, longWait, CancellationToken.None);

		Gate.RefuseWaiting();
		FirstAnswer.SetResult(true);

		Assert.IsTrue(await First);
		Assert.IsFalse(await Waiting);
		Assert.IsFalse(WaitingRan);
		Assert.IsTrue(await Gate.RunAsync(Token => Task.FromResult(true), false, longWait, CancellationToken.None));
	}

	/// <summary>A prompt that fails still lets the next one run.</summary>
	[TestMethod]
	public async Task Test_05_FailedPrompt_ReleasesTheGate()
	{
		using PromptGate Gate = new();

		await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
			Gate.RunAsync<bool>(Token => throw new InvalidOperationException(), false, longWait, CancellationToken.None));

		Assert.IsTrue(await Gate.RunAsync(Token => Task.FromResult(true), false, longWait, CancellationToken.None));
	}

	/// <summary>Closing the gate refuses the waiting and the running prompts and every later one, without errors.</summary>
	[TestMethod]
	public async Task Test_06_Dispose_RefusesInsteadOfThrowing()
	{
		PromptGate Gate = new();
		TaskCompletionSource<bool> Never = new(TaskCreationOptions.RunContinuationsAsynchronously);

		Task<bool> Running = Gate.RunAsync(async Token =>
		{
			await Task.Delay(Timeout.Infinite, Token);
			return await Never.Task;
		}, false, longWait, CancellationToken.None);
		Task<bool> Waiting = Gate.RunAsync(Token => Task.FromResult(true), false, longWait, CancellationToken.None);

		Gate.Dispose();

		Assert.IsFalse(await Running);
		Assert.IsFalse(await Waiting);
		Assert.IsFalse(await Gate.RunAsync(Token => Task.FromResult(true), false, longWait, CancellationToken.None));
	}

	/// <summary>A caller cancelled while waiting gets its refusal.</summary>
	[TestMethod]
	public async Task Test_07_CancelledWhileWaiting_Refused()
	{
		using PromptGate Gate = new();
		using CancellationTokenSource Shutdown = new();
		TaskCompletionSource<bool> FirstAnswer = new(TaskCreationOptions.RunContinuationsAsynchronously);

		Task<bool> First = Gate.RunAsync(Token => FirstAnswer.Task, false, longWait, CancellationToken.None);
		Task<bool> Second = Gate.RunAsync(Token => Task.FromResult(true), false, longWait, Shutdown.Token);

		Shutdown.Cancel();
		Assert.IsFalse(await Second);

		FirstAnswer.SetResult(true);
		Assert.IsTrue(await First);
	}
}
