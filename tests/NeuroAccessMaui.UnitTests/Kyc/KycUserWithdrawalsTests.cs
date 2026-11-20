using NeuroAccessMaui.Services.Kyc;

namespace NeuroAccessMaui.UnitTests.Kyc;

/// <summary>Checks that the server's update ending an application the user withdrew on this phone is told apart from a
/// rejection by the provider.</summary>
[TestClass, TestCategory("Unit")]
public sealed class KycUserWithdrawalsTests
{
	private const string withdrawnId = "2f1c9a@legal.example.org";
	private const string otherId = "77b0e4@legal.example.org";
	private static readonly DateTime now = new(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc);

	/// <summary>Takes the rejected or obsoleted end of an application withdrawn here for the user's own act. The server turns
	/// obsoleting an application that waits for review into a rejection.</summary>
	[TestMethod]
	public void Test_01_RejectedOrObsoleted_AfterOwnWithdrawal()
	{
		KycUserWithdrawals Withdrawals = new();
		Withdrawals.Record(withdrawnId, now);

		Assert.IsTrue(Withdrawals.IsUserWithdrawal(withdrawnId, true, now.AddSeconds(1)));
		Assert.IsTrue(Withdrawals.IsUserWithdrawal(withdrawnId.ToUpperInvariant(), true, now));
	}

	/// <summary>Still shows a rejection by the provider of any other application, and any update that does not end one.</summary>
	[TestMethod]
	public void Test_02_OtherApplicationOrState_IsNews()
	{
		KycUserWithdrawals Withdrawals = new();
		Withdrawals.Record(withdrawnId, now);

		Assert.IsFalse(Withdrawals.IsUserWithdrawal(otherId, true, now));
		Assert.IsFalse(Withdrawals.IsUserWithdrawal(withdrawnId, false, now));
		Assert.IsFalse(Withdrawals.IsUserWithdrawal(null, true, now));
	}

	/// <summary>Knows nothing of applications never withdrawn here.</summary>
	[TestMethod]
	public void Test_03_NothingRecorded_IsNews()
	{
		Assert.IsFalse(new KycUserWithdrawals().IsUserWithdrawal(withdrawnId, true, now));
	}

	/// <summary>Matches the application without its domain, as the server and the phone may write it either way.</summary>
	[TestMethod]
	public void Test_04_Domain_IsIgnored()
	{
		KycUserWithdrawals Withdrawals = new();
		Withdrawals.Record("2f1c9a", now);

		Assert.IsTrue(Withdrawals.IsUserWithdrawal(withdrawnId, true, now));
	}

	/// <summary>Forgets a withdrawal after a while, so a much later rejection is shown.</summary>
	[TestMethod]
	public void Test_05_OldWithdrawal_IsForgotten()
	{
		KycUserWithdrawals Withdrawals = new();
		Withdrawals.Record(withdrawnId, now);

		Assert.IsTrue(Withdrawals.IsUserWithdrawal(withdrawnId, true, now + KycUserWithdrawals.Lifetime));
		Assert.IsFalse(Withdrawals.IsUserWithdrawal(withdrawnId, true, now + KycUserWithdrawals.Lifetime + TimeSpan.FromSeconds(1)));
	}
}
