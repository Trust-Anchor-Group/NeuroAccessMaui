using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding;

/// <summary>Checks what the step that sets up the basic ID shows, and when the user can try again.</summary>
[TestClass, TestCategory("Unit")]
public sealed class AccountSetupRulesTests
{
	/// <summary>Prioritizes errors, connectivity and approval over slow setup.</summary>
	/// <param name="HasFailed">If the application could not be sent, or the provider turned it down.</param>
	/// <param name="IsOnline">If the phone is online.</param>
	/// <param name="IsWaitingForApproval">If the application is sent and waits for the provider.</param>
	/// <param name="IsTakingLong">Whether setup has reached the slow connection threshold.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow(false, true, false, false, AccountSetupState.Working)]
	[DataRow(false, true, false, true, AccountSetupState.Slow)]
	[DataRow(false, true, true, true, AccountSetupState.Waiting)]
	[DataRow(false, false, true, true, AccountSetupState.Offline)]
	[DataRow(true, false, true, true, AccountSetupState.Failed)]
	public void Test_01_StateOf(bool HasFailed, bool IsOnline, bool IsWaitingForApproval, bool IsTakingLong, AccountSetupState Expected)
	{
		Assert.AreEqual(Expected, AccountSetupRules.StateOf(HasFailed, IsOnline, IsWaitingForApproval, IsTakingLong));
	}

	/// <summary>Offers Try again when it takes long, when offline and after a problem, not while it works or waits.</summary>
	[TestMethod]
	public void Test_06_CanRetry()
	{
		Assert.IsTrue(AccountSetupRules.CanRetry(AccountSetupState.Slow));
		Assert.IsTrue(AccountSetupRules.CanRetry(AccountSetupState.Offline));
		Assert.IsTrue(AccountSetupRules.CanRetry(AccountSetupState.Failed));
		Assert.IsFalse(AccountSetupRules.CanRetry(AccountSetupState.Working));
		Assert.IsFalse(AccountSetupRules.CanRetry(AccountSetupState.Waiting));
	}

	/// <summary>Shows the spinner while it works, also when it takes long.</summary>
	[TestMethod]
	public void Test_07_ShowsProgress()
	{
		Assert.IsTrue(AccountSetupRules.ShowsProgress(AccountSetupState.Working));
		Assert.IsTrue(AccountSetupRules.ShowsProgress(AccountSetupState.Slow));
		Assert.IsFalse(AccountSetupRules.ShowsProgress(AccountSetupState.Waiting));
		Assert.IsFalse(AccountSetupRules.ShowsProgress(AccountSetupState.Offline));
		Assert.IsFalse(AccountSetupRules.ShowsProgress(AccountSetupState.Failed));
	}
}
