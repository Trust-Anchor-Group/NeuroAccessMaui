using NeuroAccessMaui.Services.Wallet;

namespace NeuroAccessMaui.UnitTests.Wallet;

/// <summary>
/// Checks how the app waits for a payment service's answer, such as its terms for a contract: the service has a time
/// limit to answer or open a page for the user, and once a page is open the user takes the time they need.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class ServiceAnswerWaitTests
{
	private static readonly TimeSpan shortLimit = TimeSpan.FromMilliseconds(50);
	private static readonly TimeSpan longLimit = TimeSpan.FromSeconds(30);

	/// <summary>An answer within the time limit is returned, and the wait is never given up.</summary>
	[TestMethod]
	public async Task Test_01_AnswerInTime_Returned()
	{
		int GiveUps = 0;
		Task<string> Answer = Task.FromResult("terms");

		string Result = await ServiceAnswerWait.WaitAsync(Answer, Never(), longLimit, () => { GiveUps++; return true; },
			CancellationToken.None);

		Assert.AreEqual("terms", Result);
		Assert.AreEqual(0, GiveUps);
	}

	/// <summary>No answer and no page within the time limit gives up the wait and ends in a timeout.</summary>
	[TestMethod]
	public async Task Test_02_NoAnswerNoPage_TimesOut()
	{
		int GiveUps = 0;

		await Assert.ThrowsExactlyAsync<TimeoutException>(() => ServiceAnswerWait.WaitAsync(Pending<string>().Task, Never(),
			shortLimit, () => { GiveUps++; return true; }, CancellationToken.None));

		Assert.AreEqual(1, GiveUps);
	}

	/// <summary>Once the service opens a page, the wait goes on past the time limit until the answer comes.</summary>
	[TestMethod]
	public async Task Test_03_PageOpened_WaitsPastLimit()
	{
		TaskCompletionSource<string> Answer = Pending<string>();
		int GiveUps = 0;

		Task<string> Waiting = ServiceAnswerWait.WaitAsync(Answer.Task, Task.CompletedTask, shortLimit,
			() => { GiveUps++; return true; }, CancellationToken.None);

		await Task.Delay(shortLimit * 4);
		Assert.IsFalse(Waiting.IsCompleted);

		Answer.SetResult("terms");

		Assert.AreEqual("terms", await Waiting);
		Assert.AreEqual(0, GiveUps);
	}

	/// <summary>A page that opens just as the time is up keeps the wait going: giving up is refused then.</summary>
	[TestMethod]
	public async Task Test_04_PageOpensAtLimit_WaitGoesOn()
	{
		TaskCompletionSource<string> Answer = Pending<string>();

		Task<string> Waiting = ServiceAnswerWait.WaitAsync(Answer.Task, Never(), shortLimit, () => false,
			CancellationToken.None);

		await Task.Delay(shortLimit * 4);
		Assert.IsFalse(Waiting.IsCompleted);

		Answer.SetResult("terms");

		Assert.AreEqual("terms", await Waiting);
	}

	/// <summary>Stopping the wait, as when the user leaves, ends it at once without a timeout.</summary>
	[TestMethod]
	public async Task Test_05_Stopped_Cancelled()
	{
		using CancellationTokenSource Cancel = new();
		int GiveUps = 0;

		Task<string> Waiting = ServiceAnswerWait.WaitAsync(Pending<string>().Task, Never(), longLimit,
			() => { GiveUps++; return true; }, Cancel.Token);

		Cancel.Cancel();

		await Assert.ThrowsAsync<OperationCanceledException>(() => Waiting);
		Assert.AreEqual(0, GiveUps);
	}

	/// <summary>Stopping the wait after a page opened ends it too.</summary>
	[TestMethod]
	public async Task Test_06_StoppedAfterPage_Cancelled()
	{
		using CancellationTokenSource Cancel = new();

		Task<string> Waiting = ServiceAnswerWait.WaitAsync(Pending<string>().Task, Task.CompletedTask, longLimit,
			() => true, Cancel.Token);

		Cancel.Cancel();

		await Assert.ThrowsAsync<OperationCanceledException>(() => Waiting);
	}

	/// <summary>An error the service reports is passed on as it is.</summary>
	[TestMethod]
	public async Task Test_07_ServiceError_PassedOn()
	{
		Task<string> Answer = Task.FromException<string>(new InvalidOperationException("Refused"));

		InvalidOperationException Error = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
			ServiceAnswerWait.WaitAsync(Answer, Never(), longLimit, () => true, CancellationToken.None));

		Assert.AreEqual("Refused", Error.Message);
	}

	private static TaskCompletionSource<T> Pending<T>()
	{
		return new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
	}

	private static Task Never()
	{
		return Pending<bool>().Task;
	}
}
