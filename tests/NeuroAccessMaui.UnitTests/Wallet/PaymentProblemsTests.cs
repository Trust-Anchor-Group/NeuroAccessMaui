using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UnitTests.Wallet;

/// <summary>Checks how the wallet tells from the server's error texts why a request about money was turned down.</summary>
[TestClass, TestCategory("Unit")]
public sealed class PaymentProblemsTests
{
	/// <summary>Recognizes the texts the server sends when the account can't use payment services.</summary>
	[TestMethod]
	public void Test_01_AccountTexts()
	{
		Assert.AreEqual(PaymentProblem.NoApprovedId, PaymentProblems.Classify("Account has no approved legal identity."));
		Assert.AreEqual(PaymentProblem.IdLacksCountry, PaymentProblems.Classify("Approved legal identity lacks country specified."));
		Assert.AreEqual(PaymentProblem.AccountDisabled, PaymentProblems.Classify("Account has been disabled."));
	}

	/// <summary>Recognizes an expired or used code, from the code reader and from the server.</summary>
	[TestMethod]
	public void Test_02_CodeTexts()
	{
		Assert.AreEqual(PaymentProblem.Expired, PaymentProblems.Classify("eDaler URI expired."));
		Assert.AreEqual(PaymentProblem.Expired, PaymentProblems.Classify("URI has expired."));
		Assert.AreEqual(PaymentProblem.AlreadyUsed, PaymentProblems.Classify("eDaler transaction already processed."));
	}

	/// <summary>Recognizes a payment service's texts, also behind the server's prefix.</summary>
	[TestMethod]
	public void Test_03_ServiceTexts()
	{
		Assert.AreEqual(PaymentProblem.Cancelled, PaymentProblems.Classify("Unable to buy eDaler: Payment has been cancelled."));
		Assert.AreEqual(PaymentProblem.NotEnoughMoney, PaymentProblems.Classify("Unable to sell eDaler: Sender lacks funds to perform transaction."));
	}

	/// <summary>Gives an unknown reason for empty and other texts.</summary>
	[TestMethod]
	public void Test_04_Unknown()
	{
		Assert.AreEqual(PaymentProblem.Unknown, PaymentProblems.Classify(null));
		Assert.AreEqual(PaymentProblem.Unknown, PaymentProblems.Classify(" "));
		Assert.AreEqual(PaymentProblem.Unknown, PaymentProblems.Classify("Invalid amount."));
	}

	/// <summary>Offers to get an ID only when an ID solves the problem.</summary>
	[TestMethod]
	public void Test_05_NeedsId()
	{
		Assert.IsTrue(PaymentProblems.NeedsId(PaymentProblem.NoApprovedId));
		Assert.IsTrue(PaymentProblems.NeedsId(PaymentProblem.IdLacksCountry));
		Assert.IsFalse(PaymentProblems.NeedsId(PaymentProblem.AccountDisabled));
		Assert.IsFalse(PaymentProblems.NeedsId(PaymentProblem.Unknown));
	}
}
