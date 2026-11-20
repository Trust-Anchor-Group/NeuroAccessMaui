using NeuroAccessMaui.UI.Pages.Onboarding;

namespace NeuroAccessMaui.UnitTests.Onboarding;

/// <summary>Checks what the step that sets up the basic ID shows, and when the user can try again.</summary>
[TestClass, TestCategory("Unit")]
public sealed class AccountSetupRulesTests
{
	/// <summary>Shows the app at work while nothing else is known.</summary>
	[TestMethod]
	public void Test_01_Working()
	{
		Assert.AreEqual(AccountSetupState.Working, AccountSetupRules.StateOf(false, true, false, false));
	}

	/// <summary>Shows that it takes longer than usual once the time limit has passed.</summary>
	[TestMethod]
	public void Test_02_Slow()
	{
		Assert.AreEqual(AccountSetupState.Slow, AccountSetupRules.StateOf(false, true, false, true));
	}

	/// <summary>Shows the provider checking the application, rather than taking long, once it is sent.</summary>
	[TestMethod]
	public void Test_03_Waiting_BeforeSlow()
	{
		Assert.AreEqual(AccountSetupState.Waiting, AccountSetupRules.StateOf(false, true, true, true));
	}

	/// <summary>Shows offline before waiting or taking long, since nothing can arrive.</summary>
	[TestMethod]
	public void Test_04_Offline_BeforeWaiting()
	{
		Assert.AreEqual(AccountSetupState.Offline, AccountSetupRules.StateOf(false, false, true, true));
	}

	/// <summary>Shows a problem before anything else.</summary>
	[TestMethod]
	public void Test_05_Failed_First()
	{
		Assert.AreEqual(AccountSetupState.Failed, AccountSetupRules.StateOf(true, false, true, true));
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
