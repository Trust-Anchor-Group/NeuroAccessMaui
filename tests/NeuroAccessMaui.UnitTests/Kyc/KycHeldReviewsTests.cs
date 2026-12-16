using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks that an automatic result that comes before the app records the application as sent is never lost: it is
/// either found recorded, or held until the app takes it after recording, whatever the order.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycHeldReviewsTests
{
	private const string applicationId = "2f1c9a@legal.example.org";
	private static readonly DateTime now = new(2025, 3, 12, 18, 30, 0, DateTimeKind.Utc);

	/// <summary>Holds a result for an application not yet recorded, and gives it once, when the app takes it.</summary>
	[TestMethod]
	public async Task Test_01_Hold_ThenTake()
	{
		using KycHeldReviews Held = new();
		ApplicationReview Review = new() { ApplicationId = applicationId };

		Assert.IsTrue(await Held.HoldUnlessRecordedAsync(applicationId, Review, () => Task.FromResult(false), now));
		Assert.AreSame(Review, await Held.TakeAsync(applicationId.ToUpperInvariant(), now.AddSeconds(1)));
		Assert.IsNull(await Held.TakeAsync(applicationId, now.AddSeconds(2)), "Taken once.");
	}

	/// <summary>Holds nothing when the application is recorded by now, so the caller applies the result itself.</summary>
	[TestMethod]
	public async Task Test_02_AlreadyRecorded_NotHeld()
	{
		using KycHeldReviews Held = new();

		Assert.IsFalse(await Held.HoldUnlessRecordedAsync(applicationId, new ApplicationReview(), () => Task.FromResult(true), now));
		Assert.AreEqual(0, Held.Count);
	}

	/// <summary>Never loses a result when the app records the application while the check runs: the take waits for the hold,
	/// and finds the result.</summary>
	[TestMethod]
	public async Task Test_03_RecordedDuringCheck_TakeWaitsAndFinds()
	{
		using KycHeldReviews Held = new();
		ApplicationReview Review = new() { ApplicationId = applicationId };
		TaskCompletionSource<bool> CheckStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
		TaskCompletionSource<bool> RecordedAnswer = new(TaskCreationOptions.RunContinuationsAsynchronously);

		// The check reads "not recorded", but only answers after the app has saved the application and started to take.
		Task<bool> Hold = Held.HoldUnlessRecordedAsync(applicationId, Review, async () =>
		{
			CheckStarted.SetResult(true);
			return await RecordedAnswer.Task;
		}, now);

		await CheckStarted.Task;
		Task<ApplicationReview?> Take = Held.TakeAsync(applicationId, now.AddSeconds(1));
		Assert.IsFalse(Take.IsCompleted, "The take waits for the hold.");

		RecordedAnswer.SetResult(false);

		Assert.IsTrue(await Hold);
		Assert.AreSame(Review, await Take);
	}

	/// <summary>Holds at most a few results, for a while: the oldest goes first, and an old one is let go.</summary>
	[TestMethod]
	public async Task Test_04_Bounded_ByCountAndAge()
	{
		using KycHeldReviews Held = new();

		for (int i = 0; i <= KycHeldReviews.MaxCount; i++)
			await Held.HoldUnlessRecordedAsync("app" + i + "@legal.example.org", new ApplicationReview(), () => Task.FromResult(false), now.AddSeconds(i));

		Assert.AreEqual(KycHeldReviews.MaxCount, Held.Count);
		Assert.IsNull(await Held.TakeAsync("app0@legal.example.org", now.AddSeconds(20)), "The oldest went first.");
		Assert.IsNotNull(await Held.TakeAsync("app1@legal.example.org", now.AddSeconds(20)));
		Assert.IsNull(await Held.TakeAsync("app2@legal.example.org", now + KycHeldReviews.Lifetime + TimeSpan.FromMinutes(1)),
			"Held too long.");
	}
}
