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

	/// <summary>
	/// Leaves out the codes that have expired, since they can't be used any more, also on the expiry day and the day after,
	/// while the phone still lists them.
	/// </summary>
	[TestMethod]
	public void Test_06_WaitingTotal_LeavesOutExpired()
	{
		DateTime Now = new(2026, 11, 19, 10, 0, 0);
		PendingCode[] Codes =
		[
			new(100m, "TST", new DateTime(2026, 11, 20)),
			new(50m, "TST", new DateTime(2026, 11, 19)),
			new(30m, "TST", new DateTime(2026, 11, 18))
		];

		Assert.AreEqual(100m, WalletBalances.WaitingTotal(Codes, "TST", Now));
		Assert.AreEqual(180m, WalletBalances.WaitingTotal(Codes, "TST", new DateTime(2026, 11, 17, 23, 59, 0)));
		Assert.AreEqual(0m, WalletBalances.WaitingTotal(Codes, "TST", new DateTime(2026, 11, 20)));
	}

	/// <summary>Adds up codes in the wallet's currency, whatever the case, and every code when the currency isn't known.</summary>
	[TestMethod]
	public void Test_07_WaitingTotal_Currency()
	{
		DateTime Now = new(2026, 11, 19, 10, 0, 0);
		DateTime Later = new(2026, 12, 1);
		PendingCode[] Codes =
		[
			new(100m, "TST", Later),
			new(20m, "tst", Later),
			new(7m, "SEK", Later),
			new(3m, null, Later)
		];

		Assert.AreEqual(123m, WalletBalances.WaitingTotal(Codes, "TST", Now));
		Assert.AreEqual(130m, WalletBalances.WaitingTotal(Codes, null, Now));
		Assert.AreEqual(130m, WalletBalances.WaitingTotal(Codes, string.Empty, Now));
	}

	/// <summary>Gives zero when no codes wait, so the whole balance can be used.</summary>
	[TestMethod]
	public void Test_08_WaitingTotal_NoCodes()
	{
		DateTime Now = new(2026, 11, 19, 10, 0, 0);

		Assert.AreEqual(0m, WalletBalances.WaitingTotal([], "TST", Now));
		Assert.AreEqual(1250m, WalletBalances.Available(1250m, "TST", WalletBalances.WaitingTotal([], "TST", Now), "TST"));
	}
}
