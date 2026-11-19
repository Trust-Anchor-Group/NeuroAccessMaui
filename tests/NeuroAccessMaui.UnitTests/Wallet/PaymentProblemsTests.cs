using NeuroAccessMaui.UI.Pages.Wallet.Model;

namespace NeuroAccessMaui.UnitTests.Wallet;

/// <summary>Checks how the wallet tells from the server's error texts why a request about money was turned down.</summary>
[TestClass, TestCategory("Unit")]
public sealed class PaymentProblemsTests
{
	/// <summary>Recognizes the texts the server sends when the account can't use payment services, whatever the user did.</summary>
	[TestMethod]
	public void Test_01_AccountTexts()
	{
		foreach (PaymentContext Context in Enum.GetValues<PaymentContext>())
		{
			Assert.AreEqual(PaymentProblem.NoApprovedId, PaymentProblems.Classify("Account has no approved legal identity.", Context));
			Assert.AreEqual(PaymentProblem.IdLacksCountry, PaymentProblems.Classify("Approved legal identity lacks country specified.", Context));
			Assert.AreEqual(PaymentProblem.AccountDisabled, PaymentProblems.Classify("Account has been disabled.", Context));
		}
	}

	/// <summary>Recognizes an expired or used code where a code is accepted or sent again.</summary>
	[TestMethod]
	public void Test_02_CodeTexts_ForCodes()
	{
		Assert.AreEqual(PaymentProblem.Expired, PaymentProblems.Classify("eDaler URI expired.", PaymentContext.Code));
		Assert.AreEqual(PaymentProblem.Expired, PaymentProblems.Classify("URI has expired.", PaymentContext.Code));
		Assert.AreEqual(PaymentProblem.AlreadyUsed, PaymentProblems.Classify("eDaler transaction already processed.", PaymentContext.Code));
	}

	/// <summary>
	/// Doesn't read the words about codes elsewhere, where they are about something else, such as a payment card that
	/// expired while adding money.
	/// </summary>
	[TestMethod]
	public void Test_03_CodeTexts_ElsewhereUnknown()
	{
		Assert.AreEqual(PaymentProblem.Unknown, PaymentProblems.Classify("Unable to buy eDaler: Card has expired.", PaymentContext.Service));
		Assert.AreEqual(PaymentProblem.Unknown, PaymentProblems.Classify("Unable to sell eDaler: Request already processed.", PaymentContext.Service));
		Assert.AreEqual(PaymentProblem.Unknown, PaymentProblems.Classify("eDaler URI expired.", PaymentContext.Send));
		Assert.AreEqual(PaymentProblem.Unknown, PaymentProblems.Classify("eDaler transaction already processed.", PaymentContext.Send));
	}

	/// <summary>Recognizes a payment service's cancelled payment only with a payment service, also behind the server's prefix.</summary>
	[TestMethod]
	public void Test_04_CancelledTexts()
	{
		Assert.AreEqual(PaymentProblem.Cancelled, PaymentProblems.Classify("Unable to buy eDaler: Payment has been cancelled.", PaymentContext.Service));
		Assert.AreEqual(PaymentProblem.Cancelled, PaymentProblems.Classify("Payment was canceled.", PaymentContext.Service));
		Assert.AreEqual(PaymentProblem.Unknown, PaymentProblems.Classify("Payment has been cancelled.", PaymentContext.Send));
		Assert.AreEqual(PaymentProblem.Unknown, PaymentProblems.Classify("Payment has been cancelled.", PaymentContext.Code));
	}

	/// <summary>Recognizes too little money, whatever the user did.</summary>
	[TestMethod]
	public void Test_05_NotEnoughMoney()
	{
		foreach (PaymentContext Context in Enum.GetValues<PaymentContext>())
		{
			Assert.AreEqual(PaymentProblem.NotEnoughMoney,
				PaymentProblems.Classify("Unable to sell eDaler: Sender lacks funds to perform transaction.", Context));
		}
	}

	/// <summary>Gives an unknown reason for empty and other texts.</summary>
	[TestMethod]
	public void Test_06_Unknown()
	{
		Assert.AreEqual(PaymentProblem.Unknown, PaymentProblems.Classify(null, PaymentContext.Code));
		Assert.AreEqual(PaymentProblem.Unknown, PaymentProblems.Classify(" ", PaymentContext.Service));
		Assert.AreEqual(PaymentProblem.Unknown, PaymentProblems.Classify("Invalid amount.", PaymentContext.Send));
	}

	/// <summary>Offers to get an ID only when an ID solves the problem.</summary>
	[TestMethod]
	public void Test_07_NeedsId()
	{
		Assert.IsTrue(PaymentProblems.NeedsId(PaymentProblem.NoApprovedId));
		Assert.IsTrue(PaymentProblems.NeedsId(PaymentProblem.IdLacksCountry));
		Assert.IsFalse(PaymentProblems.NeedsId(PaymentProblem.AccountDisabled));
		Assert.IsFalse(PaymentProblems.NeedsId(PaymentProblem.Unknown));
	}

	/// <summary>Tells reasons about the user's ID or account from reasons about one request.</summary>
	[TestMethod]
	public void Test_08_IsAccessProblem()
	{
		Assert.IsTrue(PaymentProblems.IsAccessProblem(PaymentProblem.NoApprovedId));
		Assert.IsTrue(PaymentProblems.IsAccessProblem(PaymentProblem.IdLacksCountry));
		Assert.IsTrue(PaymentProblems.IsAccessProblem(PaymentProblem.AccountDisabled));
		Assert.IsFalse(PaymentProblems.IsAccessProblem(PaymentProblem.NotEnoughMoney));
		Assert.IsFalse(PaymentProblems.IsAccessProblem(PaymentProblem.Unknown));
	}

	/// <summary>Gives the server's own reason without its opening words, and nothing for an empty text.</summary>
	[TestMethod]
	public void Test_09_ServerReason()
	{
		Assert.AreEqual("Card has expired.", PaymentProblems.ServerReason("Unable to buy eDaler: Card has expired."));
		Assert.AreEqual("Payment has been cancelled.", PaymentProblems.ServerReason("  Unable to sell eDaler: Payment has been cancelled. "));
		Assert.AreEqual("Account has been disabled.", PaymentProblems.ServerReason("Account has been disabled."));
		Assert.AreEqual("Unable to connect", PaymentProblems.ServerReason("Unable to connect"));
		Assert.IsNull(PaymentProblems.ServerReason(null));
		Assert.IsNull(PaymentProblems.ServerReason(" "));
	}
}
