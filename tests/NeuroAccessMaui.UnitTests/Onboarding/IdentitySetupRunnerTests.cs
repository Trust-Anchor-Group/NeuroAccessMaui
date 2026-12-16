using NeuroAccessMaui.UI.Pages.Onboarding;
using NeuroAccessMaui.UnitTests.Onboarding.Mocks;

namespace NeuroAccessMaui.UnitTests.Onboarding;

/// <summary>
/// Checks how the step that sets up the basic ID sends its application, with a provider and profile in memory: a lost answer
/// never sends a second application, never replaces an approved one, and never clears the profile.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class IdentitySetupRunnerTests
{
	/// <summary>Applies with new keys, marks the application ready, and keeps it in the profile.</summary>
	[TestMethod]
	public async Task Test_01_Applies_MarksReady_Keeps()
	{
		MockIdentitySetupHost Host = new();
		IdentitySetupRunner Runner = new();

		IdentitySetupOutcome Outcome = await RunAsync(Runner, Host, OnboardingScenario.FullSetup, 3, null);

		Assert.AreEqual(IdentitySetupOutcome.Sent, Outcome);
		CollectionAssert.AreEqual(new[] { true }, Host.Applies);
		Assert.HasCount(1, Host.Readies);
		CollectionAssert.AreEqual(Host.Readies, Host.Kept);
		Assert.AreEqual(Host.Readies[0], Host.ProfileId);
		Assert.IsNull(Runner.SentApplicationId);
	}

	/// <summary>Ready reaches the provider, the connection drops, the provider approves and its update arrives: nothing
	/// is applied again, nothing is marked ready again, and the approved identity in the profile is left as it is.</summary>
	[TestMethod]
	public async Task Test_02_DropAfterReady_ApprovedAndUpdateArrives_NothingAppliedOrCleared()
	{
		MockIdentitySetupHost Host = new() { ReadyDrops = 1 };
		IdentitySetupRunner Runner = new();

		IdentitySetupOutcome Outcome = await RunAsync(Runner, Host, OnboardingScenario.FullSetup, 3, () =>
		{
			string Id = Host.Readies[0];
			Host.Approve(Id);
			Host.DeliverUpdate(Id);
		});

		string Sent = Host.Readies[0];
		Assert.AreEqual(IdentitySetupOutcome.InProfile, Outcome);
		Assert.IsTrue(Host.IsReadyAtProvider(Sent));
		CollectionAssert.AreEqual(new[] { true }, Host.Applies);
		Assert.HasCount(1, Host.Readies);
		Assert.IsEmpty(Host.Kept);
		Assert.AreEqual(Sent, Host.ProfileId);
		Assert.AreEqual(MockApplicationState.Approved, Host.StateOf(Sent));
		Assert.AreEqual(0, Host.Restarts);
	}

	/// <summary>Ready reaches the provider, the connection drops and the provider approves, but its update is lost: the
	/// approved application is taken in as it is, without applying or marking it ready again.</summary>
	[TestMethod]
	public async Task Test_03_DropAfterReady_ApprovedUpdateLost_TakenIn()
	{
		MockIdentitySetupHost Host = new() { ReadyDrops = 1 };
		IdentitySetupRunner Runner = new();

		IdentitySetupOutcome Outcome = await RunAsync(Runner, Host, OnboardingScenario.FullSetup, 3, () => Host.Approve(Host.Readies[0]));

		string Sent = Host.Readies[0];
		Assert.AreEqual(IdentitySetupOutcome.TakenIn, Outcome);
		CollectionAssert.AreEqual(new[] { true }, Host.Applies);
		Assert.HasCount(1, Host.Readies);
		CollectionAssert.AreEqual(new[] { Sent }, Host.Kept);
		Assert.AreEqual(0, Host.Restarts);
	}

	/// <summary>Ready loses its answer and the application still waits: it is marked ready again, with no new application
	/// and no new keys.</summary>
	[TestMethod]
	public async Task Test_04_DropAfterReady_StillWaiting_ReadyAgain()
	{
		MockIdentitySetupHost Host = new() { ReadyDrops = 1 };
		IdentitySetupRunner Runner = new();

		IdentitySetupOutcome Outcome = await RunAsync(Runner, Host, OnboardingScenario.FullSetup, 3, null);

		Assert.AreEqual(IdentitySetupOutcome.Sent, Outcome);
		CollectionAssert.AreEqual(new[] { true }, Host.Applies);
		Assert.HasCount(2, Host.Readies);
		Assert.AreEqual(Host.Readies[0], Host.Readies[1]);
		CollectionAssert.AreEqual(new[] { Host.Readies[0] }, Host.Kept);
	}

	/// <summary>The provider approves and its update arrives while ready is handled: the approved identity in the profile
	/// is not replaced by the waiting application.</summary>
	[TestMethod]
	public async Task Test_05_UpdateArrivesDuringReady_ProfileNotReplaced()
	{
		MockIdentitySetupHost Host = new();
		Host.DuringReady = Id =>
		{
			Host.Approve(Id);
			Host.DeliverUpdate(Id);
		};
		IdentitySetupRunner Runner = new();

		IdentitySetupOutcome Outcome = await RunAsync(Runner, Host, OnboardingScenario.FullSetup, 3, null);

		Assert.AreEqual(IdentitySetupOutcome.InProfile, Outcome);
		Assert.IsEmpty(Host.Kept);
		Assert.AreEqual(MockApplicationState.Approved, Host.StateOf(Host.ProfileId!));
	}

	/// <summary>Sends nothing when the profile already holds an identity.</summary>
	[TestMethod]
	public async Task Test_06_ProfileHoldsIdentity_NothingSent()
	{
		MockIdentitySetupHost Host = new() { ReadyDrops = 1 };
		IdentitySetupRunner Runner = new();
		await RunAsync(Runner, Host, OnboardingScenario.FullSetup, 1, () =>
		{
			Host.Approve(Host.Readies[0]);
			Host.DeliverUpdate(Host.Readies[0]);
		});
		int Applies = Host.Applies.Count;

		IdentitySetupOutcome Outcome = await RunAsync(Runner, Host, OnboardingScenario.FullSetup, 3, null);

		Assert.AreEqual(IdentitySetupOutcome.InProfile, Outcome);
		Assert.HasCount(Applies, Host.Applies);
	}

	/// <summary>Stops when the step no longer shows, and remembers the application, so it is looked at first next time.</summary>
	[TestMethod]
	public async Task Test_07_StepLeft_Stops_RemembersApplication()
	{
		MockIdentitySetupHost Host = new() { ReadyDrops = 1 };
		IdentitySetupRunner Runner = new();

		IdentitySetupOutcome Outcome = await RunAsync(Runner, Host, OnboardingScenario.FullSetup, 3, () => Host.StepShown = false);

		Assert.AreEqual(IdentitySetupOutcome.Stopped, Outcome);
		Assert.HasCount(1, Host.Applies);
		Assert.HasCount(1, Host.Readies);
		Assert.AreEqual(Host.Readies[0], Runner.SentApplicationId);
		Assert.IsNull(Host.ProfileId);
	}

	/// <summary>The step is left and the provider approves meanwhile: the next visit takes the approved application in,
	/// without new keys or a new application.</summary>
	[TestMethod]
	public async Task Test_08_NextVisit_ApprovedMeanwhile_TakenIn()
	{
		MockIdentitySetupHost Host = new() { ReadyDrops = 1 };
		IdentitySetupRunner Runner = new();
		await RunAsync(Runner, Host, OnboardingScenario.FullSetup, 3, () => Host.StepShown = false);
		string Sent = Host.Readies[0];
		Host.Approve(Sent);
		Host.StepShown = true;
		Runner.StartVisit();

		IdentitySetupOutcome Outcome = await RunAsync(Runner, Host, OnboardingScenario.FullSetup, 3, null);

		Assert.AreEqual(IdentitySetupOutcome.TakenIn, Outcome);
		CollectionAssert.AreEqual(new[] { true }, Host.Applies);
		CollectionAssert.AreEqual(new[] { Sent }, Host.Kept);
	}

	/// <summary>Runs out of time when no answer comes, and leaves the profile and the remembered application as they are.</summary>
	[TestMethod]
	public async Task Test_09_TimesOut_NothingCleared()
	{
		MockIdentitySetupHost Host = new() { ReadyDrops = 10 };
		IdentitySetupRunner Runner = new();

		IdentitySetupOutcome Outcome = await RunAsync(Runner, Host, OnboardingScenario.FullSetup, 2, null);

		Assert.AreEqual(IdentitySetupOutcome.TimedOut, Outcome);
		Assert.HasCount(1, Host.Applies);
		Assert.IsNull(Host.ProfileId);
		Assert.AreEqual(Host.Readies[0], Runner.SentApplicationId);
		Assert.AreEqual("TimeoutException: The answer was lost.", Runner.LastError);
	}

	/// <summary>The application sent before was turned down: a new one is sent, with new keys, and the step says so.</summary>
	[TestMethod]
	public async Task Test_10_SentBeforeTurnedDown_AppliesAgainWithNewKeys()
	{
		MockIdentitySetupHost Host = new() { ReadyDrops = 1 };
		IdentitySetupRunner Runner = new();

		IdentitySetupOutcome Outcome = await RunAsync(Runner, Host, OnboardingScenario.FullSetup, 3, () => Host.Reject(Host.Readies[0]));

		Assert.AreEqual(IdentitySetupOutcome.Sent, Outcome);
		CollectionAssert.AreEqual(new[] { true, true }, Host.Applies);
		Assert.AreEqual(1, Host.Restarts);
		Assert.AreNotEqual(Host.Readies[0], Host.ProfileId);
	}

	/// <summary>A foreign application, one the phone's keys can't sign for, is never taken in or continued.</summary>
	[TestMethod]
	public async Task Test_11_ForeignApplication_AppliesAgain()
	{
		MockIdentitySetupHost Host = new() { ReadyDrops = 1 };
		IdentitySetupRunner Runner = new();

		IdentitySetupOutcome Outcome = await RunAsync(Runner, Host, OnboardingScenario.FullSetup, 3, () =>
		{
			Host.CanSign = false;
			Host.Approve(Host.Readies[0]);
		});

		Assert.AreEqual(IdentitySetupOutcome.Sent, Outcome);
		CollectionAssert.AreEqual(new[] { true, true }, Host.Applies);
		Assert.AreEqual(1, Host.Restarts);
	}

	/// <summary>When the ID is confirmed again, a waiting application is not continued, but one approved meanwhile is taken in.</summary>
	[TestMethod]
	public async Task Test_12_ReverifyIdentity_WaitingAppliedAgain_ApprovedTakenIn()
	{
		MockIdentitySetupHost Waiting = new() { ReadyDrops = 1 };
		MockIdentitySetupHost Approved = new() { ReadyDrops = 1 };

		IdentitySetupOutcome WaitingOutcome = await RunAsync(new IdentitySetupRunner(), Waiting, OnboardingScenario.ReverifyIdentity, 3, null);
		IdentitySetupOutcome ApprovedOutcome = await RunAsync(new IdentitySetupRunner(), Approved, OnboardingScenario.ReverifyIdentity, 3,
			() => Approved.Approve(Approved.Readies[0]));

		Assert.AreEqual(IdentitySetupOutcome.Sent, WaitingOutcome);
		CollectionAssert.AreEqual(new[] { true, true }, Waiting.Applies);
		Assert.AreEqual(IdentitySetupOutcome.TakenIn, ApprovedOutcome);
		CollectionAssert.AreEqual(new[] { true }, Approved.Applies);
	}

	/// <summary>An application that never reached the provider is sent again with new keys, since no application carries
	/// the first ones.</summary>
	[TestMethod]
	public async Task Test_13_ApplyFails_NewKeysAgain()
	{
		MockIdentitySetupHost Host = new() { ApplyFailures = 1 };
		IdentitySetupRunner Runner = new();

		IdentitySetupOutcome Outcome = await RunAsync(Runner, Host, OnboardingScenario.FullSetup, 3, null);

		Assert.AreEqual(IdentitySetupOutcome.Sent, Outcome);
		CollectionAssert.AreEqual(new[] { true, true }, Host.Applies);
		Assert.AreEqual(0, Host.Restarts);
	}

	/// <summary>When the provider can't be asked about the application sent before, nothing new is sent until it can.</summary>
	[TestMethod]
	public async Task Test_14_CantRead_WaitsWithoutApplying()
	{
		MockIdentitySetupHost Host = new() { ReadyDrops = 1, ReadFailures = 1 };
		IdentitySetupRunner Runner = new();

		IdentitySetupOutcome Outcome = await RunAsync(Runner, Host, OnboardingScenario.FullSetup, 3, null);

		Assert.AreEqual(IdentitySetupOutcome.Sent, Outcome);
		Assert.HasCount(1, Host.Applies);
		Assert.HasCount(2, Host.Reads);
		Assert.HasCount(2, Host.Readies);
	}

	/// <summary>After a turned-down application is forgotten, the next one is new, with new keys, and nothing is read.</summary>
	[TestMethod]
	public async Task Test_15_Forget_NextApplicationIsNew()
	{
		MockIdentitySetupHost Host = new() { ReadyDrops = 1 };
		IdentitySetupRunner Runner = new();
		await RunAsync(Runner, Host, OnboardingScenario.FullSetup, 0, null);
		Runner.Forget();

		IdentitySetupOutcome Outcome = await RunAsync(Runner, Host, OnboardingScenario.FullSetup, 3, null);

		Assert.AreEqual(IdentitySetupOutcome.Sent, Outcome);
		CollectionAssert.AreEqual(new[] { true, true }, Host.Applies);
		Assert.IsEmpty(Host.Reads);
		Assert.AreEqual(0, Host.Restarts);
	}

	private static Task<IdentitySetupOutcome> RunAsync(IdentitySetupRunner Runner, MockIdentitySetupHost Host, OnboardingScenario Scenario,
		int Pauses, Action? DuringFirstPause)
	{
		int Paused = 0;

		return Runner.RunAsync(Host, Scenario, Host.Details, () =>
		{
			if (Paused == 0)
				DuringFirstPause?.Invoke();

			return Task.FromResult(++Paused <= Pauses);
		});
	}
}
