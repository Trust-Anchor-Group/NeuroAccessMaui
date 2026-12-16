using NeuroAccessMaui.UI.Pages.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks that the latest load of the application status page wins over a slower older one.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycLoadSequenceTests
{
	/// <summary>Only the load started last is the latest one.</summary>
	[TestMethod]
	public void Test_01_LatestLoad_IsTheLastStarted()
	{
		KycLoadSequence Loads = new();

		int First = Loads.Begin();
		Assert.IsTrue(Loads.IsLatest(First));

		int Second = Loads.Begin();
		Assert.IsFalse(Loads.IsLatest(First));
		Assert.IsTrue(Loads.IsLatest(Second));
	}

	/// <summary>An older answer that arrives after a newer one has been shown is dropped before it touches anything.</summary>
	[TestMethod]
	public async Task Test_02_OlderAnswerArrivingLast_IsDropped()
	{
		KycLoadSequence Loads = new();
		string Shown = "nothing";
		TaskCompletionSource<string> SlowAnswer = new();
		TaskCompletionSource<string> FastAnswer = new();

		async Task LoadAsync(TaskCompletionSource<string> Answer)
		{
			int Load = Loads.Begin();
			string Read = await Answer.Task;
			if (Loads.IsLatest(Load))
				Shown = Read;
		}

		Task Older = LoadAsync(SlowAnswer);
		Task Newer = LoadAsync(FastAnswer);

		FastAnswer.SetResult("approved");
		await Newer;
		SlowAnswer.SetResult("pending");
		await Older;

		Assert.AreEqual("approved", Shown);
	}

	/// <summary>Loads started at the same time get numbers of their own, and only one of them is the latest.</summary>
	[TestMethod]
	public void Test_03_ParallelLoads_GetTheirOwnNumbers()
	{
		KycLoadSequence Loads = new();
		int[] Numbers = new int[200];

		Parallel.For(0, Numbers.Length, i => Numbers[i] = Loads.Begin());

		Assert.AreEqual(Numbers.Length, Numbers.Distinct().Count());
		Assert.AreEqual(1, Numbers.Count(Loads.IsLatest));
		Assert.IsTrue(Loads.IsLatest(Numbers.Max()));
	}
}
