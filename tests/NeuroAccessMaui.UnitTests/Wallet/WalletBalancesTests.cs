using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UnitTests.Wallet;

/// <summary>Checks how much of the wallet's balance can be used while payment codes wait to be picked up.</summary>
[TestClass, TestCategory("Unit")]
public sealed class WalletBalancesTests
{
	/// <summary>Takes the payment codes from the balance, since the server still counts their money in it.</summary>
	[TestMethod]
	public void Test_01_PendingCodes_TakenFromBalance()
	{
		Assert.AreEqual(1130m, WalletBalances.Available(1250m, "TST", 120m, "TST"));
	}

	/// <summary>Leaves the balance as it is when no codes wait.</summary>
	[TestMethod]
	public void Test_02_NoPendingCodes_WholeBalance()
	{
		Assert.AreEqual(1250m, WalletBalances.Available(1250m, "TST", 0m, "TST"));
		Assert.AreEqual(1250m, WalletBalances.Available(1250m, "TST", 0m, null));
	}

	/// <summary>Never gives less than zero, also when codes promise more than the balance.</summary>
	[TestMethod]
	public void Test_03_CodesAboveBalance_Zero()
	{
		Assert.AreEqual(0m, WalletBalances.Available(100m, "TST", 120m, "TST"));
		Assert.AreEqual(0m, WalletBalances.Available(-5m, "TST", 0m, "TST"));
	}

	/// <summary>Takes codes in the wallet's currency, whatever the case, and leaves out codes in another currency.</summary>
	[TestMethod]
	public void Test_04_Currency()
	{
		Assert.AreEqual(1130m, WalletBalances.Available(1250m, "TST", 120m, "tst"));
		Assert.AreEqual(1250m, WalletBalances.Available(1250m, "TST", 120m, "SEK"));
	}

	/// <summary>Takes the codes from the balance when a currency isn't known yet.</summary>
	[TestMethod]
	public void Test_05_UnknownCurrency_CodesTaken()
	{
		Assert.AreEqual(1130m, WalletBalances.Available(1250m, null, 120m, "TST"));
		Assert.AreEqual(1130m, WalletBalances.Available(1250m, "TST", 120m, string.Empty));
	}
}
