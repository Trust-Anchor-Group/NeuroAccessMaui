using NeuroAccessMaui.UI.Pages.Identity;

namespace NeuroAccessMaui.UnitTests.Identity;

/// <summary>Checks how the app words a request for someone's ID, and what the send page does when it needs a payment's
/// recipient's ID to encrypt the message.</summary>
[TestClass, TestCategory("Unit")]
public sealed class IdRequestRulesTests
{
	/// <summary>Names the one asked when the app has a name.</summary>
	[TestMethod]
	public void Test_01_WordingFor_OneNamed_IsNamed()
	{
		Assert.AreEqual(IdRequestWording.Named, IdRequestRules.WordingFor(false, 1, true));
	}

	/// <summary>Asks without a name when the app has none, rather than with a made-up one.</summary>
	[TestMethod]
	public void Test_02_WordingFor_OneUnnamed_IsUnnamed()
	{
		Assert.AreEqual(IdRequestWording.Unnamed, IdRequestRules.WordingFor(false, 1, false));
	}

	/// <summary>Counts the people asked when several are asked at once, such as the parts of a new contract.</summary>
	[TestMethod]
	public void Test_03_WordingFor_Several_IsMany()
	{
		Assert.AreEqual(IdRequestWording.Many, IdRequestRules.WordingFor(false, 3, false));
		Assert.AreEqual(IdRequestWording.Many, IdRequestRules.WordingFor(false, 2, true));
	}

	/// <summary>Always says why a payment's recipient is asked, with a name or without.</summary>
	[TestMethod]
	public void Test_04_WordingFor_Payment()
	{
		Assert.AreEqual(IdRequestWording.Payment, IdRequestRules.WordingFor(true, 1, true));
		Assert.AreEqual(IdRequestWording.Payment, IdRequestRules.WordingFor(true, 1, false));
	}

	/// <summary>Stops before paying, and offers to ask for the ID, when the message is encrypted for an ID the app can't
	/// read.</summary>
	[TestMethod]
	public void Test_05_PaymentStepFor_EncryptedUnreadable_AsksFirst()
	{
		Assert.AreEqual(PaymentIdStep.AskForRecipientId, IdRequestRules.PaymentStepFor(true, true, false));
	}

	/// <summary>Pays at once when the message isn't encrypted, or the recipient's ID is there to encrypt it with.</summary>
	[TestMethod]
	public void Test_06_PaymentStepFor_Otherwise_Pays()
	{
		Assert.AreEqual(PaymentIdStep.Pay, IdRequestRules.PaymentStepFor(false, true, false));
		Assert.AreEqual(PaymentIdStep.Pay, IdRequestRules.PaymentStepFor(false, false, false));
		Assert.AreEqual(PaymentIdStep.Pay, IdRequestRules.PaymentStepFor(true, true, true));
		Assert.AreEqual(PaymentIdStep.Pay, IdRequestRules.PaymentStepFor(false, false, true));
	}

	/// <summary>Stops, and never sends the message in clear, when it is to be encrypted but the payment doesn't go to an ID,
	/// such as after the recipient's answer gave their chat address.</summary>
	[TestMethod]
	public void Test_06a_PaymentStepFor_EncryptedWithoutId_CantEncrypt()
	{
		Assert.AreEqual(PaymentIdStep.CantEncrypt, IdRequestRules.PaymentStepFor(true, false, false));
		Assert.AreEqual(PaymentIdStep.CantEncrypt, IdRequestRules.PaymentStepFor(true, false, true));
	}

	/// <summary>Pays a message that is to be encrypted only with the recipient's ID at hand, in every case.</summary>
	[TestMethod]
	public void Test_06b_PaymentStepFor_EncryptedPaysOnlyWithKey()
	{
		foreach (bool RecipientIsId in new[] { false, true })
		{
			foreach (bool Readable in new[] { false, true })
			{
				PaymentIdStep Step = IdRequestRules.PaymentStepFor(true, RecipientIsId, Readable);
				Assert.AreEqual(RecipientIsId && Readable, Step == PaymentIdStep.Pay, $"{RecipientIsId}, {Readable}");
			}
		}
	}

	/// <summary>Continue, with the PIN, sends the request for the recipient's ID, and nothing else: the payment waits, and the
	/// page keeps the amount and the message.</summary>
	[TestMethod]
	public void Test_07_AfterPaymentIdAsk_Continue_SendsRequestOnly()
	{
		PaymentIdOutcome Outcome = IdRequestRules.AfterPaymentIdAsk(true);

		Assert.IsTrue(Outcome.SendsIdRequest);
		Assert.IsFalse(Outcome.SendsPayment);
		Assert.IsTrue(Outcome.KeepsMessage);
	}

	/// <summary>Cancel, or a cancelled PIN prompt, sends nothing, and the page keeps the amount and the message.</summary>
	[TestMethod]
	public void Test_08_AfterPaymentIdAsk_Cancel_SendsNothing()
	{
		PaymentIdOutcome Outcome = IdRequestRules.AfterPaymentIdAsk(false);

		Assert.IsFalse(Outcome.SendsIdRequest);
		Assert.IsFalse(Outcome.SendsPayment);
		Assert.IsTrue(Outcome.KeepsMessage);
	}
}
