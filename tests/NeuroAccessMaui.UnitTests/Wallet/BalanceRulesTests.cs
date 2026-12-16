using NeuroAccessMaui.Services.Wallet;

namespace NeuroAccessMaui.UnitTests.Wallet;

/// <summary>Checks which wallet balance the app keeps when balances arrive from the server.</summary>
[TestClass, TestCategory("Unit")]
public sealed class BalanceRulesTests
{
	private static readonly DateTime kept = new(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc);

	/// <summary>The first balance is always kept.</summary>
	[TestMethod]
	public void Test_01_Replaces_NothingKept()
	{
		Assert.IsTrue(BalanceRules.Replaces(null, kept));
	}

	/// <summary>A newer balance, or the same one again, replaces the kept one.</summary>
	[TestMethod]
	public void Test_02_Replaces_NewerOrSame()
	{
		Assert.IsTrue(BalanceRules.Replaces(kept, kept.AddSeconds(1)));
		Assert.IsTrue(BalanceRules.Replaces(kept, kept));
	}

	/// <summary>An older balance, such as a late answer to a request, is ignored.</summary>
	[TestMethod]
	public void Test_03_Replaces_OlderIgnored()
	{
		Assert.IsFalse(BalanceRules.Replaces(kept, kept.AddMilliseconds(-1)));
	}

	/// <summary>A balance stored on the phone before the app started is replaced by any balance from the server.</summary>
	[TestMethod]
	public void Test_04_Replaces_StoredAlwaysReplaced()
	{
		Assert.IsTrue(BalanceRules.Replaces(kept, true, kept.AddHours(-1)));
		Assert.IsTrue(BalanceRules.Replaces(kept, true, kept.AddHours(1)));
		Assert.IsTrue(BalanceRules.Replaces(null, false, kept));
		Assert.IsFalse(BalanceRules.Replaces(kept, false, kept.AddHours(-1)));
	}
}
