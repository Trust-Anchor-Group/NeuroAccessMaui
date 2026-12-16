using NeuroAccessMaui.UI.Pages.Onboarding;
using NeuroAccessMaui.UnitTests.Onboarding.Mocks;

namespace NeuroAccessMaui.UnitTests.Onboarding;

/// <summary>
/// Checks moving an account from an old phone, with a phone in memory: the move ends with the moved account in the profile,
/// or with everything on this phone as it was, and it never replaces an approved ID.
/// </summary>
[TestClass, TestCategory("Unit")]
public sealed class AccountMoveRunnerTests
{
	/// <summary>Moves the account in order: saves first, reads the identities before storing any key, writes the account
	/// last, and then closes the account's other IDs.</summary>
	[TestMethod]
	public async Task Test_01_Moves_ReadsIdentitiesBeforeKeys()
	{
		MockAccountMoveHost Host = new();

		AccountMoveOutcome Outcome = await new AccountMoveRunner().MoveAsync(Host);

		Assert.AreEqual(AccountMoveOutcome.Moved, Outcome);
		CollectionAssert.AreEqual(new[] { "save", "provider", "connect", "list", "import", "identity", "write", "obsolete:old-1", "obsolete:old-2" },
			Host.Steps);
		Assert.AreEqual("elin", Host.Account);
		Assert.AreEqual(0, Host.Restores);
	}

	/// <summary>A move to another provider clears the earlier provider's services and finds them again before anything else.</summary>
	[TestMethod]
	public async Task Test_02_OtherProvider_ForcesDiscovery()
	{
		MockAccountMoveHost Host = new() { MovedDomain = "b.example" };

		AccountMoveOutcome Outcome = await new AccountMoveRunner().MoveAsync(Host);

		Assert.AreEqual(AccountMoveOutcome.Moved, Outcome);
		Assert.IsTrue(Host.ClearedServices);
		Assert.AreEqual(Host.Steps.IndexOf("connect") + 1, Host.Steps.IndexOf("discover"));
		Assert.IsTrue(Host.Steps.IndexOf("discover") < Host.Steps.IndexOf("list"));
		Assert.AreEqual("b.example", Host.Domain);
	}

	/// <summary>A move on the same provider keeps the services it has and doesn't look for them again.</summary>
	[TestMethod]
	public async Task Test_03_SameProvider_KeepsServices()
	{
		MockAccountMoveHost Host = new();

		await new AccountMoveRunner().MoveAsync(Host);

		Assert.IsFalse(Host.ClearedServices);
		CollectionAssert.DoesNotContain(Host.Steps, "discover");
	}

	/// <summary>An approval that arrived while the sheet was open stops the move before anything is saved or changed.</summary>
	[TestMethod]
	public async Task Test_04_ApprovedWhileSheetOpen_NothingChanged()
	{
		MockAccountMoveHost Host = new() { IdentityApproved = true };

		AccountMoveOutcome Outcome = await new AccountMoveRunner().MoveAsync(Host);

		Assert.AreEqual(AccountMoveOutcome.ApprovedIdKept, Outcome);
		Assert.IsEmpty(Host.Steps);
		Assert.AreEqual("anna", Host.Account);
		Assert.AreEqual("pending-a", Host.IdentityId);
	}

	/// <summary>An approval that arrives while the old phone's account connects stops the move before any key is stored or the
	/// account is written, and the approved ID stays.</summary>
	[TestMethod]
	public async Task Test_05_ApprovedWhileConnecting_Undone_IdKept()
	{
		MockAccountMoveHost Host = new() { MovedDomain = "b.example" };
		Host.DuringConnect = () => Host.IdentityApproved = true;

		AccountMoveOutcome Outcome = await new AccountMoveRunner().MoveAsync(Host);

		Assert.AreEqual(AccountMoveOutcome.ApprovedIdKept, Outcome);
		CollectionAssert.DoesNotContain(Host.Steps, "import");
		CollectionAssert.DoesNotContain(Host.Steps, "write");
		Assert.AreEqual(1, Host.Restores);
		Assert.AreEqual("anna", Host.Account);
		Assert.AreEqual("a.example", Host.Domain);
		Assert.IsTrue(Host.HasServices);
		Assert.AreEqual("keys-a", Host.Keys);
		Assert.AreEqual("pending-a", Host.IdentityId);
		Assert.IsTrue(Host.IdentityApproved);
	}

	/// <summary>An approval that arrives after the keys are stored stops the move before the account is written, and puts the
	/// keys back.</summary>
	[TestMethod]
	public async Task Test_06_ApprovedAfterKeys_UndoneBeforeWrite()
	{
		MockAccountMoveHost Host = new();
		Host.Session.During["identity"] = () => Host.IdentityApproved = true;

		AccountMoveOutcome Outcome = await new AccountMoveRunner().MoveAsync(Host);

		Assert.AreEqual(AccountMoveOutcome.ApprovedIdKept, Outcome);
		CollectionAssert.DoesNotContain(Host.Steps, "write");
		Assert.AreEqual("keys-a", Host.Keys);
		Assert.IsEmpty(Host.MovedKeyStates);
		Assert.AreEqual("anna", Host.Account);
		Assert.IsTrue(Host.IdentityApproved);
	}

	/// <summary>A timeout halfway, after the old phone's keys are stored, puts everything back and removes those keys.</summary>
	[TestMethod]
	public async Task Test_07_TimeoutAfterKeys_RestoresEverything()
	{
		MockAccountMoveHost Host = new() { MovedDomain = "b.example" };
		Host.Session.Failures["identity"] = new TimeoutException("The provider didn't answer in time.");

		AccountMoveOutcome Outcome = await new AccountMoveRunner().MoveAsync(Host);

		Assert.AreEqual(AccountMoveOutcome.TimedOut, Outcome);
		Assert.AreEqual("keys-a", Host.Keys);
		Assert.IsEmpty(Host.MovedKeyStates);
		Assert.AreEqual("anna", Host.Account);
		Assert.AreEqual("a.example", Host.Domain);
		Assert.IsTrue(Host.HasServices);
		Assert.AreEqual("pending-a", Host.IdentityId);
		Assert.IsFalse(Host.IdentityApproved);
	}

	/// <summary>A timeout halfway, after the moved account and its ID are written, puts everything back.</summary>
	[TestMethod]
	public async Task Test_08_TimeoutAfterAccountWritten_RestoresEverything()
	{
		MockAccountMoveHost Host = new();
		Host.Session.Failures["write"] = new TimeoutException("The provider didn't answer in time.");

		AccountMoveOutcome Outcome = await new AccountMoveRunner().MoveAsync(Host);

		Assert.AreEqual(AccountMoveOutcome.TimedOut, Outcome);
		CollectionAssert.Contains(Host.Steps, "write");
		Assert.AreEqual("anna", Host.Account);
		Assert.AreEqual("pending-a", Host.IdentityId);
		Assert.IsFalse(Host.IdentityApproved);
		Assert.AreEqual("keys-a", Host.Keys);
		Assert.IsEmpty(Host.MovedKeyStates);
		CollectionAssert.DoesNotContain(Host.Steps, "obsolete:old-1");
	}

	/// <summary>Failing to close the moved account's other IDs doesn't undo the move, and the rest are still closed.</summary>
	[TestMethod]
	public async Task Test_09_ObsoleteFails_MoveStands()
	{
		MockAccountMoveHost Host = new();
		Host.Session.ObsoleteFailures.Add("old-1");

		AccountMoveOutcome Outcome = await new AccountMoveRunner().MoveAsync(Host);

		Assert.AreEqual(AccountMoveOutcome.MovedCleanupFailed, Outcome);
		Assert.AreEqual(0, Host.Restores);
		CollectionAssert.Contains(Host.Steps, "obsolete:old-2");
		Assert.AreEqual("elin", Host.Account);
		Assert.AreEqual("keys-b", Host.Keys);
	}

	/// <summary>An account that can't be reached leaves everything as it was, also the provider.</summary>
	[TestMethod]
	public async Task Test_10_NotReached_Restores()
	{
		MockAccountMoveHost Host = new() { MovedDomain = "b.example", ConnectFails = true };

		AccountMoveOutcome Outcome = await new AccountMoveRunner().MoveAsync(Host);

		Assert.AreEqual(AccountMoveOutcome.NotReached, Outcome);
		Assert.AreEqual(1, Host.Restores);
		Assert.AreEqual("a.example", Host.Domain);
		Assert.IsTrue(Host.HasServices);
	}

	/// <summary>A refusal from the provider is reported as such, and everything is put back.</summary>
	[TestMethod]
	public async Task Test_11_Refused_Restores()
	{
		MockAccountMoveHost Host = new() { MovedDomain = "b.example" };
		Host.Session.Failures["list"] = new AccountMoveRefusedException("The provider refused the request.", new InvalidOperationException());

		AccountMoveOutcome Outcome = await new AccountMoveRunner().MoveAsync(Host);

		Assert.AreEqual(AccountMoveOutcome.Refused, Outcome);
		Assert.AreEqual(1, Host.Restores);
		Assert.AreEqual("a.example", Host.Domain);
		CollectionAssert.DoesNotContain(Host.Steps, "import");
	}

	/// <summary>A move that writes nothing into the profile doesn't count as done, and is undone.</summary>
	[TestMethod]
	public async Task Test_12_ProfileLacksMovedAccount_Undone()
	{
		MockAccountMoveHost Host = new();
		Host.Session.WriteLeavesProfile = true;

		AccountMoveOutcome Outcome = await new AccountMoveRunner().MoveAsync(Host);

		Assert.AreEqual(AccountMoveOutcome.Failed, Outcome);
		Assert.AreEqual(1, Host.Restores);
		Assert.AreEqual("keys-a", Host.Keys);
	}

	/// <summary>On a phone without an account, a failed move leaves it without an account, provider or ID.</summary>
	[TestMethod]
	public async Task Test_13_FreshPhone_Fails_LeftEmpty()
	{
		MockAccountMoveHost Host = new() { Account = null, Domain = null, HasServices = false, IdentityId = null };
		Host.Session.Failures["write"] = new TimeoutException("The provider didn't answer in time.");

		AccountMoveOutcome Outcome = await new AccountMoveRunner().MoveAsync(Host);

		Assert.AreEqual(AccountMoveOutcome.TimedOut, Outcome);
		Assert.IsNull(Host.Account);
		Assert.IsNull(Host.Domain);
		Assert.IsNull(Host.IdentityId);
		Assert.IsTrue(Host.ClearedServices);
		CollectionAssert.Contains(Host.Steps, "discover");
	}

	/// <summary>When the earlier state can't be saved, nothing is changed.</summary>
	[TestMethod]
	public async Task Test_14_SaveFails_NothingChanged()
	{
		MockAccountMoveHost Host = new() { SaveFails = true };

		AccountMoveOutcome Outcome = await new AccountMoveRunner().MoveAsync(Host);

		Assert.AreEqual(AccountMoveOutcome.Failed, Outcome);
		CollectionAssert.AreEqual(new[] { "save" }, Host.Steps);
	}

	/// <summary>A failed move can be tried again, as when the code is scanned again, and then succeeds.</summary>
	[TestMethod]
	public async Task Test_15_FailedThenRetried_Moves()
	{
		MockAccountMoveHost Host = new() { ConnectFails = true };
		AccountMoveRunner Runner = new();
		await Runner.MoveAsync(Host);
		Host.ConnectFails = false;

		AccountMoveOutcome Outcome = await Runner.MoveAsync(Host);

		Assert.AreEqual(AccountMoveOutcome.Moved, Outcome);
		Assert.AreEqual("elin", Host.Account);
	}
}
