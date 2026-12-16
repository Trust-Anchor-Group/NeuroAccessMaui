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

	/// <summary>Interprets payment errors in the context in which they occurred.</summary>
	/// <param name="Message">The error text from the server, or null.</param>
	/// <param name="Context">What the user was doing.</param>
	/// <param name="Expected">Expected result for this case.</param>
	[TestMethod]
	[DataRow("eDaler URI expired.", PaymentContext.Code, PaymentProblem.Expired)]
	[DataRow("URI has expired.", PaymentContext.Code, PaymentProblem.Expired)]
	[DataRow("eDaler transaction already processed.", PaymentContext.Code, PaymentProblem.AlreadyUsed)]
	[DataRow("Unable to buy eDaler: Card has expired.", PaymentContext.Service, PaymentProblem.Unknown)]
	[DataRow("Unable to sell eDaler: Request already processed.", PaymentContext.Service, PaymentProblem.Unknown)]
	[DataRow("eDaler URI expired.", PaymentContext.Send, PaymentProblem.Unknown)]
	[DataRow("eDaler transaction already processed.", PaymentContext.Send, PaymentProblem.Unknown)]
	[DataRow("Unable to buy eDaler: Payment has been cancelled.", PaymentContext.Service, PaymentProblem.Cancelled)]
	[DataRow("Payment was canceled.", PaymentContext.Service, PaymentProblem.Cancelled)]
	[DataRow("Payment has been cancelled.", PaymentContext.Send, PaymentProblem.Unknown)]
	[DataRow("Payment has been cancelled.", PaymentContext.Code, PaymentProblem.Unknown)]
	[DataRow(null, PaymentContext.Code, PaymentProblem.Unknown)]
	[DataRow(" ", PaymentContext.Service, PaymentProblem.Unknown)]
	[DataRow("Invalid amount.", PaymentContext.Send, PaymentProblem.Unknown)]
	public void Test_02_Classify(string? Message, PaymentContext Context, PaymentProblem Expected)
	{
		Assert.AreEqual(Expected, PaymentProblems.Classify(Message, Context));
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
