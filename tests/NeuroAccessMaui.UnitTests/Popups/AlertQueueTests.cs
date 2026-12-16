using NeuroAccessMaui.Services.UI.Alerts;

namespace NeuroAccessMaui.UnitTests.Popups;

/// <summary>Checks that the app's own alerts show one at a time, in the order they were asked for, and that an alert that
/// fails holds up no other.</summary>
[TestClass, TestCategory("Unit")]
public sealed class AlertQueueTests
{
	private static readonly TimeSpan waitLimit = TimeSpan.FromSeconds(5);

	/// <summary>An alert gives its own answer.</summary>
	[TestMethod]
	public async Task Test_01_RunAsync_GivesAnswer()
	{
		AlertQueue Queue = new();

		AlertAnswer Answer = await Queue.RunAsync(() => Task.FromResult(new AlertAnswer(true, "Because")));

		Assert.IsTrue(Answer.Accepted);
		Assert.AreEqual("Because", Answer.Text);
	}

	/// <summary>A second alert does not start until the first has been answered.</summary>
	[TestMethod]
	public async Task Test_02_RunAsync_WaitsForAlertBefore()
	{
		AlertQueue Queue = new();
		TaskCompletionSource<bool> FirstAnswer = new(TaskCreationOptions.RunContinuationsAsynchronously);
		TaskCompletionSource SecondStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);

		Task<bool> First = Queue.RunAsync(() => FirstAnswer.Task);
		Task<bool> Second = Queue.RunAsync(() =>
		{
			SecondStarted.TrySetResult();
			return Task.FromResult(true);
		});

		await Task.Delay(100);
		Assert.IsFalse(SecondStarted.Task.IsCompleted);

		FirstAnswer.SetResult(false);

		Assert.IsFalse(await First.WaitAsync(waitLimit));
		Assert.IsTrue(await Second.WaitAsync(waitLimit));
		Assert.IsTrue(SecondStarted.Task.IsCompleted);
	}

	/// <summary>Alerts asked for at the same moment show in the order they were asked for, never two at once.</summary>
	[TestMethod]
	public async Task Test_03_RunAsync_InOrder_OneAtATime()
	{
		AlertQueue Queue = new();
		List<int> Order = [];
		int Showing = 0;
		int MostShowing = 0;
		List<Task<int>> Alerts = [];

		for (int i = 0; i < 10; i++)
		{
			int Number = i;
			Alerts.Add(Queue.RunAsync(async () =>
			{
				Showing++;
				MostShowing = Math.Max(MostShowing, Showing);
				Order.Add(Number);
				await Task.Delay(5);
				Showing--;
				return Number;
			}));
		}

		int[] Answers = await Task.WhenAll(Alerts).WaitAsync(waitLimit);

		CollectionAssert.AreEqual(Enumerable.Range(0, 10).ToList(), Order);
		CollectionAssert.AreEqual(Enumerable.Range(0, 10).ToArray(), Answers);
		Assert.AreEqual(1, MostShowing);
	}

	/// <summary>An alert that fails gives its error to its own caller, and the alert after it still shows.</summary>
	[TestMethod]
	public async Task Test_04_RunAsync_Failure_HoldsUpNoOther()
	{
		AlertQueue Queue = new();

		Task<bool> Failing = Queue.RunAsync<bool>(() => throw new InvalidOperationException("No page"));
		Task<bool> Next = Queue.RunAsync(() => Task.FromResult(true));

		await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => Failing);
		Assert.IsTrue(await Next.WaitAsync(waitLimit));
	}
}
